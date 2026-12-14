using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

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

        /// <summary>不参与 UI 打包的构建资源目录，存放应用图标与闪屏源图。</summary>
        const string UI_BUILD_ASSET_DIR = "Assets/UI/BuildAsset";

        /// <summary>图集产物目录。</summary>
        const string UI_ATLAS_DIR = "Assets/UI/Atlas";

        /// <summary>UI 普通纹理目录。</summary>
        const string UI_TEXTURE_DIR = "Assets/UI/Texture";

        /// <summary>工程侧默认 UI 材质路径。</summary>
        const string UI_DEFAULT_MATERIAL_PATH = "Assets/UI/UIDefault.mat";

        /// <summary>默认 UI 材质所在的共享 Bundle。</summary>
        const string UI_DEFAULT_MATERIAL_BUNDLE = "ui/material/default";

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
            int slicedSpriteCount;
            int atlasSpriteCount = CountAtlasSprites(out slicedSpriteCount);
            Material defaultUIMaterial = LoadDefaultUIMaterial(context);
            int reboundCount = RebindPrefabGraphics(defaultUIMaterial);
            int prefabCount = AssignPrefabBundleNames();
            int atlasCount = AssignAtlasBundleNames();
            int textureCount = AssignTextureBundleNames();
            string message = string.Format(
                "UI 准备：图集 sprite {0} 个（九宫格 {1} 个），重绑 prefab {2} 个，命名 prefab {3} 个，命名图集 {4} 个，命名纹理 {5} 个。",
                atlasSpriteCount, slicedSpriteCount, reboundCount, prefabCount, atlasCount, textureCount);
            context.LogInfo(message);
        }

        /// <summary>加载工程侧默认 UI 材质，并确保它进入共享 Bundle。</summary>
        /// <param name="context">本次打包上下文。</param>
        /// <returns>默认 UI 材质；缺失时为 null。</returns>
        static Material LoadDefaultUIMaterial(ResourceBuildContext context)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(UI_DEFAULT_MATERIAL_PATH);
            bool isMaterialNull = material == null;
            if (isMaterialNull)
            {
                string missingMessage = string.Format("UI 默认材质缺失：{0}", UI_DEFAULT_MATERIAL_PATH);
                context.AddError(missingMessage);
                return null;
            }

            Shader shader = material.shader;
            bool isShaderNull = shader == null;
            if (isShaderNull)
            {
                string shaderMissingMessage = string.Format("UI 默认材质未绑定 Shader：{0}",
                    UI_DEFAULT_MATERIAL_PATH);
                context.AddError(shaderMissingMessage);
                return null;
            }

            SetAssetBundleName(UI_DEFAULT_MATERIAL_PATH, UI_DEFAULT_MATERIAL_BUNDLE);
            Material bundleMaterial = AssetDatabase.LoadAssetAtPath<Material>(UI_DEFAULT_MATERIAL_PATH);
            return bundleMaterial;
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

        /// <summary>把 prefab 里的散图 sprite 换成同名图集 sprite，并补齐默认 UI 材质。</summary>
        /// <param name="defaultUIMaterial">工程侧默认 UI 材质。</param>
        /// <returns>发生变更的 prefab 数量。</returns>
        static int RebindPrefabGraphics(Material defaultUIMaterial)
        {
            Dictionary<string, Sprite> spriteMap = BuildAtlasSpriteMap();
            bool isMapEmpty = spriteMap.Count == 0;
            if (isMapEmpty)
            {
                return 0;
            }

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

                bool isBuildAsset = assetPath.StartsWith(UI_BUILD_ASSET_DIR + "/", StringComparison.Ordinal);
                if (isBuildAsset)
                {
                    continue;
                }

                bool isChanged = PreparePrefab(assetPath, spriteMap, defaultUIMaterial);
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

        /// <summary>替换单个 prefab 的图集 sprite，并补齐未指定材质的 Graphic。</summary>
        /// <param name="assetPath">prefab 资源路径。</param>
        /// <param name="spriteMap">图集 sprite 映射。</param>
        /// <param name="defaultUIMaterial">工程侧默认 UI 材质。</param>
        /// <returns>发生变更返回 true。</returns>
        static bool PreparePrefab(string assetPath, Dictionary<string, Sprite> spriteMap,
            Material defaultUIMaterial)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(assetPath);
            bool isRootNull = root == null;
            if (isRootNull)
            {
                return false;
            }

            bool isChanged = false;
            Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; ++i)
            {
                Graphic graphic = graphics[i];
                bool isTextMeshProGraphic = IsTextMeshProGraphic(graphic);
                if (isTextMeshProGraphic)
                {
                    continue;
                }

                Image image = graphic as Image;
                bool hasImage = image != null;
                bool isSpriteChanged = false;
                if (hasImage)
                {
                    isSpriteChanged = RebindImageSprite(image, spriteMap);
                }

                bool isMaterialChanged = AssignGraphicMaterial(graphic, defaultUIMaterial);
                bool isGraphicChanged = isSpriteChanged || isMaterialChanged;
                if (isGraphicChanged)
                {
                    isChanged = true;
                }
            }

            if (isChanged)
            {
                PrefabUtility.SaveAsPrefabAsset(root, assetPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
            return isChanged;
        }

        /// <summary>判断 Graphic 是否由 TextMeshPro 提供。</summary>
        /// <param name="graphic">待判断的 Graphic。</param>
        /// <returns>属于 TMPro 命名空间时返回 true。</returns>
        static bool IsTextMeshProGraphic(Graphic graphic)
        {
            Type graphicType = graphic.GetType();
            while (graphicType != null)
            {
                string typeNamespace = graphicType.Namespace;
                bool isTextMeshProType = typeNamespace == "TMPro";
                if (isTextMeshProType)
                {
                    return true;
                }

                graphicType = graphicType.BaseType;
            }

            return false;
        }

        /// <summary>把 Image 的散图 sprite 换成同名图集 sprite。</summary>
        /// <param name="image">待处理的 Image。</param>
        /// <param name="spriteMap">图集 sprite 映射。</param>
        /// <returns>发生变更返回 true。</returns>
        static bool RebindImageSprite(Image image, Dictionary<string, Sprite> spriteMap)
        {
            Sprite currentSprite = image.sprite;
            bool isSpriteNull = currentSprite == null;
            if (isSpriteNull)
            {
                return false;
            }

            Sprite atlasSprite;
            bool isMapped = spriteMap.TryGetValue(currentSprite.name, out atlasSprite);
            if (!isMapped)
            {
                return false;
            }

            bool isSame = currentSprite == atlasSprite;
            if (isSame)
            {
                return false;
            }

            image.sprite = atlasSprite;
            return true;
        }

        /// <summary>给使用 UGUI 默认材质的 Graphic 写入工程侧共享材质。</summary>
        /// <param name="graphic">待处理的 Graphic。</param>
        /// <param name="defaultUIMaterial">工程侧默认 UI 材质。</param>
        /// <returns>发生变更返回 true。</returns>
        static bool AssignGraphicMaterial(Graphic graphic, Material defaultUIMaterial)
        {
            bool isMaterialNull = defaultUIMaterial == null;
            if (isMaterialNull)
            {
                return false;
            }

            Material currentMaterial = graphic.material;
            Material graphicDefaultMaterial = graphic.defaultMaterial;
            bool isDefaultMaterial = currentMaterial == graphicDefaultMaterial;
            if (!isDefaultMaterial)
            {
                return false;
            }

            graphic.material = defaultUIMaterial;
            return true;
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

                bool isBuildAsset = assetPath.StartsWith(UI_BUILD_ASSET_DIR + "/", StringComparison.Ordinal);
                if (isBuildAsset)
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
