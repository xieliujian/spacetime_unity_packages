using System;
using System.Collections.Generic;
using System.IO;
using ST.Core.Logging;
using ST.Core.UI;
using UnityEditor;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// UI 图集精灵清单生成工具，维护 AtlasResources 源清单与打包阶段使用的图集清单。
    /// </summary>
    public static class SpritesDataBuilder
    {
        /// <summary>生成图集根目录。</summary>
        const string UI_ATLAS_ROOT = "Assets/UI/Atlas";

        /// <summary>图集源资源根目录。</summary>
        const string UI_ATLAS_RESOURCES_ROOT = "Assets/UI/AtlasResources";

        /// <summary>精灵清单文件名后缀。</summary>
        const string SPRITES_DATA_SUFFIX = "SpritesData.asset";

        /// <summary>图集网格材质文件名后缀。</summary>
        const string IMAGE_SPRITE_MAT_SUFFIX = "ImageSprite.mat";

        /// <summary>图集地面网格材质文件名后缀。</summary>
        const string IMAGE_GROUND_SPRITE_MAT_SUFFIX = "ImageGroundSprite.mat";

        /// <summary>命令行指定单个图集名称的参数。</summary>
        const string COMMAND_LINE_ATLAS_ARGUMENT = "-SPRITES_DATA_ATLAS";

        /// <summary>编辑器菜单入口，手工重建所有 AtlasResources 源清单。</summary>
        //[MenuItem("Tools/UI/重建 AtlasResources 的 SpritesData")]
        public static void BuildSourceDataFromMenu()
        {
            int builtCount = BuildAllSourceData();
            STLogger.LogInfoF("SpritesDataBuilder: 菜单已重建源图集数据 {0} 个。", builtCount);
        }

        /// <summary>命令行入口，可按参数指定单个图集，未指定时重建全部源目录清单。</summary>
        public static void BuildSourceDataFromCommandLine()
        {
            string targetAtlasName = GetCommandLineArgument(COMMAND_LINE_ATLAS_ARGUMENT);
            bool hasTarget = !string.IsNullOrEmpty(targetAtlasName);
            if (hasTarget)
            {
                bool isBuilt = BuildSourceAtlasData(targetAtlasName);
                if (!isBuilt)
                {
                    string message = "SpritesDataBuilder: 指定图集生成失败 " + targetAtlasName;
                    throw new InvalidOperationException(message);
                }

                return;
            }

            int builtCount = BuildAllSourceData();
            STLogger.LogInfoF("SpritesDataBuilder: 命令行已重建源图集数据 {0} 个。", builtCount);
        }

        /// <summary>UI 构建准备入口，自动刷新源清单并生成运行时图集清单与 Atlas Prefab。</summary>
        /// <param name="sourceCount">已刷新的源清单数量。</param>
        /// <param name="atlasCount">已生成的图集版清单数量。</param>
        /// <param name="prefabCount">已生成的 Atlas Prefab 数量。</param>
        public static void RefreshAllForBuild(out int sourceCount, out int atlasCount, out int prefabCount)
        {
            sourceCount = BuildAllSourceData();
            atlasCount = BuildAllAtlasData();
            prefabCount = SyncAtlasDataToSourceAndBuildPrefabs();
        }

        /// <summary>为 Assets/UI/Atlas 下已生成的图集创建或刷新 SpritesData。</summary>
        /// <returns>成功生成清单的图集数量。</returns>
        static int BuildAllAtlasData()
        {
            int builtCount = 0;
            bool isRootMissing = !AssetDatabase.IsValidFolder(UI_ATLAS_ROOT);
            if (isRootMissing)
            {
                return builtCount;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { UI_ATLAS_ROOT });
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                bool isPathMissing = string.IsNullOrEmpty(assetPath);
                if (isPathMissing)
                {
                    continue;
                }

                string directory = Path.GetDirectoryName(assetPath);
                bool isDirectoryNull = directory == null;
                if (isDirectoryNull)
                {
                    continue;
                }

                string normalizedDirectory = directory.Replace('\\', '/');
                bool isRootAtlas = string.Equals(normalizedDirectory, UI_ATLAS_ROOT, StringComparison.Ordinal);
                if (!isRootAtlas)
                {
                    continue;
                }

                bool isBuilt = BuildAtlasData(assetPath);
                if (isBuilt)
                {
                    ++builtCount;
                }
            }

            return builtCount;
        }

        /// <summary>把图集版 SpritesData 写回源路径，并生成引用源清单的 Atlas Prefab。</summary>
        /// <returns>成功生成的 Atlas Prefab 数量。</returns>
        static int SyncAtlasDataToSourceAndBuildPrefabs()
        {
            int builtCount = 0;
            string fullAtlasRoot = ToAbsoluteAssetPath(UI_ATLAS_ROOT);
            bool isRootMissing = !Directory.Exists(fullAtlasRoot);
            if (isRootMissing)
            {
                return builtCount;
            }

            string[] generatedFiles = Directory.GetFiles(fullAtlasRoot, "*" + SPRITES_DATA_SUFFIX,
                SearchOption.TopDirectoryOnly);
            Array.Sort(generatedFiles, StringComparer.Ordinal);
            for (int i = 0; i < generatedFiles.Length; ++i)
            {
                string generatedFile = generatedFiles[i];
                string fileName = Path.GetFileName(generatedFile);
                string atlasName = fileName.Substring(0, fileName.Length - SPRITES_DATA_SUFFIX.Length);
                string generatedAssetPath = UI_ATLAS_ROOT + "/" + fileName;
                string sourceAssetPath = UI_ATLAS_RESOURCES_ROOT + "/" + atlasName + "/" +
                    atlasName + SPRITES_DATA_SUFFIX;
                SpritesData sourceData = AssetDatabase.LoadAssetAtPath<SpritesData>(sourceAssetPath);
                bool isSourceMissing = sourceData == null;
                if (isSourceMissing)
                {
                    STLogger.LogErrorF("SpritesDataBuilder: 源 SpritesData 不存在 {0}", sourceAssetPath);
                    continue;
                }

                // 保留源资产 GUID 与 meta，仅替换序列化内容为打包图集引用。
                string fullSourcePath = ToAbsoluteAssetPath(sourceAssetPath);
                File.Copy(generatedFile, fullSourcePath, true);
                AssetDatabase.ImportAsset(sourceAssetPath, ImportAssetOptions.ForceUpdate);
                sourceData = AssetDatabase.LoadAssetAtPath<SpritesData>(sourceAssetPath);
                bool isSynced = sourceData != null;
                if (!isSynced)
                {
                    STLogger.LogErrorF("SpritesDataBuilder: 图集数据写回失败 {0}", sourceAssetPath);
                    continue;
                }

                string prefabPath = UI_ATLAS_ROOT + "/" + atlasName + "Atlas.prefab";
                bool isPrefabBuilt = BuildAtlasPrefab(prefabPath, sourceData);
                if (isPrefabBuilt)
                {
                    ++builtCount;
                }

                STLogger.LogInfoF("SpritesDataBuilder: 已生成 {0} 与 Atlas Prefab。", generatedAssetPath);
            }

            return builtCount;
        }

        /// <summary>重建所有 AtlasResources 子目录下的源 SpritesData。</summary>
        /// <returns>成功生成的源清单数量。</returns>
        static int BuildAllSourceData()
        {
            int builtCount = 0;
            bool isRootMissing = !AssetDatabase.IsValidFolder(UI_ATLAS_RESOURCES_ROOT);
            if (isRootMissing)
            {
                STLogger.LogErrorF("SpritesDataBuilder: 图集源目录不存在 {0}", UI_ATLAS_RESOURCES_ROOT);
                return builtCount;
            }

            string[] folders = AssetDatabase.GetSubFolders(UI_ATLAS_RESOURCES_ROOT);
            Array.Sort(folders, StringComparer.Ordinal);
            for (int i = 0; i < folders.Length; ++i)
            {
                string atlasName = Path.GetFileName(folders[i]);
                bool isBuilt = BuildSourceAtlasData(atlasName);
                if (isBuilt)
                {
                    ++builtCount;
                }
            }

            return builtCount;
        }

        /// <summary>为指定 AtlasResources 图集目录生成源 SpritesData。</summary>
        /// <param name="atlasName">图集目录名。</param>
        /// <returns>生成成功返回 true。</returns>
        static bool BuildSourceAtlasData(string atlasName)
        {
            bool isNameMissing = string.IsNullOrEmpty(atlasName);
            if (isNameMissing)
            {
                STLogger.LogError("SpritesDataBuilder: 图集名称不能为空。");
                return false;
            }

            string folderPath = UI_ATLAS_RESOURCES_ROOT + "/" + atlasName;
            bool isFolderMissing = !AssetDatabase.IsValidFolder(folderPath);
            if (isFolderMissing)
            {
                STLogger.LogErrorF("SpritesDataBuilder: 图集目录不存在 {0}", folderPath);
                return false;
            }

            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });
            List<string> spriteAssetPaths = new List<string>(guids.Length);
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                bool isPathMissing = string.IsNullOrEmpty(assetPath);
                if (!isPathMissing)
                {
                    spriteAssetPaths.Add(assetPath);
                }
            }

            spriteAssetPaths.Sort(StringComparer.Ordinal);
            List<Sprite> sprites = new List<Sprite>();
            HashSet<string> spriteNames = new HashSet<string>(StringComparer.Ordinal);
            bool isSpriteValid = true;
            for (int i = 0; i < spriteAssetPaths.Count; ++i)
            {
                string assetPath = spriteAssetPaths[i];
                bool isLoaded = LoadSpritesFromAsset(assetPath, sprites, spriteNames);
                if (!isLoaded)
                {
                    isSpriteValid = false;
                }
            }

            bool isBuilt = isSpriteValid;
            if (isBuilt)
            {
                Material atlasMaterial = LoadOptionalMaterial(folderPath + "/" + atlasName + ".mat");
                Material meshMaterial = LoadOptionalMaterial(
                    folderPath + "/" + atlasName + IMAGE_SPRITE_MAT_SUFFIX);
                Material groundMaterial = LoadOptionalMaterial(
                    folderPath + "/" + atlasName + IMAGE_GROUND_SPRITE_MAT_SUFFIX);
                string outputPath = folderPath + "/" + atlasName + SPRITES_DATA_SUFFIX;
                WriteSpritesData(outputPath, atlasName, atlasMaterial, meshMaterial, groundMaterial, sprites);
                STLogger.LogInfoF("SpritesDataBuilder: 已更新源图集数据 {0}（{1} 个 Sprite）。",
                    outputPath, sprites.Count);
            }

            return isBuilt;
        }

        /// <summary>从已生成图集 PNG 创建或刷新对应 SpritesData。</summary>
        /// <param name="atlasPngPath">生成图集 PNG 的 Assets 路径。</param>
        /// <returns>生成成功返回 true。</returns>
        static bool BuildAtlasData(string atlasPngPath)
        {
            string directory = Path.GetDirectoryName(atlasPngPath);
            bool isDirectoryNull = directory == null;
            if (isDirectoryNull)
            {
                STLogger.LogErrorF("SpritesDataBuilder: 图集路径无效 {0}", atlasPngPath);
                return false;
            }

            string atlasName = Path.GetFileNameWithoutExtension(atlasPngPath);
            List<Sprite> sprites = new List<Sprite>();
            HashSet<string> spriteNames = new HashSet<string>(StringComparer.Ordinal);
            bool isSpriteValid = LoadSpritesFromAsset(atlasPngPath, sprites, spriteNames);
            bool isBuilt = isSpriteValid;
            if (isBuilt)
            {
                string normalizedDirectory = directory.Replace('\\', '/');
                string sourceFolder = UI_ATLAS_RESOURCES_ROOT + "/" + atlasName;
                Material atlasMaterial = LoadOptionalMaterial(normalizedDirectory + "/" + atlasName + ".mat");
                Material meshMaterial = LoadOptionalMaterial(
                    sourceFolder + "/" + atlasName + IMAGE_SPRITE_MAT_SUFFIX);
                Material groundMaterial = LoadOptionalMaterial(
                    sourceFolder + "/" + atlasName + IMAGE_GROUND_SPRITE_MAT_SUFFIX);
                string outputPath = normalizedDirectory + "/" + atlasName + SPRITES_DATA_SUFFIX;
                WriteSpritesData(outputPath, atlasName, atlasMaterial, meshMaterial, groundMaterial, sprites);
                STLogger.LogInfoF("SpritesDataBuilder: 已生成图集数据 {0}（{1} 个 Sprite）。",
                    outputPath, sprites.Count);
            }

            return isBuilt;
        }

        /// <summary>创建或更新引用指定清单的 Atlas Prefab。</summary>
        /// <param name="prefabPath">目标 Atlas Prefab 路径。</param>
        /// <param name="sourceData">写入 SpritesDataHolder 的图集清单。</param>
        /// <returns>Prefab 保存成功时返回 true。</returns>
        static bool BuildAtlasPrefab(string prefabPath, SpritesData sourceData)
        {
            GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            bool isNewPrefab = existingPrefab == null;
            GameObject root = null;
            if (isNewPrefab)
            {
                root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            }
            else
            {
                root = PrefabUtility.LoadPrefabContents(prefabPath);
            }

            bool isRootMissing = root == null;
            if (isRootMissing)
            {
                STLogger.LogErrorF("SpritesDataBuilder: 无法创建 Atlas Prefab {0}", prefabPath);
                return false;
            }

            SpritesDataHolder holder = root.GetComponent<SpritesDataHolder>();
            bool isHolderMissing = holder == null;
            if (isHolderMissing)
            {
                holder = root.AddComponent<SpritesDataHolder>();
            }

            holder.spritesData = sourceData;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (isNewPrefab)
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
            else
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            GameObject savedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            bool isSaved = savedPrefab != null;
            return isSaved;
        }

        /// <summary>读取资源文件中的全部 Sprite，并检查同一图集内名称是否重复。</summary>
        /// <param name="assetPath">待读取的资源路径。</param>
        /// <param name="sprites">接收 Sprite 的容器。</param>
        /// <param name="spriteNames">用于查重的 Sprite 名称集合。</param>
        /// <returns>全部 Sprite 均成功加入时返回 true。</returns>
        static bool LoadSpritesFromAsset(string assetPath, List<Sprite> sprites, HashSet<string> spriteNames)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            bool areAssetsMissing = assets == null || assets.Length == 0;
            if (areAssetsMissing)
            {
                STLogger.LogErrorF("SpritesDataBuilder: 资源缺少可读取对象 {0}", assetPath);
                return false;
            }

            bool isValid = true;
            for (int i = 0; i < assets.Length; ++i)
            {
                Sprite sprite = assets[i] as Sprite;
                bool isSpriteNull = sprite == null;
                if (isSpriteNull)
                {
                    continue;
                }

                string spriteName = sprite.name;
                bool isNameAdded = spriteNames.Add(spriteName);
                if (!isNameAdded)
                {
                    STLogger.LogErrorF("SpritesDataBuilder: Sprite 名称重复 {0} / {1}", assetPath, spriteName);
                    isValid = false;
                    continue;
                }

                sprites.Add(sprite);
            }

            return isValid;
        }

        /// <summary>读取可选材质资源，资源不存在时返回空引用。</summary>
        /// <param name="assetPath">材质资源路径。</param>
        /// <returns>材质引用；不存在时为 null。</returns>
        static Material LoadOptionalMaterial(string assetPath)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            return material;
        }

        /// <summary>把图集元数据与 Sprite 集合写入目标 SpritesData 资产。</summary>
        /// <param name="outputPath">目标资产路径。</param>
        /// <param name="atlasName">图集名称。</param>
        /// <param name="atlasMaterial">图集材质。</param>
        /// <param name="meshMaterial">网格精灵材质。</param>
        /// <param name="groundMaterial">地面网格精灵材质。</param>
        /// <param name="sprites">图集包含的 Sprite。</param>
        static void WriteSpritesData(string outputPath, string atlasName, Material atlasMaterial,
            Material meshMaterial, Material groundMaterial, List<Sprite> sprites)
        {
            SpritesData data = AssetDatabase.LoadAssetAtPath<SpritesData>(outputPath);
            bool isNewAsset = data == null;
            if (isNewAsset)
            {
                data = ScriptableObject.CreateInstance<SpritesData>();
            }

            data.atlasName = atlasName;
            data.atlasMat = atlasMaterial;
            data.meshSpriteMat = meshMaterial;
            data.groundMeshSpriteMat = groundMaterial;
            data.ClearAllSprites();
            for (int i = 0; i < sprites.Count; ++i)
            {
                data.AddSprite(sprites[i]);
            }

            EditorUtility.SetDirty(data);
            if (isNewAsset)
            {
                AssetDatabase.CreateAsset(data, outputPath);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>把 Assets 相对路径转换为项目磁盘绝对路径。</summary>
        /// <param name="assetPath">以 Assets/ 开头的资源路径。</param>
        /// <returns>项目磁盘绝对路径。</returns>
        static string ToAbsoluteAssetPath(string assetPath)
        {
            string relativePath = assetPath.Substring("Assets/".Length);
            string result = Path.Combine(Application.dataPath, relativePath);
            return result;
        }

        /// <summary>读取命令行中指定参数后面的文本值。</summary>
        /// <param name="argumentName">待查找的命令行参数名。</param>
        /// <returns>参数后的文本值；未提供时返回空字符串。</returns>
        static string GetCommandLineArgument(string argumentName)
        {
            string result = string.Empty;
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; ++i)
            {
                bool isMatch = string.Equals(arguments[i], argumentName, StringComparison.Ordinal);
                if (isMatch)
                {
                    result = arguments[i + 1];
                    break;
                }
            }

            return result;
        }
    }
}
