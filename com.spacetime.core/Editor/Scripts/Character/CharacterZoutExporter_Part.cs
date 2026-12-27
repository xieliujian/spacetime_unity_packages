using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// 角色 zout 导出器（partial）：单部件的 mesh、bone 骨架 prefab 与依赖摘要导出，
    /// 以及 FBX / prefab 收集、目录创建和依赖数据写出等文件工具。
    /// </summary>
    public static partial class CharacterZoutExporter
    {
        /// <summary>导出单个 FBX 部件的 mesh、bone 骨架 prefab 与依赖摘要。</summary>
        /// <param name="partName">部件名（FBX 文件名，不含扩展名）。</param>
        /// <param name="fbxPath">部件 FBX 的资源路径。</param>
        /// <param name="matDir">角色材质目录。</param>
        /// <param name="meshDir">zout 网格输出目录。</param>
        /// <param name="boneDir">zout 骨架输出目录。</param>
        /// <param name="exportedMeshNames">跨部件去重用的网格名集合。</param>
        /// <param name="meshSummary">与 partNames 对齐的网格名摘要（以竖线分隔）。</param>
        /// <param name="materialSummary">与 partNames 对齐的材质名摘要（以竖线分隔）。</param>
        static void ExportPart(
            string partName,
            string fbxPath,
            string matDir,
            string meshDir,
            string boneDir,
            HashSet<string> exportedMeshNames,
            List<string> meshSummary,
            List<string> materialSummary)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            bool isModelNull = model == null;
            if (isModelNull)
            {
                throw new Exception(CharacterZoutDefine.ERR_MODEL_MISSING + fbxPath);
            }

            List<SkinnedMeshRenderer> renderers = new List<SkinnedMeshRenderer>();
            model.GetComponentsInChildren(true, renderers);
            List<string> meshNames = new List<string>();
            List<string> materialNames = new List<string>();
            for (int i = 0; i < renderers.Count; ++i)
            {
                SkinnedMeshRenderer renderer = renderers[i];
                Mesh sourceMesh = renderer.sharedMesh;
                bool isMeshNull = sourceMesh == null;
                if (isMeshNull)
                {
                    continue;
                }

                string meshName = renderer.gameObject.name;
                bool isFirstExport = exportedMeshNames.Add(meshName);
                if (isFirstExport)
                {
                    ExportMesh(meshName, sourceMesh, meshDir);
                }

                meshNames.Add(meshName);
                List<string> meshMaterialNames = FindMaterialNames(matDir, meshName);
                for (int j = 0; j < meshMaterialNames.Count; ++j)
                {
                    string materialName = meshMaterialNames[j];
                    bool isMaterialKnown = materialNames.Contains(materialName);
                    if (!isMaterialKnown)
                    {
                        materialNames.Add(materialName);
                    }
                }
            }

            ExportBonePrefab(partName, model, boneDir);
            meshSummary.Add(string.Join(CharacterZoutDefine.LIST_SPLIT_CHAR, meshNames.ToArray()));
            materialSummary.Add(string.Join(CharacterZoutDefine.LIST_SPLIT_CHAR, materialNames.ToArray()));
        }

        /// <summary>按网格名在角色 mat 目录中查找对应的材质资产名（FBX 内材质可能只是默认占位）。</summary>
        /// <param name="matDir">角色材质目录。</param>
        /// <param name="meshName">网格节点名。</param>
        /// <returns>以“角色名_网格名”为前缀的材质名列表，按名字排序。</returns>
        static List<string> FindMaterialNames(string matDir, string meshName)
        {
            List<string> result = new List<string>();
            bool isValidFolder = AssetDatabase.IsValidFolder(matDir);
            if (!isValidFolder)
            {
                return result;
            }

            string characterDir = Path.GetDirectoryName(matDir);
            string characterName = Path.GetFileName(characterDir);
            string prefix = characterName + "_" + meshName;
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { matDir });
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                string materialName = Path.GetFileNameWithoutExtension(assetPath);
                bool isMatch = materialName.StartsWith(prefix, StringComparison.Ordinal);
                if (isMatch)
                {
                    result.Add(materialName);
                }
            }

            result.Sort(StringComparer.Ordinal);
            return result;
        }

        /// <summary>把 FBX 内的 Mesh 复制为独立 .mesh 资产；已存在时原地覆盖内容以保留 GUID 与 Bundle 名。</summary>
        /// <param name="meshName">网格资产名。</param>
        /// <param name="sourceMesh">FBX 内的源网格。</param>
        /// <param name="meshDir">zout 网格输出目录。</param>
        static void ExportMesh(string meshName, Mesh sourceMesh, string meshDir)
        {
            string meshPath = meshDir + "/" + meshName + CharacterZoutDefine.EXT_MESH;
            Mesh meshCopy = UnityEngine.Object.Instantiate(sourceMesh);
            meshCopy.name = meshName;

            Mesh existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool hasExisting = existingMesh != null;
            if (hasExisting)
            {
                EditorUtility.CopySerialized(meshCopy, existingMesh);
                EditorUtility.SetDirty(existingMesh);
                UnityEngine.Object.DestroyImmediate(meshCopy);
            }
            else
            {
                AssetDatabase.CreateAsset(meshCopy, meshPath);
            }
        }

        /// <summary>导出只保留 Transform 层级的骨架 prefab（去掉渲染组件）。</summary>
        /// <param name="partName">部件名，作为骨架 prefab 文件名。</param>
        /// <param name="model">已加载的 FBX 模型。</param>
        /// <param name="boneDir">zout 骨架输出目录。</param>
        static void ExportBonePrefab(string partName, GameObject model, string boneDir)
        {
            string prefabPath = boneDir + "/" + partName + CharacterZoutDefine.EXT_PREFAB;
            GameObject instance = UnityEngine.Object.Instantiate(model);
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; ++i)
            {
                UnityEngine.Object.DestroyImmediate(renderers[i]);
            }

            UnityEngine.Object savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            bool isSaveFailed = savedPrefab == null;
            if (isSaveFailed)
            {
                throw new Exception(CharacterZoutDefine.ERR_PREFAB_SAVE_FAILED + prefabPath);
            }
        }

        /// <summary>收集目录下的全部 FBX 路径并按名字排序。</summary>
        /// <param name="directory">要扫描的资源目录。</param>
        /// <returns>按序排列的 FBX 资源路径列表。</returns>
        static List<string> CollectFbxFiles(string directory)
        {
            List<string> result = new List<string>();
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { directory });
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                bool isFbx = assetPath.EndsWith(CharacterZoutDefine.EXT_FBX, StringComparison.OrdinalIgnoreCase);
                if (isFbx)
                {
                    result.Add(assetPath);
                }
            }

            result.Sort(StringComparer.Ordinal);
            return result;
        }

        /// <summary>收集目录下的全部 prefab 路径并按名字排序。</summary>
        /// <param name="directory">要扫描的资源目录。</param>
        /// <returns>按序排列的 prefab 资源路径列表。</returns>
        static List<string> CollectPrefabFiles(string directory)
        {
            List<string> result = new List<string>();
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { directory });
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                bool isPrefab = assetPath.EndsWith(CharacterZoutDefine.EXT_PREFAB, StringComparison.OrdinalIgnoreCase);
                if (isPrefab)
                {
                    result.Add(assetPath);
                }
            }

            result.Sort(StringComparer.Ordinal);
            return result;
        }

        /// <summary>递归创建 AssetDatabase 目录。</summary>
        /// <param name="folderPath">要确保存在的目录资源路径。</param>
        static void EnsureFolder(string folderPath)
        {
            bool isValid = AssetDatabase.IsValidFolder(folderPath);
            if (isValid)
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
            string leaf = Path.GetFileName(folderPath);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        /// <summary>写出 zout 依赖数据 JSON（部件 → 网格 / 材质，动画清单）。</summary>
        /// <param name="dataPath">依赖数据输出路径。</param>
        /// <param name="characterName">角色目录名。</param>
        /// <param name="partNames">部件名列表。</param>
        /// <param name="meshSummary">与 partNames 对齐的网格名摘要。</param>
        /// <param name="materialSummary">与 partNames 对齐的材质名摘要。</param>
        /// <param name="animationNames">动画片段名列表。</param>
        static void WriteDependData(
            string dataPath,
            string characterName,
            List<string> partNames,
            List<string> meshSummary,
            List<string> materialSummary,
            List<string> animationNames)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("{\n");
            builder.Append("  \"character\": \"").Append(characterName).Append("\",\n");
            builder.Append("  \"parts\": [\n");
            for (int i = 0; i < partNames.Count; ++i)
            {
                builder.Append("    {\"part\": \"").Append(partNames[i]).Append("\"");
                builder.Append(", \"meshes\": \"").Append(meshSummary[i]).Append("\"");
                builder.Append(", \"materials\": \"").Append(materialSummary[i]).Append("\"}");
                bool isLast = i + 1 == partNames.Count;
                if (isLast)
                {
                    builder.Append("\n");
                }
                else
                {
                    builder.Append(",\n");
                }
            }

            builder.Append("  ],\n");
            builder.Append("  \"animations\": [");
            for (int i = 0; i < animationNames.Count; ++i)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append("\"").Append(animationNames[i]).Append("\"");
            }

            builder.Append("]\n}\n");
            File.WriteAllText(dataPath, builder.ToString(), new UTF8Encoding(false));
        }
    }
}
