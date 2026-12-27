namespace ST.Core
{
    using System;
    using System.IO;
    using UnityEditor;

    /// <summary>
    /// 角色构建器：构建前按目录约定给角色工程资源设置 Bundle 名，再收集 character/ 下的 AssetBundle。
    /// </summary>
    public partial class CharacterBuilder : ResourceBuilderBase
    {
        /// <summary>接受的前缀。</summary>
        static readonly string[] s_Prefixes =
        {
            BuildDefine.PREFIX_CHARACTER,
        };

        /// <summary>构造角色构建器。</summary>
        public CharacterBuilder()
            : base("CharacterBuilder", EResourceBuildScope.Character, s_Prefixes)
        {
        }

        /// <summary>
        /// 构建前按目录约定给角色工程的 FBX、材质、贴图、动画与 prefab 设置 Bundle 名。
        /// Bundle 规则：character/&lt;模块&gt;/model|mat|texture|animation|prefab，模块为 Assets/character 下的一级目录。
        /// </summary>
        /// <param name="context">本次打包上下文。</param>
        public override void Prepare(ResourceBuildContext context)
        {
            bool isContextNull = context == null;
            if (isContextNull)
            {
                return;
            }

            bool isRootMissing = !AssetDatabase.IsValidFolder(BuildDefine.CHARACTER_ROOT);
            if (isRootMissing)
            {
                context.AddWarning(string.Format("角色构建器跳过命名：缺少目录 {0}。", BuildDefine.CHARACTER_ROOT));
                return;
            }

            int assignedCount = AssignBundleNames();
            string message = string.Format("角色准备：按目录命名资源 {0} 个。", assignedCount);
            context.LogInfo(message);
        }

        /// <summary>扫描角色根目录下的全部资源并按模块目录与扩展名分配 Bundle 名。</summary>
        /// <returns>实际发生 Bundle 名变更的资源数量。</returns>
        static int AssignBundleNames()
        {
            string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { BuildDefine.CHARACTER_ROOT });
            int changedCount = 0;
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                bool isPathMissing = string.IsNullOrEmpty(assetPath);
                if (isPathMissing)
                {
                    continue;
                }

                bool isFolder = AssetDatabase.IsValidFolder(assetPath);
                if (isFolder)
                {
                    continue;
                }

                string bundleName;
                bool isAssigned = TryResolveBundleName(assetPath, out bundleName);
                if (!isAssigned)
                {
                    continue;
                }

                bool isChanged = SetAssetBundleName(assetPath, bundleName);
                if (isChanged)
                {
                    ++changedCount;
                }
            }

            return changedCount;
        }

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
