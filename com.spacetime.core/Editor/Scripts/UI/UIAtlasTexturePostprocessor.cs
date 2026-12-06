using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// UI 图集贴图导入后处理，保证 TexturePacker 输出的 NPOT 图集按多 Sprite 模式导入。
    /// </summary>
    public class UIAtlasTexturePostprocessor : AssetPostprocessor
    {
        /// <summary>图集产物目录。</summary>
        const string UI_ATLAS_DIR = "Assets/UI/Atlas";

        /// <summary>图集贴图最大尺寸。</summary>
        const int MAX_TEXTURE_SIZE = 2048;

        /// <summary>图集贴图导入前只修正不一致的设置，保留导入器写入的 sprite 数据。</summary>
        void OnPreprocessTexture()
        {
            bool isAtlasTexture = IsAtlasTexture(assetPath);
            if (!isAtlasTexture)
            {
                return;
            }

            TextureImporter importer = assetImporter as TextureImporter;
            bool isImporterNull = importer == null;
            if (isImporterNull)
            {
                return;
            }

            ApplySpriteSettings(importer);
            ApplyTextureSettings(importer);
        }

        /// <summary>修正图集的 Sprite 导入模式。</summary>
        /// <param name="importer">图集贴图导入器。</param>
        static void ApplySpriteSettings(TextureImporter importer)
        {
            bool isSprite = importer.textureType == TextureImporterType.Sprite;
            if (!isSprite)
            {
                importer.textureType = TextureImporterType.Sprite;
            }

            bool isMultiple = importer.spriteImportMode == SpriteImportMode.Multiple;
            if (!isMultiple)
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
            }
        }

        /// <summary>修正图集的贴图采样参数。</summary>
        /// <param name="importer">图集贴图导入器。</param>
        static void ApplyTextureSettings(TextureImporter importer)
        {
            bool hasNpotScale = importer.npotScale != TextureImporterNPOTScale.None;
            if (hasNpotScale)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
            }

            bool hasMipmap = importer.mipmapEnabled;
            if (hasMipmap)
            {
                importer.mipmapEnabled = false;
            }

            bool hasAlphaTransparency = importer.alphaIsTransparency;
            if (!hasAlphaTransparency)
            {
                importer.alphaIsTransparency = true;
            }

            bool isSrgb = importer.sRGBTexture;
            if (!isSrgb)
            {
                importer.sRGBTexture = true;
            }

            bool isBilinear = importer.filterMode == FilterMode.Bilinear;
            if (!isBilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
            }

            bool isClamp = importer.wrapMode == TextureWrapMode.Clamp;
            if (!isClamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
            }

            bool isReadable = importer.isReadable;
            if (isReadable)
            {
                importer.isReadable = false;
            }

            int maxTextureSize = importer.maxTextureSize;
            bool isSizeLimited = maxTextureSize != MAX_TEXTURE_SIZE;
            if (isSizeLimited)
            {
                importer.maxTextureSize = MAX_TEXTURE_SIZE;
            }
        }

        /// <summary>判断资源路径是否为根目录下的图集贴图。</summary>
        /// <param name="assetPath">资源路径。</param>
        /// <returns>是图集贴图返回 true。</returns>
        static bool IsAtlasTexture(string assetPath)
        {
            string directory = Path.GetDirectoryName(assetPath);
            bool isDirectoryNull = directory == null;
            if (isDirectoryNull)
            {
                return false;
            }

            string normalizedDirectory = directory.Replace('\\', '/');
            bool isRootAtlas = string.Equals(normalizedDirectory, UI_ATLAS_DIR, StringComparison.Ordinal);
            if (!isRootAtlas)
            {
                return false;
            }

            string extension = Path.GetExtension(assetPath);
            bool isPng = string.Equals(extension, ".png", StringComparison.OrdinalIgnoreCase);
            return isPng;
        }
    }
}

