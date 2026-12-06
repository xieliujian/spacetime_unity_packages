using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace ST.Core
{
    /// <summary>
    /// UI 构建器，收集 ui/ 下的 AssetBundle，并在构建前按目录约定自动命名。
    /// </summary>
    public class UIBuilder : ResourceBuilderBase
    {
        /// <summary>接受的前缀。</summary>
        static readonly string[] s_Prefixes =
        {
            BuildDefine.PREFIX_UI,
        };

        /// <summary>UI 资源根目录。</summary>
        const string UI_ROOT = "Assets/UI";

        /// <summary>图集产物目录。</summary>
        const string UI_ATLAS_DIR = "Assets/UI/Atlas";

        /// <summary>图集 Bundle 名中间段。</summary>
        const string ATLAS_BUNDLE_SEGMENT = "atlas/";

        /// <summary>构造 UI 构建器。</summary>
        public UIBuilder()
            : base("UIBuilder", EResourceBuildScope.Ui, s_Prefixes)
        {
        }

        /// <summary>构建前给 UI prefab 与图集产物设置 Bundle 名。</summary>
        /// <param name="context">本次打包上下文。</param>
        public override void Prepare(ResourceBuildContext context)
        {
            int prefabCount = AssignPrefabBundleNames();
            int atlasCount = AssignAtlasBundleNames();
            context.LogInfoF("UI 命名：prefab {0} 个，图集 {1} 个。", prefabCount, atlasCount);
        }

        /// <summary>给 Assets/UI 下的 prefab 设置 ui/ 前缀的 Bundle 名。</summary>
        /// <returns>实际发生变更的数量。</returns>
        static int AssignPrefabBundleNames()
        {
            bool isRootMissing = !AssetDatabase.IsValidFolder(UI_ROOT);
            if (isRootMissing)
            {
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { UI_ROOT });
            int changedCount = 0;
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(assetPath))
                {
                    continue;
                }

                bool isAtlasPrefab = assetPath.StartsWith(UI_ATLAS_DIR + "/", StringComparison.Ordinal);
                if (isAtlasPrefab)
                {
                    continue;
                }

                string bundleName = BuildPrefabBundleName(assetPath);
                bool isChanged = SetAssetBundleName(assetPath, bundleName);
                if (isChanged)
                {
                    ++changedCount;
                }
            }

            return changedCount;
        }

        /// <summary>把 prefab 路径换算成 ui/ 前缀的小写 Bundle 名。</summary>
        /// <param name="assetPath">Assets/UI 下的 prefab 路径。</param>
        /// <returns>Bundle 名。</returns>
        static string BuildPrefabBundleName(string assetPath)
        {
            string relativePath = assetPath.Substring(UI_ROOT.Length + 1);
            string withoutExtension = Path.ChangeExtension(relativePath, null);
            string normalizedPath = withoutExtension.Replace('\\', '/').ToLowerInvariant();
            string bundleName = BuildDefine.PREFIX_UI + normalizedPath;
            return bundleName;
        }

        /// <summary>给图集产物设置 ui/atlas/&lt;图集名&gt; 的 Bundle 名。</summary>
        /// <returns>实际发生变更的数量。</returns>
        static int AssignAtlasBundleNames()
        {
            bool isAtlasMissing = !AssetDatabase.IsValidFolder(UI_ATLAS_DIR);
            if (isAtlasMissing)
            {
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { UI_ATLAS_DIR });
            int changedCount = 0;
            for (int i = 0; i < guids.Length; ++i)
            {
                string pngPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(pngPath))
                {
                    continue;
                }

                string directory = Path.GetDirectoryName(pngPath);
                string normalizedDirectory = directory.Replace('\\', '/');
                bool isRootAtlas = normalizedDirectory == UI_ATLAS_DIR;
                if (!isRootAtlas)
                {
                    continue;
                }

                string atlasBaseName = Path.GetFileNameWithoutExtension(pngPath);
                string atlasKey = atlasBaseName.ToLowerInvariant();
                string bundleName = BuildDefine.PREFIX_UI + ATLAS_BUNDLE_SEGMENT + atlasKey;

                List<string> assetPaths = new List<string>();
                assetPaths.Add(pngPath);
                AddAtlasSibling(assetPaths, UI_ATLAS_DIR + "/" + atlasBaseName + ".mat");
                AddAtlasSibling(assetPaths, UI_ATLAS_DIR + "/" + atlasBaseName + "Atlas.prefab");
                AddAtlasSibling(assetPaths, UI_ATLAS_DIR + "/" + atlasBaseName + "SpritesData.asset");

                for (int j = 0; j < assetPaths.Count; ++j)
                {
                    bool isChanged = SetAssetBundleName(assetPaths[j], bundleName);
                    if (isChanged)
                    {
                        ++changedCount;
                    }
                }
            }

            return changedCount;
        }

        /// <summary>图集附属资源存在时加入同一 Bundle。</summary>
        /// <param name="assetPaths">收集容器。</param>
        /// <param name="assetPath">候选资源路径。</param>
        static void AddAtlasSibling(List<string> assetPaths, string assetPath)
        {
            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            bool isExists = !string.IsNullOrEmpty(guid);
            if (isExists)
            {
                assetPaths.Add(assetPath);
            }
        }

        /// <summary>设置单个资源的 Bundle 名，变更后立即保存。</summary>
        /// <param name="assetPath">资源路径。</param>
        /// <param name="bundleName">目标 Bundle 名。</param>
        /// <returns>发生变更返回 true。</returns>
        static bool SetAssetBundleName(string assetPath, string bundleName)
        {
            AssetImporter importer = AssetImporter.GetAtPath(assetPath);
            bool isImporterNull = importer == null;
            if (isImporterNull)
            {
                return false;
            }

            bool isSame = importer.assetBundleName == bundleName;
            if (isSame)
            {
                return false;
            }

            importer.assetBundleName = bundleName;
            importer.SaveAndReimport();
            return true;
        }
    }
}
