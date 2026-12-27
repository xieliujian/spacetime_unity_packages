using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// 角色 zout 导出器（partial）：导出 &lt;角色&gt;_prefab 组合资源，
    /// 即 characterbase.prefab、smrroot.prefab、bonetemplate.prefab 与 bonenames.asset。
    /// </summary>
    public static partial class CharacterZoutExporter
    {
        /// <summary>导出角色骨架根、蒙皮挂载根、全量骨骼模板与部件骨骼名清单。</summary>
        /// <param name="partFbxPaths">角色全部分部件 FBX 路径。</param>
        /// <param name="boneDir">zout 骨架 prefab 目录（&lt;部件&gt;.prefab）。</param>
        /// <param name="prefabDir">zout 组合 prefab 输出目录。</param>
        /// <param name="characterName">角色目录名，用于日志。</param>
        static void ExportCharacterPrefabs(
            List<string> partFbxPaths,
            string boneDir,
            string prefabDir,
            string characterName)
        {
            string baseFbxPath = FindPartFbxPath(partFbxPaths, CharacterZoutDefine.PART_BASE);
            ExportCharacterBasePrefab(baseFbxPath, prefabDir);
            ExportSmrRootPrefab(partFbxPaths, prefabDir);
            ExportBoneTemplatePrefab(baseFbxPath, boneDir, prefabDir);
            Debug.Log(string.Format(CharacterZoutDefine.LOG_PREFAB_SUMMARY, characterName));
        }

        /// <summary>在分部件 FBX 路径里找出指定部件名的路径。</summary>
        /// <param name="partFbxPaths">分部件 FBX 路径列表。</param>
        /// <param name="partName">部件名（不含扩展名）。</param>
        /// <returns>匹配的 FBX 路径。</returns>
        static string FindPartFbxPath(List<string> partFbxPaths, string partName)
        {
            for (int i = 0; i < partFbxPaths.Count; ++i)
            {
                string fbxPath = partFbxPaths[i];
                string name = Path.GetFileNameWithoutExtension(fbxPath);
                bool isMatch = string.Equals(name, partName, StringComparison.OrdinalIgnoreCase);
                if (isMatch)
                {
                    return fbxPath;
                }
            }

            throw new Exception(CharacterZoutDefine.ERR_MODEL_MISSING + partName);
        }

        /// <summary>导出 characterbase.prefab：基础骨架 + 空 Animator（控制器与 Avatar 运行时绑定）+ 骨骼索引表。</summary>
        /// <param name="baseFbxPath">基础骨架 FBX 路径。</param>
        /// <param name="prefabDir">zout 组合 prefab 输出目录。</param>
        static void ExportCharacterBasePrefab(string baseFbxPath, string prefabDir)
        {
            GameObject baseAsset = AssetDatabase.LoadAssetAtPath<GameObject>(baseFbxPath);
            bool isBaseNull = baseAsset == null;
            if (isBaseNull)
            {
                throw new Exception(CharacterZoutDefine.ERR_MODEL_MISSING + baseFbxPath);
            }

            GameObject root = UnityEngine.Object.Instantiate(baseAsset);
            root.name = CharacterZoutDefine.NAME_CHARACTER_BASE;
            RemoveRenderers(root);

            // 控制器与 Avatar 由运行时按角色装配，骨架根只保留空 Animator 占位
            Animator animator = root.GetComponent<Animator>();
            bool isAnimatorNull = animator == null;
            if (isAnimatorNull)
            {
                animator = root.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = null;
            animator.avatar = null;

            PartBoneDB boneDB = root.AddComponent<PartBoneDB>();
            boneDB.Collect();

            SavePrefabRoot(root, prefabDir + "/" + CharacterZoutDefine.FILE_CHARACTER_BASE_PREFAB);
            UnityEngine.Object.DestroyImmediate(root);
        }

        /// <summary>
        /// 导出 smrroot.prefab 与 bonenames.asset：每个蒙皮渲染器克隆成一个挂载节点，
        /// 清空网格 / 材质 / 骨骼引用，只保留节点变换、子网格数量与包围盒，运行时按部件名装配 zout 网格。
        /// </summary>
        /// <param name="partFbxPaths">角色全部分部件 FBX 路径。</param>
        /// <param name="prefabDir">zout 组合 prefab 输出目录。</param>
        static void ExportSmrRootPrefab(List<string> partFbxPaths, string prefabDir)
        {
            GameObject smrRoot = new GameObject(CharacterZoutDefine.NAME_SMR_ROOT);
            PartBoneNamesHolder boneNamesHolder = ScriptableObject.CreateInstance<PartBoneNamesHolder>();

            for (int i = 0; i < partFbxPaths.Count; ++i)
            {
                string fbxPath = partFbxPaths[i];
                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                bool isModelNull = modelAsset == null;
                if (isModelNull)
                {
                    throw new Exception(CharacterZoutDefine.ERR_MODEL_MISSING + fbxPath);
                }

                // 在实例上取渲染器，避免改动 FBX 资源本体
                GameObject modelInstance = UnityEngine.Object.Instantiate(modelAsset);
                List<SkinnedMeshRenderer> renderers = new List<SkinnedMeshRenderer>();
                modelInstance.GetComponentsInChildren(true, renderers);
                for (int j = 0; j < renderers.Count; ++j)
                {
                    SkinnedMeshRenderer source = renderers[j];
                    Mesh sourceMesh = source.sharedMesh;
                    bool isMeshNull = sourceMesh == null;
                    if (isMeshNull)
                    {
                        continue;
                    }

                    AppendSmrRootEntry(smrRoot.transform, boneNamesHolder, source);
                }

                UnityEngine.Object.DestroyImmediate(modelInstance);
            }

            string boneNamesPath = prefabDir + "/" + CharacterZoutDefine.FILE_BONE_NAMES_ASSET;
            SaveBoneNamesAsset(boneNamesPath, boneNamesHolder);

            string smrRootPath = prefabDir + "/" + CharacterZoutDefine.FILE_SMR_ROOT_PREFAB;
            SavePrefabRoot(smrRoot, smrRootPath);
            UnityEngine.Object.DestroyImmediate(smrRoot);
        }

        /// <summary>
        /// 把一个蒙皮渲染器克隆成 smrroot 的子节点，同时把它的根骨骼名与骨骼名顺序记入 bonenames 清单。
        /// </summary>
        /// <param name="smrRoot">smrroot 根节点。</param>
        /// <param name="holder">部件骨骼名清单。</param>
        /// <param name="source">FBX 实例上的源渲染器。</param>
        static void AppendSmrRootEntry(Transform smrRoot, PartBoneNamesHolder holder, SkinnedMeshRenderer source)
        {
            string partName = source.gameObject.name;
            holder.AddOrReplace(partName, source);

            GameObject clone = UnityEngine.Object.Instantiate(source.gameObject);
            clone.name = partName;
            SkinnedMeshRenderer cloneRenderer = clone.GetComponent<SkinnedMeshRenderer>();

            // 砍掉对源 FBX 的依赖：网格、材质与骨骼引用全部置空，只留长度信息
            cloneRenderer.sharedMesh = null;
            int materialCount = cloneRenderer.sharedMaterials.Length;
            cloneRenderer.sharedMaterials = new Material[materialCount];
            int boneCount = cloneRenderer.bones.Length;
            cloneRenderer.bones = new Transform[boneCount];
            cloneRenderer.rootBone = null;
            cloneRenderer.localBounds = NormalizeBounds(cloneRenderer.localBounds);

            Transform existing = smrRoot.Find(partName);
            bool hasExisting = existing != null;
            if (hasExisting)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }

            clone.transform.SetParent(smrRoot, true);
        }

        /// <summary>把异常大的包围盒收敛到固定半径，避免蒙皮网格默认包围盒撑爆裁剪。</summary>
        /// <param name="bounds">渲染器的本地包围盒。</param>
        /// <returns>收敛后的包围盒。</returns>
        static Bounds NormalizeBounds(Bounds bounds)
        {
            Vector3 extents = bounds.extents;
            bool isExtentXTooLarge = extents.x > CharacterZoutDefine.BOUNDS_EXTENT_LIMIT;
            bool isExtentYTooLarge = extents.y > CharacterZoutDefine.BOUNDS_EXTENT_LIMIT;
            bool isExtentZTooLarge = extents.z > CharacterZoutDefine.BOUNDS_EXTENT_LIMIT;
            bool isAbnormal = isExtentXTooLarge || isExtentYTooLarge || isExtentZTooLarge;
            if (isAbnormal)
            {
                float fallbackExtent = CharacterZoutDefine.BOUNDS_EXTENT_FALLBACK;
                Bounds fallback = new Bounds(Vector3.zero, Vector3.zero);
                fallback.extents = new Vector3(fallbackExtent, fallbackExtent, fallbackExtent);
                return fallback;
            }

            return bounds;
        }

        /// <summary>写出 bonenames.asset；已存在时原地复制内容以保留 GUID 与 Bundle 名。</summary>
        /// <param name="assetPath">bonenames.asset 的输出路径。</param>
        /// <param name="holder">本次导出的骨骼名清单。</param>
        static void SaveBoneNamesAsset(string assetPath, PartBoneNamesHolder holder)
        {
            PartBoneNamesHolder existingHolder = AssetDatabase.LoadAssetAtPath<PartBoneNamesHolder>(assetPath);
            bool hasExisting = existingHolder != null;
            if (hasExisting)
            {
                EditorUtility.CopySerialized(holder, existingHolder);
                EditorUtility.SetDirty(existingHolder);
                UnityEngine.Object.DestroyImmediate(holder);
            }
            else
            {
                AssetDatabase.CreateAsset(holder, assetPath);
            }
        }

        /// <summary>
        /// 导出 bonetemplate.prefab：以 characterbase 骨架为底，把各部件的骨骼按名字合并成一张全量骨骼表，
        /// 全部拉平为根节点的直接子节点并挂 PartBoneDB，供运行时按骨骼名查找。
        /// </summary>
        /// <param name="baseFbxPath">基础骨架 FBX 路径。</param>
        /// <param name="boneDir">zout 骨架 prefab 目录。</param>
        /// <param name="prefabDir">zout 组合 prefab 输出目录。</param>
        static void ExportBoneTemplatePrefab(string baseFbxPath, string boneDir, string prefabDir)
        {
            GameObject root = new GameObject(CharacterZoutDefine.NAME_BONE_TEMPLATE);
            AttachBaseSkeleton(root.transform, baseFbxPath);

            List<string> bonePrefabPaths = CollectPrefabFiles(boneDir);
            for (int i = 0; i < bonePrefabPaths.Count; ++i)
            {
                string prefabPath = bonePrefabPaths[i];
                string partName = Path.GetFileNameWithoutExtension(prefabPath);
                bool isBasePart = partName == CharacterZoutDefine.PART_BASE;
                bool isExpPart = partName == CharacterZoutDefine.PART_EXP;
                bool isSkip = isBasePart || isExpPart;
                if (isSkip)
                {
                    continue;
                }

                GameObject partAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                bool isPartNull = partAsset == null;
                if (isPartNull)
                {
                    throw new Exception(CharacterZoutDefine.ERR_MODEL_MISSING + prefabPath);
                }

                GameObject partClone = UnityEngine.Object.Instantiate(partAsset);
                int childCount = partClone.transform.childCount;
                if (childCount > 0)
                {
                    Transform firstBone = partClone.transform.GetChild(0);
                    MergeBoneByName(firstBone, root.transform);
                }

                UnityEngine.Object.DestroyImmediate(partClone);
            }

            FlattenChildren(root.transform);

            PartBoneDB boneDB = root.AddComponent<PartBoneDB>();
            boneDB.Collect();

            string prefabPathOut = prefabDir + "/" + CharacterZoutDefine.FILE_BONE_TEMPLATE_PREFAB;
            SavePrefabRoot(root, prefabPathOut);
            UnityEngine.Object.DestroyImmediate(root);
        }

        /// <summary>在骨骼模板根下挂一份去掉渲染器的 characterbase 基础骨架。</summary>
        /// <param name="root">骨骼模板根节点。</param>
        /// <param name="baseFbxPath">基础骨架 FBX 路径。</param>
        static void AttachBaseSkeleton(Transform root, string baseFbxPath)
        {
            GameObject baseAsset = AssetDatabase.LoadAssetAtPath<GameObject>(baseFbxPath);
            bool isBaseNull = baseAsset == null;
            if (isBaseNull)
            {
                throw new Exception(CharacterZoutDefine.ERR_MODEL_MISSING + baseFbxPath);
            }

            GameObject baseClone = UnityEngine.Object.Instantiate(baseAsset);
            baseClone.name = CharacterZoutDefine.NAME_CHARACTER_BASE;
            RemoveRenderers(baseClone);
            baseClone.transform.SetParent(root, false);
        }

        /// <summary>去掉实例及全部子节点上的渲染器组件，只保留 Transform 层级。</summary>
        /// <param name="instance">模型实例。</param>
        static void RemoveRenderers(GameObject instance)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; ++i)
            {
                UnityEngine.Object.DestroyImmediate(renderers[i]);
            }
        }

        /// <summary>把所有后代 Transform 拉平为根节点的直接子节点（保留世界变换）。</summary>
        /// <param name="root">骨骼模板根节点。</param>
        static void FlattenChildren(Transform root)
        {
            Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allTransforms.Length; ++i)
            {
                Transform current = allTransforms[i];
                bool isRoot = current == root;
                if (isRoot)
                {
                    continue;
                }

                current.SetParent(root, true);
            }
        }

        /// <summary>
        /// 按骨骼名把源骨骼合并到目标根：目标下已有同名节点时递归合并子节点，
        /// 没有同名节点时把整棵子树挂到目标根下。
        /// </summary>
        /// <param name="sourceBone">待合并的源骨骼节点。</param>
        /// <param name="targetRoot">目标根节点（骨骼模板根）。</param>
        static void MergeBoneByName(Transform sourceBone, Transform targetRoot)
        {
            bool isSourceNull = sourceBone == null;
            if (isSourceNull)
            {
                return;
            }

            Transform targetBone = FindTransformByName(targetRoot, sourceBone.name);
            bool isTargetNull = targetBone == null;
            if (isTargetNull)
            {
                sourceBone.SetParent(targetRoot, true);
                return;
            }

            // 合并过程中子节点会被挂到目标骨骼下而离开源节点，这里用下标补偿处理
            int childIndex = 0;
            int lastChildCount = sourceBone.childCount;
            int startChildCount = lastChildCount;
            for (int i = 0; i < startChildCount; i++)
            {
                Transform child = sourceBone.GetChild(childIndex);
                MergeBoneByName(child, targetBone);
                bool isChildCountUnchanged = sourceBone.childCount == lastChildCount;
                if (isChildCountUnchanged)
                {
                    childIndex++;
                }

                lastChildCount = sourceBone.childCount;
            }
        }

        /// <summary>在节点子树中按名字深度优先查找 Transform。</summary>
        /// <param name="root">查找根节点。</param>
        /// <param name="transformName">目标节点名。</param>
        /// <returns>第一个同名节点；找不到时返回 null。</returns>
        static Transform FindTransformByName(Transform root, string transformName)
        {
            bool isRootNull = root == null;
            if (isRootNull)
            {
                return null;
            }

            bool isNameMatch = root.name == transformName;
            if (isNameMatch)
            {
                return root;
            }

            int childCount = root.childCount;
            for (int i = 0; i < childCount; i++)
            {
                Transform child = root.GetChild(i);
                Transform result = FindTransformByName(child, transformName);
                bool isFound = result != null;
                if (isFound)
                {
                    return result;
                }
            }

            return null;
        }

        /// <summary>把根节点保存为 prefab 资产（同名资产原地覆盖以保留 GUID）。</summary>
        /// <param name="root">待保存的根节点。</param>
        /// <param name="prefabPath">prefab 输出路径。</param>
        static void SavePrefabRoot(GameObject root, string prefabPath)
        {
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            bool isSaveFailed = savedPrefab == null;
            if (isSaveFailed)
            {
                throw new Exception(CharacterZoutDefine.ERR_PREFAB_SAVE_FAILED + prefabPath);
            }
        }
    }
}
