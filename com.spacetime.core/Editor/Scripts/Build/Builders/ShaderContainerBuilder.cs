using System.Collections.Generic;
#region LR Modify xlj ShaderContainer归属project
using ST.Core.Logging;
#endregion
using UnityEditor;
using UnityEngine;

namespace ST.Core
{
    #region LR Modify xlj ShaderContainer归属project
    // /// <summary>按 Shader 大类生成并刷新提交到包内的 ShaderContainer 预制体。</summary> 【旧】
    /// <summary>【新】按 Shader 大类生成并刷新 project 工程内的 ShaderContainer 预制体。</summary>
    #endregion
    public static class ShaderContainerBuilder
    {
        const string CONTAINER_FILE_NAME = "ShaderContainer.prefab"; // 大类容器文件名

        /// <summary>刷新全部大类的 ShaderContainer 预制体。</summary>
        //[MenuItem("Tools/Spacetime/Refresh Shader Containers")]
        public static void RefreshAll()
        {
            #region LR Modify xlj ShaderContainer归属project
            // ShaderBundleGroup[] groups = ShaderBuildConfig.groups; 【旧】
            // for (int i = 0; i < groups.Length; i++) 【旧】
            // { 【旧】
            //     ShaderBundleGroup group = groups[i]; 【旧】
            //     string directory = ShaderBuildConfig.GetGroupDirectory(group); 【旧】
            //     bool isDirectoryValid = AssetDatabase.IsValidFolder(directory); 【旧】
            //     if (!isDirectoryValid) 【旧】
            //     { 【旧】
            //         continue; 【旧】
            //     } 【旧】
            // 【旧】
            //     RefreshGroup(directory); 【旧】
            // } 【旧】
            // 【旧】
            // AssetDatabase.SaveAssets(); 【旧】
            // AssetDatabase.Refresh(); 【旧】
            string defaultOutputRoot = ShaderBuildConfig.DEFAULT_SHADER_CONTAINER_OUTPUT_ROOT; // 【新】project 默认容器根目录
            RefreshAll(defaultOutputRoot); // 【新】生成到 project 的 Assets/Shaders 目录
            #endregion
        }

