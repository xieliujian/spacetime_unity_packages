using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ST.Core
{
    /// <summary>按 Shader 大类生成并刷新提交到包内的 ShaderContainer 预制体。</summary>
    public static class ShaderContainerBuilder
    {
        const string CONTAINER_FILE_NAME = "ShaderContainer.prefab"; // 大类容器文件名

        /// <summary>刷新全部大类的 ShaderContainer 预制体。</summary>
        [MenuItem("Tools/Spacetime/Refresh Shader Containers")]
        public static void RefreshAll()
        {
            ShaderBundleGroup[] groups = ShaderBuildConfig.groups;
            for (int i = 0; i < groups.Length; i++)
            {
                ShaderBundleGroup group = groups[i];
                string directory = ShaderBuildConfig.GetGroupDirectory(group);
                bool isDirectoryValid = AssetDatabase.IsValidFolder(directory);
                if (!isDirectoryValid)
                {
                    continue;
                }

                RefreshGroup(directory);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>刷新单个大类目录下的容器预制体。</summary>
        /// <param name="directory">大类 Shader 目录。</param>
        static void RefreshGroup(string directory)
        {
            List<Shader> shaders = new List<Shader>(CommonDefine.s_ListConst_16);
            CollectAssets("t:Shader", directory, shaders);

            List<ComputeShader> computeShaders = new List<ComputeShader>(CommonDefine.s_ListConst_16);
            CollectAssets("t:ComputeShader", directory, computeShaders);

            string prefabPath = directory + "/" + CONTAINER_FILE_NAME;
            GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            bool hasExistingPrefab = existingPrefab != null;
            GameObject root = null;
            if (hasExistingPrefab)
            {
                root = PrefabUtility.LoadPrefabContents(prefabPath);
            }
            else
            {
                root = new GameObject("ShaderContainer", typeof(ShaderContainer));
            }

            ShaderContainer container = root.GetComponent<ShaderContainer>();
            bool hasContainer = container != null;
            if (!hasContainer)
            {
                container = root.AddComponent<ShaderContainer>();
            }

            container.shaders = shaders.ToArray();
            container.computeShaders = computeShaders.ToArray();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (hasExistingPrefab)
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            else
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>按类型收集目录资产并按路径排序。</summary>
        /// <typeparam name="T">Unity 资源类型。</typeparam>
        /// <param name="filter">AssetDatabase 类型过滤器。</param>
        /// <param name="directory">搜索目录。</param>
        /// <param name="result">接收资产的列表。</param>
        static void CollectAssets<T>(string filter, string directory, List<T> result) where T : Object
        {
            string[] guids = AssetDatabase.FindAssets(filter, new string[] { directory });
            List<string> paths = new List<string>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guids[i]));
            }

            paths.Sort(string.CompareOrdinal);
            for (int i = 0; i < paths.Count; i++)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(paths[i]);
                bool isAssetNull = asset == null;
                if (!isAssetNull)
                {
                    result.Add(asset);
                }
            }
        }
    }
}
