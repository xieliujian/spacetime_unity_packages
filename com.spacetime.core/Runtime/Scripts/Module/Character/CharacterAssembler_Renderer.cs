using ST.Core.Logging;
using System.Collections.Generic;
using UnityEngine;

namespace ST.Core
{
    /// <summary>角色组装器的渲染器部分：按 avatar 串部件加载 zout 网格与材质，绑定骨骼并写入 smrroot 挂载节点。</summary>
    public sealed partial class CharacterAssembler
    {
        /// <summary>逐个绑定 avatar 串中声明的部件渲染器。</summary>
        /// <param name="view">正在装配的角色视图，用于登记成功的渲染器。</param>
        /// <param name="smrRootTransform">实例化后的 smrroot 根节点。</param>
        /// <param name="moduleName">角色模块名。</param>
        /// <param name="boneNamesHolder">部件骨骼名清单。</param>
        /// <param name="look">该模块待绑定的外观部件列表。</param>
        /// <param name="boneByName">该模块骨骼名到 Transform 的映射。</param>
        void BindParts(
            CharacterView view,
            Transform smrRootTransform,
            string moduleName,
            PartBoneNamesHolder boneNamesHolder,
            CharacterAvatarLook look,
            Dictionary<string, Transform> boneByName)
        {
            m_UsedMountNames.Clear();
            int partCount = look.parts.Count;
            for (int i = 0; i < partCount; ++i)
            {
                CharacterAvatarPart part = look.parts[i];
                bool isBound = BindPart(
                    view, smrRootTransform, moduleName, boneNamesHolder, boneByName, part);
                if (isBound)
                {
                    m_UsedMountNames.Add(part.meshName);
                }
            }
        }

        /// <summary>绑定单个部件：设置网格、材质、骨骼与根骨骼；任意关键资源缺失时跳过该部件。</summary>
        /// <param name="view">正在装配的角色视图。</param>
        /// <param name="smrRootTransform">smrroot 根节点。</param>
        /// <param name="moduleName">角色模块名。</param>
        /// <param name="boneNamesHolder">部件骨骼名清单。</param>
        /// <param name="boneByName">该模块骨骼名到 Transform 的映射。</param>
        /// <param name="part">待绑定的部件描述。</param>
        /// <returns>部件绑定成功时返回 true。</returns>
        bool BindPart(
            CharacterView view,
            Transform smrRootTransform,
            string moduleName,
            PartBoneNamesHolder boneNamesHolder,
            Dictionary<string, Transform> boneByName,
            CharacterAvatarPart part)
        {
            bool isSuppressed = string.IsNullOrEmpty(part.materialListText);
            bool isMeshNameEmpty = string.IsNullOrEmpty(part.meshName);
            bool isPartInvalid = isSuppressed || isMeshNameEmpty;
            if (isPartInvalid)
            {
                return false;
            }

            Transform mount = smrRootTransform.Find(part.meshName);
            bool hasMount = mount != null;
            if (!hasMount)
            {
                LogPartSkipped(part.meshName, "smrroot 缺少挂载节点");
                return false;
            }

            SkinnedMeshRenderer renderer = mount.GetComponent<SkinnedMeshRenderer>();
            bool hasRenderer = renderer != null;
            if (!hasRenderer)
            {
                LogPartSkipped(part.meshName, "挂载节点缺少 SkinnedMeshRenderer");
                return false;
            }

            Mesh mesh = LoadMeshAsset(moduleName, part.meshName);
            bool hasMesh = mesh != null;
            if (!hasMesh)
            {
                LogPartSkipped(part.meshName, "zout 网格加载失败");
                return false;
            }

            string[] boneNames = boneNamesHolder.GetBoneNames(part.meshName);
            bool hasBoneNames = boneNames != null;
            if (!hasBoneNames)
            {
                LogPartSkipped(part.meshName, "bonenames 缺少骨骼记录");
                return false;
            }

            Transform[] bones = new Transform[boneNames.Length];
            bool isBoneComplete = true;
            string missingBoneName = string.Empty;
            for (int i = 0; i < boneNames.Length; ++i)
            {
                string boneName = boneNames[i];
                Transform bone;
                bool hasBone = boneByName.TryGetValue(boneName, out bone);
                if (!hasBone)
                {
                    missingBoneName = boneName;
                    isBoneComplete = false;
                    break;
                }

                bones[i] = bone;
            }

            if (!isBoneComplete)
            {
                string reason = string.Format("活骨架缺少骨骼 {0}", missingBoneName);
                LogPartSkipped(part.meshName, reason);
                return false;
            }

            string rootBoneName = boneNamesHolder.GetBoneRootName(part.meshName);
            Transform rootBone = null;
            bool hasRootBoneName = !string.IsNullOrEmpty(rootBoneName);
            if (hasRootBoneName)
            {
                bool hasRootBone = boneByName.TryGetValue(rootBoneName, out rootBone);
                if (!hasRootBone)
                {
                    string reason = string.Format("活骨架缺少根骨骼 {0}", rootBoneName);
                    LogPartSkipped(part.meshName, reason);
                    return false;
                }
            }

            AvatarStringParser.GetMaterialNames(part.materialListText, m_TempMaterialNames);
            int materialNameCount = m_TempMaterialNames.Count;
            bool hasMaterialNames = materialNameCount > 0;
            if (!hasMaterialNames)
            {
                LogPartSkipped(part.meshName, "材质列表为空");
                return false;
            }

            m_TempMaterials.Clear();
            for (int i = 0; i < materialNameCount; ++i)
            {
                string materialName = m_TempMaterialNames[i];
                Material material = LoadMaterialAsset(moduleName, materialName);
                bool hasMaterial = material != null;
                if (!hasMaterial)
                {
                    string reason = string.Format("材质加载失败 {0}", materialName);
                    LogPartSkipped(part.meshName, reason);
                    return false;
                }

                m_TempMaterials.Add(material);
            }

            // 网格子网格数可能多于材质数量，沿用旧预制体规则：不足时重复使用最后一个材质。
            int subMeshCount = mesh.subMeshCount;
            bool hasSubMesh = subMeshCount > 0;
            if (!hasSubMesh)
            {
                subMeshCount = 1;
            }

            int loadedMaterialCount = m_TempMaterials.Count;
            Material[] materials = new Material[subMeshCount];
            for (int i = 0; i < subMeshCount; ++i)
            {
                int materialIndex = Mathf.Min(i, loadedMaterialCount - 1);
                materials[i] = m_TempMaterials[materialIndex];
            }

            renderer.sharedMesh = mesh;
            renderer.sharedMaterials = materials;
            renderer.bones = bones;
            renderer.rootBone = rootBone;
            renderer.updateWhenOffscreen = true;
            renderer.gameObject.SetActive(true);
            renderer.enabled = true;
            view.RegisterRenderer(part.meshName, renderer);
            return true;
        }