        #region LR Modify xlj ShaderContainer归属project
        /// <summary>【新】刷新全部大类的 ShaderContainer 预制体到 project 指定目录。</summary>
        /// <param name="containerOutputRoot">【新】AssetDatabase 中的容器输出根目录。</param>
        public static void RefreshAll(string containerOutputRoot)
        {
            ShaderBundleGroup[] groups = ShaderBuildConfig.groups;
            for (int i = 0; i < groups.Length; i++)
            {
                ShaderBundleGroup group = groups[i];
                string sourceDirectory = ShaderBuildConfig.GetGroupDirectory(group);
                bool isSourceDirectoryValid = AssetDatabase.IsValidFolder(sourceDirectory);
                if (!isSourceDirectoryValid)
                {
                    continue;
                }

                string containerDirectory = ShaderBuildConfig.GetContainerDirectory(
                    containerOutputRoot, group);
                bool isContainerDirectoryReady = EnsureAssetFolder(containerDirectory);
                if (!isContainerDirectoryReady)
                {
                    STLogger.LogErrorF("刷新 ShaderContainer 失败：无法创建 project 目录 {0}。",
                        containerDirectory);
                    continue;
                }

                RefreshGroup(sourceDirectory, containerDirectory);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        #endregion

        #region LR Modify xlj ShaderContainer归属project
        // /// <summary>刷新单个大类目录下的容器预制体。</summary> 【旧】
        // /// <param name="directory">大类 Shader 目录。</param> 【旧】
        // static void RefreshGroup(string directory) 【旧】
        // { 【旧】
        //     List<Shader> shaders = new List<Shader>(CommonDefine.s_ListConst_16); 【旧】
        //     CollectAssets("t:Shader", directory, shaders); 【旧】
        // 【旧】
        //     List<ComputeShader> computeShaders = new List<ComputeShader>(CommonDefine.s_ListConst_16); 【旧】
        //     CollectAssets("t:ComputeShader", directory, computeShaders); 【旧】
        // 【旧】
        //     string prefabPath = directory + "/" + CONTAINER_FILE_NAME; 【旧】
        //     GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath); 【旧】
        //     bool hasExistingPrefab = existingPrefab != null; 【旧】
        //     GameObject root = null; 【旧】
        //     if (hasExistingPrefab) 【旧】
        //     { 【旧】
        //         root = PrefabUtility.LoadPrefabContents(prefabPath); 【旧】
        //     } 【旧】
        //     else 【旧】
        //     { 【旧】
        //         root = new GameObject("ShaderContainer", typeof(ShaderContainer)); 【旧】
        //     } 【旧】
        // 【旧】
        //     ShaderContainer container = root.GetComponent<ShaderContainer>(); 【旧】
        //     bool hasContainer = container != null; 【旧】
        //     if (!hasContainer) 【旧】
        //     { 【旧】
        //         container = root.AddComponent<ShaderContainer>(); 【旧】
        //     } 【旧】
        // 【旧】
        //     container.shaders = shaders.ToArray(); 【旧】
        //     container.computeShaders = computeShaders.ToArray(); 【旧】
        // 【旧】
        //     PrefabUtility.SaveAsPrefabAsset(root, prefabPath); 【旧】
        //     if (hasExistingPrefab) 【旧】
        //     { 【旧】
        //         PrefabUtility.UnloadPrefabContents(root); 【旧】
        //     } 【旧】
        //     else 【旧】
        //     { 【旧】
        //         Object.DestroyImmediate(root); 【旧】
        //     } 【旧】
        // } 【旧】
        /// <summary>【新】刷新单个大类在 project 目录下的容器预制体。</summary>
        /// <param name="sourceDirectory">【新】core 包的 Shader 源码目录。</param>
        /// <param name="containerDirectory">【新】project 的容器输出目录。</param>
        static void RefreshGroup(string sourceDirectory, string containerDirectory)
        {
            List<Shader> shaders = new List<Shader>(CommonDefine.s_ListConst_16);
            CollectAssets("t:Shader", sourceDirectory, shaders);

            List<ComputeShader> computeShaders = new List<ComputeShader>(CommonDefine.s_ListConst_16);
            CollectAssets("t:ComputeShader", sourceDirectory, computeShaders);

            string prefabPath = $"{containerDirectory}/{CONTAINER_FILE_NAME}";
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

            Shader[] shaderAssets = shaders.ToArray();
            ComputeShader[] computeShaderAssets = computeShaders.ToArray();
            container.shaders = shaderAssets;
            container.computeShaders = computeShaderAssets;

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            bool isSaved = savedPrefab != null;
            if (!isSaved)
            {
                STLogger.LogErrorF("保存 ShaderContainer 失败：{0}。", prefabPath);
            }

            if (hasExistingPrefab)
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            else
            {
                Object.DestroyImmediate(root);
            }
        }
        #endregion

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

        #region LR Modify xlj ShaderContainer归属project
        /// <summary>【新】确保 AssetDatabase 目录逐级存在，供容器生成使用。</summary>
        /// <param name="folderPath">【新】位于 Assets 下的目录路径。</param>
        /// <returns>【新】目录存在或创建成功时返回 true。</returns>
        static bool EnsureAssetFolder(string folderPath)
        {
            bool isFolderValid = AssetDatabase.IsValidFolder(folderPath);
            if (isFolderValid)
            {
                return true;
            }

            string normalizedPath = folderPath.Replace('\\', '/').TrimEnd('/');
            string[] pathParts = normalizedPath.Split('/');
            string currentPath = pathParts[0];
            for (int i = 1; i < pathParts.Length; i++)
            {
                string nextPath = $"{currentPath}/{pathParts[i]}";
                bool isNextPathValid = AssetDatabase.IsValidFolder(nextPath);
                if (!isNextPathValid)
                {
                    string createdFolderGuid = AssetDatabase.CreateFolder(currentPath, pathParts[i]);
                    bool isCreated = !string.IsNullOrEmpty(createdFolderGuid);
                    if (!isCreated)
                    {
                        return false;
                    }
                }

                currentPath = nextPath;
            }

            bool isReady = AssetDatabase.IsValidFolder(normalizedPath);
            return isReady;
        }
        #endregion
    }
}
