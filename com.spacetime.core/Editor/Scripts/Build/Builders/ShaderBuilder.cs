using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// Shader 构建器，收集 depend/shader_ 下的共享 AssetBundle，并提示未被收集的 depend 包。
    /// </summary>
    public class ShaderBuilder : ResourceBuilderBase
    {
        /// <summary>接受的前缀。</summary>
        static readonly string[] s_Prefixes =
        {
            BuildDefine.PREFIX_SHADER_DEPEND,
        };

        /// <summary>构造 Shader 构建器。</summary>
        public ShaderBuilder()
            : base("ShaderBuilder", EResourceBuildScope.Shader, s_Prefixes)
        {
        }

        /// <summary>打包前按大类刷新 ShaderContainer，确保 Bundle 内容器与 Shader 目录一致。</summary>
        /// <param name="context">本次打包上下文。</param>
        public override void Prepare(ResourceBuildContext context)
        {
            #region LR Modify xlj ShaderContainer归属project
            // ShaderContainerBuilder.RefreshAll(); 【旧】
            ResourceBuildOptions buildOptions = context.options; // 【新】读取本次打包参数
            string containerOutputRoot = buildOptions.shaderContainerOutputRoot; // 【新】project 容器根目录
            ShaderContainerBuilder.RefreshAll(containerOutputRoot); // 【新】只刷新 project 目录
            #endregion
        }

        /// <summary>判断 Bundle 是否属于 shader 共享依赖。</summary>
        /// <param name="bundleName">AssetBundle 逻辑路径。</param>
        public override bool IsBundleAccepted(string bundleName)
        {
            bool isPrefixMatch = base.IsBundleAccepted(bundleName);
            if (!isPrefixMatch)
            {
                return false;
            }

            bool hasBundleExtension = bundleName.EndsWith(
                BuildDefine.BUNDLE_EXTENSION, StringComparison.Ordinal);
            return hasBundleExtension;
        }

        /// <summary>收集 shader 共享依赖，并提示未被收集的 depend 包。</summary>
        /// <param name="context">本次打包上下文。</param>
        /// <param name="result">接收构建项的容器。</param>
        public override void Collect(ResourceBuildContext context, List<AssetBundleBuild> result)
        {
            WarnNonShaderDependBundles(context);
            base.Collect(context, result);
            CollectRuleBundles(context, result);
        }

        /// <summary>按分组规则收集 core Shader 目录。</summary>
        /// <param name="context">本次打包上下文。</param>
        /// <param name="result">接收构建项的容器。</param>
        void CollectRuleBundles(ResourceBuildContext context, List<AssetBundleBuild> result)
        {
            bool isResultNull = result == null;
            if (isResultNull)
            {
                return;
            }

            HashSet<string> usedAssets = CollectUsedAssets(result);
            #region LR Modify xlj ShaderContainer归属project
            ResourceBuildOptions buildOptions = context.options; // 【新】读取本次打包参数
            string containerOutputRoot = buildOptions.shaderContainerOutputRoot; // 【新】project 容器根目录
            #endregion
            ShaderBundleGroup[] groups = ShaderBuildConfig.groups;
            for (int i = 0; i < groups.Length; ++i)
            {
                ShaderBundleGroup group = groups[i];
                #region LR Modify xlj ShaderContainer归属project
                // string directory = ShaderBuildConfig.GetGroupDirectory(group); 【旧】
                string sourceDirectory = ShaderBuildConfig.GetGroupDirectory(group); // 【新】Shader 源码目录
                string containerDirectory = ShaderBuildConfig.GetContainerDirectory(
                    containerOutputRoot, group); // 【新】project 容器目录
                #endregion
                bool isFolderValid = AssetDatabase.IsValidFolder(sourceDirectory);
                if (!isFolderValid)
                {
                    string message = string.Format(
                        BuildDefine.LOG_SHADER_GROUP_MISSING, group.name, sourceDirectory);
                    context.AddWarning(message);
                    continue;
                }

                List<string> assets = FindShaderAssets(sourceDirectory, containerDirectory,
                    usedAssets, context);
                bool isAssetsEmpty = assets.Count == 0;
                if (isAssetsEmpty)
                {
                    string message = string.Format(
                        BuildDefine.LOG_SHADER_GROUP_EMPTY, group.name, sourceDirectory);
                    context.AddWarning(message);
                    continue;
                }

                AssetBundleBuild build = new AssetBundleBuild();
                build.assetBundleName = group.bundleName;
                build.assetNames = assets.ToArray();
                result.Add(build);

                string collected = string.Format(
                    BuildDefine.LOG_SHADER_GROUP_COLLECTED, group.name, assets.Count);
                context.LogInfo(collected);
            }
        }

        /// <summary>收集已由标签构建项占用的资源路径。</summary>
        /// <param name="builds">已有构建项。</param>
        /// <returns>已占用的资产路径集合。</returns>
        static HashSet<string> CollectUsedAssets(List<AssetBundleBuild> builds)
        {
            HashSet<string> usedAssets = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < builds.Count; ++i)
            {
                string[] assetNames = builds[i].assetNames;
                bool isAssetsMissing = assetNames == null;
                if (isAssetsMissing)
                {
                    continue;
                }

                for (int j = 0; j < assetNames.Length; ++j)
                {
                    usedAssets.Add(assetNames[j]);
                }
            }

            return usedAssets;
        }

        /// <summary>按 Shader、ComputeShader 与 Material 类型收集目录资产。</summary>
        #region LR Modify xlj ShaderContainer归属project
        // /// <param name="directory">AssetDatabase 目录。</param> 【旧】
        /// <param name="sourceDirectory">【新】Shader 与 ComputeShader 源码目录。</param>
        /// <param name="containerDirectory">【新】project 分组容器输出目录。</param>
        #endregion
        /// <param name="usedAssets">已被占用的资产路径。</param>
        /// <param name="context">本次打包上下文。</param>
        /// <returns>按路径排序的资产列表。</returns>
        #region LR Modify xlj ShaderContainer归属project
        // List<string> FindShaderAssets(string directory, HashSet<string> usedAssets,
        //     ResourceBuildContext context) 【旧】
        List<string> FindShaderAssets(string sourceDirectory, string containerDirectory,
            HashSet<string> usedAssets, ResourceBuildContext context)
        #endregion
        {
            List<string> assets = new List<string>(CommonDefine.s_ListConst_16);
            #region LR Modify xlj ShaderContainer归属project
            // CollectAssetsByType("t:Shader", directory, usedAssets, context, assets); 【旧】
            CollectAssetsByType("t:Shader", sourceDirectory, usedAssets, context, assets); // 【新】
            // CollectAssetsByType("t:ComputeShader", directory, usedAssets, context, assets); 【旧】
            CollectAssetsByType("t:ComputeShader", sourceDirectory, usedAssets, context, assets); // 【新】
            #region LR Modify xlj 收集project UIImageEffect变体
            // 原先未收集 ShaderVariantCollection。 【旧】
            // CollectAssetsByType("t:ShaderVariantCollection", sourceDirectory, usedAssets, context, assets); 【旧】
            CollectAssetsByType("t:ShaderVariantCollection", containerDirectory, usedAssets, context, assets); // 【新】
            #endregion
            // AddShaderContainer(directory, usedAssets, assets); 【旧】
            AddShaderContainer(containerDirectory, usedAssets, assets); // 【新】加入 project 容器
            #endregion
            // 材质随 Shader 一起进包，UI prefab 引用该材质后即可生成对 Shader Bundle 的依赖。
            #region LR Modify xlj ShaderContainer归属project
            // CollectAssetsByType("t:Material", directory, usedAssets, context, assets); 【旧】
            CollectAssetsByType("t:Material", sourceDirectory, usedAssets, context, assets); // 【新】
            #endregion
            assets.Sort(StringComparer.Ordinal);
            return assets;
        }

        #region LR Modify xlj ShaderContainer归属project
        // /// <summary>把大类 ShaderContainer 预制体加入同一 Shader Bundle。</summary> 【旧】
        /// <summary>【新】把 project 分组 ShaderContainer 预制体加入同一 Shader Bundle。</summary>
        // /// <param name="directory">大类 Shader 目录。</param> 【旧】
        /// <param name="containerDirectory">【新】project 分组容器目录。</param>
        #endregion
        /// <param name="usedAssets">已被占用的资产路径。</param>
        /// <param name="assets">接收资产路径的列表。</param>
        static void AddShaderContainer(string containerDirectory, HashSet<string> usedAssets,
            List<string> assets)
        {
            #region LR Modify xlj ShaderContainer归属project
            // string containerPath = directory + "/ShaderContainer.prefab"; 【旧】
            string containerPath = containerDirectory + "/ShaderContainer.prefab"; // 【新】
            #endregion
            bool isContainerExists = AssetDatabase.LoadAssetAtPath<GameObject>(containerPath) != null;
            bool isUsed = usedAssets.Contains(containerPath) || assets.Contains(containerPath);
            bool shouldAdd = isContainerExists && !isUsed;
            if (!shouldAdd)
            {
                return;
            }

            usedAssets.Add(containerPath);
            assets.Add(containerPath);
        }

        /// <summary>收集指定类型的资产并跳过已占用路径。</summary>
        void CollectAssetsByType(string filter, string directory, HashSet<string> usedAssets,
            ResourceBuildContext context, List<string> assets)
        {
            string[] guids = AssetDatabase.FindAssets(filter, new string[] { directory });
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                bool isPathEmpty = string.IsNullOrEmpty(assetPath);
                if (isPathEmpty)
                {
                    continue;
                }

                bool isUsed = usedAssets.Contains(assetPath) || assets.Contains(assetPath);
                if (isUsed)
                {
                    string message = string.Format(
                        BuildDefine.LOG_SHADER_ASSET_SKIPPED, assetPath);
                    context.AddWarning(message);
                    continue;
                }

                usedAssets.Add(assetPath);
                assets.Add(assetPath);
            }
        }

        /// <summary>对 depend 目录下非 shader 命名的包输出告警。</summary>
        /// <param name="context">本次打包上下文。</param>
        void WarnNonShaderDependBundles(ResourceBuildContext context)
        {
            List<string> allBundleNames = context.allBundleNames;
            for (int i = 0; i < allBundleNames.Count; ++i)
            {
                string bundleName = allBundleNames[i];
                bool isDepend = bundleName.StartsWith(
                    BuildDefine.PREFIX_DEPEND, StringComparison.Ordinal);
                if (!isDepend)
                {
                    continue;
                }

                bool isShaderDepend = bundleName.StartsWith(
                    BuildDefine.PREFIX_SHADER_DEPEND, StringComparison.Ordinal);
                if (isShaderDepend)
                {
                    continue;
                }

                string message = string.Format(
                    BuildDefine.LOG_DEPEND_NOT_SHARED, bundleName);
                context.AddWarning(message);
            }
        }
    }
}
