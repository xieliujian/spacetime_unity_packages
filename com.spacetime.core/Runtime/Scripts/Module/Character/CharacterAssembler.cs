using System;
using System.Collections.Generic;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// 基础角色组装器：读取 avatar 模型串，从 zout 资源装配基础骨架、部件蒙皮网格、材质与通用动作控制器。
    /// 只依赖 Core 的资源加载与 zout 资产契约，不读取游戏配表，也不包含创角流程。
    /// </summary>
    public sealed partial class CharacterAssembler
    {
        /// <summary>角色资源加载入口，由调用方在模块初始化阶段注入。</summary>
        readonly ResourceModule m_ResourceModule;

        /// <summary>按资源路径缓存已成功加载的资产，避免重复扫描 Bundle 与重复加载。</summary>
        readonly Dictionary<string, object> m_AssetCache =
            new Dictionary<string, object>(64, StringComparer.Ordinal);

        /// <summary>Bundle 模式下一次 LoadAllAssets 得到的 Bundle 内资产索引。</summary>
        readonly Dictionary<string, Dictionary<string, object>> m_BundleAssetCache =
            new Dictionary<string, Dictionary<string, object>>(8, StringComparer.Ordinal);

        /// <summary>主角色 avatar 串解析结果，复用同一实例避免每次组装重新分配部件列表。</summary>
        readonly CharacterAvatarLook m_MainLook = new CharacterAvatarLook();

        /// <summary>外部挂件 avatar 串解析结果，按请求顺序复用外观对象。</summary>
        readonly List<CharacterAvatarLook> m_ExternalLooks = new List<CharacterAvatarLook>(4);

        /// <summary>本次请求中需要处理的外部挂件数量，可能包含解析失败的空结果。</summary>
        int m_ExternalLookCount;

        /// <summary>外部挂件配置列表，与 m_ExternalLooks 按索引一一对应。</summary>
        readonly List<CharacterExternalAvatar> m_ExternalConfigs = new List<CharacterExternalAvatar>(4);

        /// <summary>当前外部挂件实例的骨骼名到 Transform 映射，每个挂件独立重建。</summary>
        readonly Dictionary<string, Transform> m_ExternalBoneByName =
            new Dictionary<string, Transform>(128, StringComparer.Ordinal);

        /// <summary>活骨架中骨骼名到 Transform 的映射，装配前根据 characterbase 与部件骨架合并结果重建。</summary>
        readonly Dictionary<string, Transform> m_BoneByName =
            new Dictionary<string, Transform>(256, StringComparer.Ordinal);

        /// <summary>部件骨架 prefab 的骨骼名到 Transform 映射，避免同一骨架重复遍历。</summary>
        readonly Dictionary<string, Dictionary<string, Transform>> m_BoneSourceMaps =
            new Dictionary<string, Dictionary<string, Transform>>(16, StringComparer.Ordinal);

        /// <summary>部件骨架 prefab 根节点，用于按源层级补齐活骨架中缺失的骨骼。</summary>
        readonly Dictionary<string, Transform> m_BoneSourceRoots =
            new Dictionary<string, Transform>(16, StringComparer.Ordinal);

        /// <summary>本次装配已使用的 smrroot 挂载节点名，用于装配完成后清理未使用节点。</summary>
        readonly HashSet<string> m_UsedMountNames = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>遍历 Transform 时复用的临时列表，避免每次 GetComponentsInChildren 分配数组。</summary>
        readonly List<Transform> m_TempTransforms = new List<Transform>(256);

        /// <summary>单个部件解析出的材质名列表，复用该列表避免每次分配字符串数组。</summary>
        readonly List<string> m_TempMaterialNames = new List<string>(4);

        /// <summary>单个部件已加载的材质列表，按材质名顺序排列。</summary>
        readonly List<Material> m_TempMaterials = new List<Material>(4);

        /// <summary>创建角色组装器并注入资源模块引用。</summary>
        /// <param name="resourceModule">已初始化的资源模块。</param>
        public CharacterAssembler(ResourceModule resourceModule)
        {
            m_ResourceModule = resourceModule;
        }

        /// <summary>资源模块重新初始化或卸载 Bundle 后调用，清理已缓存的 Unity 资产引用。</summary>
        public void ClearCache()
        {
            m_AssetCache.Clear();
            m_BundleAssetCache.Clear();
        }

        /// <summary>按 avatar 串同步装配一个基础角色实例。</summary>
        /// <param name="request">组装参数，不能为 null 且 avatarString 不能为空。</param>
        /// <returns>装配成功的角色视图；关键资产缺失时返回 null。</returns>
        public CharacterView Assemble(CharacterAssemblyRequest request)
        {
            bool isRequestNull = request == null;
            if (isRequestNull)
            {
                STLogger.LogError("[CharacterAssembler] Assemble 收到空请求。");
                return null;
            }

            bool isResourceReady = m_ResourceModule != null && m_ResourceModule.isInitialized;
            bool isResourceMissing = !isResourceReady;
            if (isResourceMissing)
            {
                STLogger.LogError("[CharacterAssembler] ResourceModule 尚未初始化，无法组装角色。");
                return null;
            }

            bool isParsed = AvatarStringParser.Parse(request.avatarString, m_MainLook);
            if (!isParsed)
            {
                STLogger.LogErrorF(CharacterAssetDefine.LOG_ASSEMBLE_FAILED, "avatar 串解析失败");
                return null;
            }

            ClearAssemblyState();
            ParseExternalLooks(request);
            CharacterView view = BuildCharacter(request);
            return view;
        }

        /// <summary>解析请求中的外部挂件 avatar 串，解析失败只记录警告并跳过该挂件。</summary>
        /// <param name="request">组装请求，提供外部挂件串列表。</param>
        void ParseExternalLooks(CharacterAssemblyRequest request)
        {
            List<CharacterExternalAvatar> externalAvatars = request.externalAvatars;
            bool hasExternalField = externalAvatars != null;
            int externalCount = hasExternalField ? externalAvatars.Count : 0;
            while (m_ExternalLooks.Count < externalCount)
            {
                m_ExternalLooks.Add(new CharacterAvatarLook());
            }

            m_ExternalConfigs.Clear();
            m_ExternalLookCount = externalCount;
            for (int i = 0; i < externalCount; ++i)
            {
                CharacterExternalAvatar config = externalAvatars[i];
                m_ExternalConfigs.Add(config);
                CharacterAvatarLook look = m_ExternalLooks[i];
                bool isConfigNull = config == null;
                if (isConfigNull)
                {
                    look.Reset();
                    STLogger.LogWarningF(CharacterAssetDefine.LOG_EXTERNAL_PARSE_FAILED, "<null>");
                    continue;
                }

                string avatarString = config.avatarString;
                bool isParsed = AvatarStringParser.Parse(avatarString, look);
                bool isParseFailed = !isParsed;
                if (isParseFailed)
                {
                    STLogger.LogWarningF(CharacterAssetDefine.LOG_EXTERNAL_PARSE_FAILED, avatarString);
                }
            }
        }

        /// <summary>按已解析的外观数据创建角色根节点、骨架、渲染器与动画组件。</summary>
        /// <param name="request">组装参数，提供父节点与根节点名称。</param>
        /// <returns>装配完成的角色视图；失败时返回 null。</returns>
        CharacterView BuildCharacter(CharacterAssemblyRequest request)
        {
            string moduleName = m_MainLook.characterName;
            GameObject characterBasePrefab =
                LoadPrefabAsset(moduleName, CharacterAssetDefine.PREFAB_CHARACTER_BASE);
            GameObject smrRootPrefab = LoadPrefabAsset(moduleName, CharacterAssetDefine.PREFAB_SMR_ROOT);
            PartBoneNamesHolder boneNamesHolder = LoadBoneNamesAsset(moduleName);
            bool hasTemplates = characterBasePrefab != null && smrRootPrefab != null && boneNamesHolder != null;
            if (!hasTemplates)
            {
                LogMissingTemplates(moduleName, characterBasePrefab, smrRootPrefab, boneNamesHolder);
                return null;
            }

            // 以 characterbase 作为角色根节点，保留其完整骨架层级与 Animator 组件。
            GameObject root = UnityEngine.Object.Instantiate(characterBasePrefab);
            bool isRootNameEmpty = string.IsNullOrEmpty(request.rootName);
            if (!isRootNameEmpty)
            {
                root.name = request.rootName;
            }

            Transform parent = request.parent;
            bool hasParent = parent != null;
            if (hasParent)
            {
                root.transform.SetParent(parent, false);
            }

            Animator animator = root.GetComponent<Animator>();
            bool hasAnimator = animator != null;
            if (!hasAnimator)
            {
                animator = root.AddComponent<Animator>();
            }

            bool isLiveBonesReady = CollectLiveBones(root.transform);
            if (!isLiveBonesReady)
            {
                DestroyObject(root);
                return null;
            }

            bool isMainMerged = MergeLookBones(root.transform, moduleName, boneNamesHolder, m_MainLook);
            if (!isMainMerged)
            {
                DestroyObject(root);
                return null;
            }

            // 先合并主角色部件骨骼再创建通用 Avatar，确保动画路径包含新增的头发与服饰骨骼。
            Avatar avatar = BuildRuntimeAvatar(root);
            bool hasAvatar = avatar != null;
            if (hasAvatar)
            {
                animator.avatar = avatar;
            }

            RuntimeAnimatorController controller = LoadControllerAsset(moduleName);
            bool hasController = controller != null;
            if (hasController)
            {
                animator.runtimeAnimatorController = controller;
            }

            CharacterView view = new CharacterView(root, animator, avatar);
            GameObject smrRoot = UnityEngine.Object.Instantiate(smrRootPrefab, root.transform, false);
            Transform smrRootTransform = smrRoot.transform;
            BindParts(view, smrRootTransform, moduleName, boneNamesHolder, m_MainLook, m_BoneByName);
            PruneUnusedMounts(smrRootTransform);
            AttachExternalLooks(view);

            int rendererCount = view.rendererCount;
            bool hasRenderer = rendererCount > 0;
            if (!hasRenderer)
            {
                STLogger.LogErrorF(CharacterAssetDefine.LOG_ASSEMBLE_FAILED, "没有任何部件成功绑定");
                view.Destroy();
                return null;
            }

            int partCount = m_MainLook.parts.Count;
            STLogger.LogInfoF(CharacterAssetDefine.LOG_ASSEMBLE_DONE, moduleName, partCount, rendererCount);
            return view;
        }

        /// <summary>记录必要模板缺失时的诊断信息。</summary>
        /// <param name="moduleName">角色模块名。</param>
        /// <param name="characterBasePrefab">characterbase 模板。</param>
        /// <param name="smrRootPrefab">smrroot 模板。</param>
        /// <param name="boneNamesHolder">bonenames 骨骼名清单。</param>
        static void LogMissingTemplates(
            string moduleName,
            GameObject characterBasePrefab,
            GameObject smrRootPrefab,
            PartBoneNamesHolder boneNamesHolder)
        {
            bool hasBase = characterBasePrefab != null;
            bool hasSmrRoot = smrRootPrefab != null;
            bool hasBoneNames = boneNamesHolder != null;
            STLogger.LogErrorF(
                CharacterAssetDefine.LOG_ASSEMBLE_FAILED,
                string.Format("module={0}, characterbase={1}, smrroot={2}, bonenames={3}",
                    moduleName, hasBase, hasSmrRoot, hasBoneNames));
        }

        /// <summary>清空单次装配使用的临时容器，缓存资产引用保持不变。</summary>
        void ClearAssemblyState()
        {
            m_BoneByName.Clear();
            m_BoneSourceMaps.Clear();
            m_BoneSourceRoots.Clear();
            m_UsedMountNames.Clear();
            m_TempTransforms.Clear();
            m_TempMaterialNames.Clear();
            m_TempMaterials.Clear();
            m_ExternalConfigs.Clear();
            m_ExternalBoneByName.Clear();
        }

        /// <summary>按运行模式选择延迟销毁或立即销毁 Unity 对象。</summary>
        /// <param name="target">待销毁对象。</param>
        static void DestroyObject(UnityEngine.Object target)
        {
            bool isTargetNull = target == null;
            if (isTargetNull)
            {
                return;
            }

            bool isPlaying = Application.isPlaying;
            if (isPlaying)
            {
                UnityEngine.Object.Destroy(target);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
