using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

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

        /// <summary>面板预制体与面板运行资源根目录。</summary>
        const string PANEL_UI_ROOT = "Assets/UI/PanelUI";

        /// <summary>图集产物目录。</summary>
        const string UI_ATLAS_DIR = "Assets/UI/Atlas";

        /// <summary>图集源资源目录。</summary>
        const string UI_ATLAS_RESOURCES_DIR = "Assets/UI/AtlasResources";

        /// <summary>UI 普通纹理目录。</summary>
        const string UI_TEXTURE_DIR = "Assets/UI/Texture";

        /// <summary>共享 UI 扩展资源目录。</summary>
        const string UI_EXTEND_DIR = "Assets/UI/Extend";

        /// <summary>共享运行时字体及其 TMP FontAsset、材质所在目录。</summary>
        const string UI_FONT_DIR = "Assets/UI/Font";

        /// <summary>字体资源 Bundle 名称前缀。</summary>
        const string FONT_BUNDLE_PREFIX = "ui/font/";

        /// <summary>图集 Bundle 名中间段。</summary>
        const string ATLAS_BUNDLE_SEGMENT = "atlas/";

        /// <summary>共享 UI 扩展资源 Bundle 名。</summary>
        const string EXTEND_BUNDLE_NAME = BuildDefine.PREFIX_UI + "extend";

        /// <summary>构造 UI 构建器。</summary>
        public UIBuilder()
            : base("UIBuilder", EResourceBuildScope.Ui, s_Prefixes)
        {
        }

        /// <summary>构建前给 UI prefab、图集、普通纹理与扩展资源设置 Bundle 名。</summary>
        /// <param name="context">本次打包上下文。</param>
        public override void Prepare(ResourceBuildContext context)
        {
            int slicedSpriteCount;
            int atlasSpriteCount = CountAtlasSprites(out slicedSpriteCount);
            int reboundCount = RebindPrefabSprites();
            int sourceSpriteDataCount;
            int atlasSpriteDataCount;
            int atlasPrefabCount;
            SpritesDataBuilder.RefreshAllForBuild(out sourceSpriteDataCount, out atlasSpriteDataCount,
                out atlasPrefabCount);
            bool isAtlasDataSynced = atlasSpriteDataCount == atlasPrefabCount;
            if (!isAtlasDataSynced)
            {
                string error = string.Format(
                    "UI 准备失败：图集数据 {0} 个，Atlas Prefab {1} 个，两者数量不一致。",
                    atlasSpriteDataCount, atlasPrefabCount);
                context.AddError(error);
            }

            int prefabCount = AssignPrefabBundleNames();
            int atlasCount = AssignAtlasBundleNames();
            int textureCount = AssignTextureBundleNames();
            int extendCount = AssignExtendBundleNames();
            int fontCount = AssignFontBundleNames();
            string message = string.Format(
                "UI 准备：图集 sprite {0} 个（九宫格 {1} 个），源图集数据 {2} 个，图集数据 {3} 个，" +
                "Atlas Prefab {4} 个，重绑 prefab {5} 个，命名 prefab {6} 个，命名图集 {7} 个，" +
                    "命名纹理 {8} 个，命名扩展资源 {9} 个，命名字体资源 {10} 个。",
                atlasSpriteCount, slicedSpriteCount, sourceSpriteDataCount, atlasSpriteDataCount, atlasPrefabCount,
                reboundCount, prefabCount, atlasCount, textureCount, extendCount, fontCount);
            context.LogInfo(message);
        }

        /// <summary>
        /// 给共享字体的源字体、TMP FontAsset 与配套材质设置同一个逻辑字体 Bundle。
        /// 这些资源显式归属后，引用 TMP 的 prefab Bundle 只保留外部依赖，不再各自内嵌字体。
        /// </summary>
        /// <returns>实际发生 Bundle 名变化的资源数量。</returns>
        static int AssignFontBundleNames()
        {
            bool isRootMissing = !AssetDatabase.IsValidFolder(UI_FONT_DIR);
            if (isRootMissing)
            {
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { UI_FONT_DIR });
            List<string> assetPaths = new List<string>();
            List<string> sourceFontStems = new List<string>();
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                bool isPathMissing = string.IsNullOrEmpty(assetPath) || AssetDatabase.IsValidFolder(assetPath);
                if (isPathMissing)
                {
                    continue;
                }

                assetPaths.Add(assetPath);
                string extension = Path.GetExtension(assetPath).ToLowerInvariant();
                bool isSourceFont = extension == ".ttf" || extension == ".otf" || extension == ".ttc";
                if (isSourceFont)
                {
                    sourceFontStems.Add(Path.GetFileNameWithoutExtension(assetPath));
                }
            }

            int changedCount = 0;
            for (int i = 0; i < assetPaths.Count; ++i)
            {
                string assetPath = assetPaths[i];
                string fileName = Path.GetFileNameWithoutExtension(assetPath);
                string matchedStem = ResolveFontStem(fileName, sourceFontStems);
                string bundleName = FONT_BUNDLE_PREFIX + matchedStem.ToLowerInvariant();
                bool isChanged = SetAssetBundleName(assetPath, bundleName);
                if (isChanged)
                {
                    ++changedCount;
                }
            }

            return changedCount;
        }

        /// <summary>按最长前缀把 TMP FontAsset 和字体材质归到对应源字体。</summary>
        /// <param name="fileName">不含扩展名的资源文件名。</param>
        /// <param name="sourceFontStems">Font 目录中的源字体文件名。</param>
        /// <returns>匹配的源字体名；没有匹配时返回资源自身文件名。</returns>
        static string ResolveFontStem(string fileName, List<string> sourceFontStems)
        {
            string matchedStem = fileName;
            int matchedLength = -1;
            for (int i = 0; i < sourceFontStems.Count; ++i)
            {
                string sourceStem = sourceFontStems[i];
                bool isPrefix = fileName.StartsWith(sourceStem, StringComparison.OrdinalIgnoreCase);
                if (isPrefix && sourceStem.Length > matchedLength)
                {
                    matchedStem = sourceStem;
                    matchedLength = sourceStem.Length;
                }
            }

            return matchedStem;
        }

        /// <summary>统计图集里的 sprite 数量与九宫格数量，用于日志排查。</summary>
        /// <param name="slicedSpriteCount">带九宫格边框的 sprite 数量。</param>
        /// <returns>sprite 数量。</returns>
        static int CountAtlasSprites(out int slicedSpriteCount)
        {
            Dictionary<string, Sprite> spriteMap = BuildAtlasSpriteMap();
            int borderCount = 0;
            foreach (KeyValuePair<string, Sprite> pair in spriteMap)
            {
                Sprite sprite = pair.Value;
                Vector4 border = sprite.border;
                bool hasBorder = border != Vector4.zero;
                if (hasBorder)
                {
                    ++borderCount;
                }
            }

            slicedSpriteCount = borderCount;
            int spriteCount = spriteMap.Count;
            return spriteCount;
        }

        /// <summary>把 PanelUI 预制体里的散图 sprite 换成同名图集 sprite。</summary>
        /// <returns>发生变更的 prefab 数量。</returns>
        static int RebindPrefabSprites()
        {
            Dictionary<string, Sprite> spriteMap = BuildAtlasSpriteMap();
            bool isMapEmpty = spriteMap.Count == 0;
            if (isMapEmpty)
            {
                return 0;
            }

            bool isRootMissing = !AssetDatabase.IsValidFolder(PANEL_UI_ROOT);
            if (isRootMissing)
            {
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PANEL_UI_ROOT });
            int changedCount = 0;
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(assetPath))
                {
                    continue;
                }

                bool isChanged = PreparePrefab(assetPath, spriteMap);
                if (isChanged)
                {
                    ++changedCount;
                }
            }

            return changedCount;
        }

        /// <summary>读取 Assets/UI/Atlas 下的图集 sprite，按名字建索引。</summary>
        /// <returns>sprite 名到 sprite 的映射。</returns>
        static Dictionary<string, Sprite> BuildAtlasSpriteMap()
        {
            Dictionary<string, Sprite> spriteMap = new Dictionary<string, Sprite>();
            bool isAtlasMissing = !AssetDatabase.IsValidFolder(UI_ATLAS_DIR);
            if (isAtlasMissing)
            {
                return spriteMap;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { UI_ATLAS_DIR });
            for (int i = 0; i < guids.Length; ++i)
            {
                string pngPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                string directory = Path.GetDirectoryName(pngPath);
                bool isRootAtlas = directory.Replace('\\', '/') == UI_ATLAS_DIR;
                if (!isRootAtlas)
                {
                    continue;
                }

                // 强制重导入，确保图集导入规则与 tpsheet 里的九宫格信息生效。
                AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
                UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(pngPath);
                for (int j = 0; j < assets.Length; ++j)
                {
                    Sprite sprite = assets[j] as Sprite;
                    bool isSpriteNull = sprite == null;
                    if (isSpriteNull)
                    {
                        continue;
                    }

                    spriteMap[sprite.name] = sprite;
                }
            }

            return spriteMap;
        }

        /// <summary>替换单个 prefab 的图集 sprite。</summary>
        /// <param name="assetPath">prefab 资源路径。</param>
        /// <param name="spriteMap">图集 sprite 映射。</param>
        /// <returns>发生变更返回 true。</returns>
        static bool PreparePrefab(string assetPath, Dictionary<string, Sprite> spriteMap)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(assetPath);
            bool isRootNull = root == null;
            if (isRootNull)
            {
                return false;
            }

            bool isChanged = RebindSpriteReferences(root, spriteMap);

            if (isChanged)
            {
                PrefabUtility.SaveAsPrefabAsset(root, assetPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
            return isChanged;
        }

        /// <summary>把 prefab 组件中直接引用的散图 sprite 换成同名图集 sprite。</summary>
        /// <param name="root">待处理的 prefab 根节点。</param>
        /// <param name="spriteMap">图集 sprite 映射。</param>
        /// <returns>发生变更返回 true。</returns>
        static bool RebindSpriteReferences(GameObject root, Dictionary<string, Sprite> spriteMap)
        {
            Component[] components = root.GetComponentsInChildren<Component>(true);
            bool isChanged = false;
            for (int i = 0; i < components.Length; ++i)
            {
                Component component = components[i];
                bool isComponentNull = component == null;
                if (isComponentNull)
                {
                    continue;
                }

                SerializedObject serializedObject = new SerializedObject(component);
                SerializedProperty property = serializedObject.GetIterator();
                bool isComponentChanged = false;
                while (property.NextVisible(true))
                {
                    bool isObjectReference = property.propertyType == SerializedPropertyType.ObjectReference;
                    if (!isObjectReference)
                    {
                        continue;
                    }

                    Sprite currentSprite = property.objectReferenceValue as Sprite;
                    bool isSpriteNull = currentSprite == null;
                    if (isSpriteNull)
                    {
                        continue;
                    }

                    Sprite atlasSprite;
                    bool isMapped = spriteMap.TryGetValue(currentSprite.name, out atlasSprite);
                    if (!isMapped)
                    {
                        continue;
                    }

                    bool isSame = currentSprite == atlasSprite;
                    if (isSame)
                    {
                        continue;
                    }

                    property.objectReferenceValue = atlasSprite;
                    isComponentChanged = true;
                }

                if (isComponentChanged)
                {
                    serializedObject.ApplyModifiedPropertiesWithoutUndo();
                    isChanged = true;
                }
            }

            return isChanged;
        }

        /// <summary>给 Assets/UI/PanelUI 下的 prefab 设置 ui/prefab 前缀的 Bundle 名。</summary>
        /// <returns>实际发生变更的数量。</returns>
        static int AssignPrefabBundleNames()
        {
            bool isRootMissing = !AssetDatabase.IsValidFolder(PANEL_UI_ROOT);
            if (isRootMissing)
            {
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PANEL_UI_ROOT });
            int changedCount = 0;
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(assetPath))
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

        /// <summary>把 PanelUI 预制体路径换算成运行时兼容的 ui/prefab 小写 Bundle 名。</summary>
        /// <param name="assetPath">Assets/UI/PanelUI 下的 prefab 路径。</param>
        /// <returns>Bundle 名。</returns>
        static string BuildPrefabBundleName(string assetPath)
        {
            string fileName = Path.GetFileNameWithoutExtension(assetPath);
            string normalizedName = fileName.ToLowerInvariant();
            string bundleName = BuildDefine.PREFIX_UI + "prefab/" + normalizedName;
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
                AddAtlasSibling(assetPaths,
                    UI_ATLAS_RESOURCES_DIR + "/" + atlasBaseName + "/" + atlasBaseName + "SpritesData.asset");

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

        /// <summary>
        /// 给 Assets/UI/Texture 下的纹理按所在目录设置组 Bundle 名。
        /// 例如 Assets/UI/Texture/icon/item 下的纹理统一命名为 ui/texture/icon/item。
        /// </summary>
        /// <returns>实际发生变更的纹理数量。</returns>
        static int AssignTextureBundleNames()
        {
            bool isRootMissing = !AssetDatabase.IsValidFolder(UI_TEXTURE_DIR);
            if (isRootMissing)
            {
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { UI_TEXTURE_DIR });
            int changedCount = 0;
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(assetPath))
                {
                    continue;
                }

                string directory = Path.GetDirectoryName(assetPath);
                if (string.IsNullOrEmpty(directory))
                {
                    continue;
                }

                string normalizedDirectory = directory.Replace('\\', '/');
                string relativeDirectory = normalizedDirectory.Substring(UI_ROOT.Length + 1);
                string bundleName = BuildDefine.PREFIX_UI + relativeDirectory.ToLowerInvariant();
                bool isChanged = SetAssetBundleName(assetPath, bundleName);
                if (isChanged)
                {
                    ++changedCount;
                }
            }

            return changedCount;
        }

        /// <summary>给 Assets/UI/Extend 下的共享扩展资源统一设置 ui/extend Bundle 名。</summary>
        /// <returns>实际发生变更的资源数量。</returns>
        static int AssignExtendBundleNames()
        {
            bool isRootMissing = !AssetDatabase.IsValidFolder(UI_EXTEND_DIR);
            if (isRootMissing)
            {
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { UI_EXTEND_DIR });
            int changedCount = 0;
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                bool isPathMissing = string.IsNullOrEmpty(assetPath);
                if (isPathMissing)
                {
                    continue;
                }

                // Extend 只收集资源文件，目录本身没有可设置的 Importer。
                bool isFolder = AssetDatabase.IsValidFolder(assetPath);
                if (isFolder)
                {
                    continue;
                }

                bool isChanged = SetAssetBundleName(assetPath, EXTEND_BUNDLE_NAME);
                if (isChanged)
                {
                    ++changedCount;
                }
            }

            return changedCount;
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
