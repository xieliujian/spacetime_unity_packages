namespace ST.Core
{
    using System;
    using System.IO;
    using UnityEditor;

    /// <summary>
    /// 角色构建器（partial）：把资源路径换算为 Bundle 名，并把 Bundle 名写入 AssetImporter。
    /// </summary>
    public partial class CharacterBuilder
    {
        /// <summary>根据资源在 Assets/character 下的相对路径与扩展名计算 Bundle 名。</summary>
        /// <param name="assetPath">资源路径。</param>
        /// <param name="bundleName">计算出的 Bundle 名。</param>
        /// <returns>资源属于角色导出范围时返回 true。</returns>
        static bool TryResolveBundleName(string assetPath, out string bundleName)
        {
            bundleName = string.Empty;
            string normalizedPath = assetPath.Replace('\\', '/');
            string rootPrefix = BuildDefine.CHARACTER_ROOT + "/";
            bool isUnderRoot = normalizedPath.StartsWith(rootPrefix, StringComparison.Ordinal);
            if (isUnderRoot)
            {
                string relativePath = normalizedPath.Substring(rootPrefix.Length);
                string[] parts = relativePath.Split('/');
                bool isModuleValid = parts.Length >= 2 && !string.IsNullOrEmpty(parts[0]);
                if (isModuleValid)
                {
                    string moduleName = parts[0].ToLowerInvariant();
                    string extension = Path.GetExtension(normalizedPath).ToLowerInvariant();
                    string segment = ResolveBundleSegment(normalizedPath, extension);
                    bool isSegmentValid = !string.IsNullOrEmpty(segment);
                    if (isSegmentValid)
                    {
                        bundleName = string.Format("{0}{1}/{2}", BuildDefine.PREFIX_CHARACTER, moduleName, segment);
                    }
                }
            }

            bool isResolved = !string.IsNullOrEmpty(bundleName);
            return isResolved;
        }

        /// <summary>按扩展名与路径段判断资源属于哪一种角色 Bundle。</summary>
        /// <param name="normalizedPath">把反斜杠归一为正斜杠后的资源路径。</param>
        /// <param name="extension">小写扩展名（含点）。</param>
        /// <returns>Bundle 尾段；不在导出范围内时返回空串。</returns>
        static string ResolveBundleSegment(string normalizedPath, string extension)
        {
            string segment = string.Empty;
            bool isPrefab = extension == ".prefab";
            bool isMaterial = extension == ".mat";
            bool isModelFile = extension == ".fbx";
            bool isTexture = IsTextureExtension(extension);
            if (isPrefab)
            {
                segment = BuildDefine.CHARACTER_PREFAB_SEGMENT;
            }
            else if (isMaterial)
            {
                segment = BuildDefine.CHARACTER_MATERIAL_SEGMENT;
            }
            else if (isModelFile)
            {
                bool isAnimation = normalizedPath.IndexOf(BuildDefine.CHARACTER_ANIMATION_DIRECTORY_MARK, StringComparison.Ordinal) >= 0;
                if (isAnimation)
                {
                    segment = BuildDefine.CHARACTER_ANIMATION_SEGMENT;
                }
                else
                {
                    segment = BuildDefine.CHARACTER_MODEL_SEGMENT;
                }
            }
            else if (isTexture)
            {
                segment = BuildDefine.CHARACTER_TEXTURE_SEGMENT;
            }

            return segment;
        }

        /// <summary>判断扩展名是否为受支持的贴图扩展名。</summary>
        /// <param name="extension">小写扩展名（含点）。</param>
        /// <returns>属于贴图扩展名时返回 true。</returns>
        static bool IsTextureExtension(string extension)
        {
            bool isKnown = false;
            for (int i = 0; i < BuildDefine.CHARACTER_TEXTURE_EXTENSIONS.Length; ++i)
            {
                bool isMatch = extension == BuildDefine.CHARACTER_TEXTURE_EXTENSIONS[i];
                if (isMatch)
                {
                    isKnown = true;
                    break;
                }
            }

            return isKnown;
        }

        /// <summary>给单个资源设置 Bundle 名，变更后立即保存。</summary>
        /// <param name="assetPath">资源路径。</param>
        /// <param name="bundleName">目标 Bundle 名。</param>
        /// <returns>发生变更返回 true。</returns>
        static bool SetAssetBundleName(string assetPath, string bundleName)
        {
            bool isChanged = false;
            AssetImporter importer = AssetImporter.GetAtPath(assetPath);
            bool isImporterNull = importer == null;
            if (!isImporterNull)
            {
                bool isSame = importer.assetBundleName == bundleName;
                if (!isSame)
                {
                    importer.assetBundleName = bundleName;
                    importer.SaveAndReimport();
                    isChanged = true;
                }
            }

            return isChanged;
        }
    }
}