        /// <summary>
        /// 把每个外部挂件作为独立角色实例挂到主角色挂点骨骼下，使用挂件自身骨架绑定网格后清理未使用节点。
        /// </summary>
        /// <param name="view">正在装配的角色视图。</param>
        void AttachExternalLooks(CharacterView view)
        {
            for (int i = 0; i < m_ExternalLookCount; ++i)
            {
                CharacterAvatarLook look = m_ExternalLooks[i];
                CharacterExternalAvatar config = m_ExternalConfigs[i];
                bool isLookEmpty = string.IsNullOrEmpty(look.characterName) || look.parts.Count == 0;
                if (isLookEmpty)
                {
                    continue;
                }

                string externalModule = look.characterName;
                GameObject smrRootPrefab = LoadPrefabAsset(externalModule, CharacterAssetDefine.PREFAB_SMR_ROOT);
                PartBoneNamesHolder boneNamesHolder = LoadBoneNamesAsset(externalModule);
                GameObject bonePrefab;
                string bonePrefabName;
                bool hasBonePrefab = TryLoadExternalBonePrefab(
                    externalModule, look, out bonePrefab, out bonePrefabName);
                bool hasTemplates = smrRootPrefab != null && boneNamesHolder != null && hasBonePrefab;
                if (!hasTemplates)
                {
                    STLogger.LogWarningF(CharacterAssetDefine.LOG_EXTERNAL_TEMPLATE_MISSING, externalModule);
                    continue;
                }

                string bindBoneName = config.bindBoneName;
                bool isBindBoneNameEmpty = string.IsNullOrEmpty(bindBoneName);
                if (isBindBoneNameEmpty)
                {
                    bindBoneName = CharacterAssetDefine.BIND_NODE_HEAD;
                }

                Transform bindBone;
                bool hasBindBone = m_BoneByName.TryGetValue(bindBoneName, out bindBone);
                if (!hasBindBone)
                {
                    STLogger.LogWarningF(CharacterAssetDefine.LOG_EXTERNAL_BIND_MISSING, bindBoneName);
                    continue;
                }

                GameObject externalRoot = new GameObject(externalModule);
                Transform externalTransform = externalRoot.transform;
                externalTransform.SetParent(bindBone, false);
                externalTransform.localPosition = config.offsetPosition;
                externalTransform.localEulerAngles = config.offsetEulerAngles;
                float scale = config.scale;
                bool isScaleInvalid = scale <= 0f;
                if (isScaleInvalid)
                {
                    scale = 1f;
                }

                externalTransform.localScale = Vector3.one * scale;
                GameObject skeleton = UnityEngine.Object.Instantiate(bonePrefab, externalTransform, false);
                skeleton.name = "skeleton";
                CollectBoneMap(skeleton.transform, m_ExternalBoneByName);
                GameObject smrRoot = UnityEngine.Object.Instantiate(smrRootPrefab, externalTransform, false);
                Transform smrRootTransform = smrRoot.transform;
                BindParts(view, smrRootTransform, externalModule, boneNamesHolder, look, m_ExternalBoneByName);
                bool hasBoundPart = m_UsedMountNames.Count > 0;
                if (!hasBoundPart)
                {
                    STLogger.LogWarningF(CharacterAssetDefine.LOG_EXTERNAL_EMPTY, externalModule);
                    DestroyObject(externalRoot);
                    continue;
                }

                PruneUnusedMounts(smrRootTransform);
            }
        }

        /// <summary>清理 smrroot 中未被本次外观使用的挂载节点，避免残留空渲染器。</summary>
        /// <param name="smrRootTransform">实例化后的 smrroot 根节点。</param>
        void PruneUnusedMounts(Transform smrRootTransform)
        {
            int childCount = smrRootTransform.childCount;
            for (int i = childCount - 1; i >= 0; --i)
            {
                Transform child = smrRootTransform.GetChild(i);
                string childName = child.name;
                bool isUsed = m_UsedMountNames.Contains(childName);
                if (isUsed)
                {
                    continue;
                }

                GameObject childObject = child.gameObject;
                childObject.SetActive(false);
                DestroyObject(childObject);
            }
        }

        /// <summary>输出部件被跳过时的统一警告日志。</summary>
        /// <param name="meshName">部件网格名。</param>
        /// <param name="reason">跳过原因。</param>
        static void LogPartSkipped(string meshName, string reason)
        {
            STLogger.LogWarningF(CharacterAssetDefine.LOG_PART_SKIPPED, meshName, reason);
        }
    }
}
