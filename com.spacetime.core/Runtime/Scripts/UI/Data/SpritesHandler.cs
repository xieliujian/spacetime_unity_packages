using ST.Core.Logging;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.UI
{
    /// <summary>按名称从图集清单查找 Sprite 并应用到 UI Image 的运行时辅助。</summary>
    public static class SpritesHandler
    {
        /// <summary>按图集数组逆序查找 Sprite，并应用到目标 Image。</summary>
        /// <param name="spritesData">候选图集清单数组。</param>
        /// <param name="image">目标图片组件。</param>
        /// <param name="spriteName">待查找的 Sprite 名称。</param>
        /// <returns>成功找到并应用 Sprite 时返回 true。</returns>
        public static bool SetSprite(SpritesData[] spritesData, Image image, string spriteName)
        {
            Sprite sprite;
            Material material;
            bool isFound = TryFindSprite(spritesData, spriteName, out sprite, out material);
            ApplySprite(image, sprite, material);
            return isFound;
        }

        /// <summary>从单个图集清单查找 Sprite，并应用到目标 Image。</summary>
        /// <param name="spritesData">图集清单。</param>
        /// <param name="image">目标图片组件。</param>
        /// <param name="spriteName">待查找的 Sprite 名称。</param>
        /// <returns>成功找到并应用 Sprite 时返回 true。</returns>
        public static bool SetSprite(SpritesData spritesData, Image image, string spriteName)
        {
            Sprite sprite = null;
            Material material = null;
            bool isFound = false;
            bool hasData = spritesData != null;
            bool hasName = !string.IsNullOrEmpty(spriteName);
            bool canFind = hasData && hasName;
            if (canFind)
            {
                Sprite foundSprite;
                Material foundMaterial;
                isFound = spritesData.Find(spriteName, out foundSprite, out foundMaterial);
                if (isFound)
                {
                    sprite = foundSprite;
                    material = foundMaterial;
                }
            }

            ApplySprite(image, sprite, material);
            return isFound;
        }

        /// <summary>在多个图集清单中按逆序查找 Sprite 与材质。</summary>
        /// <param name="spritesData">候选图集清单数组。</param>
        /// <param name="spriteName">待查找的 Sprite 名称。</param>
        /// <param name="sprite">找到时返回 Sprite，否则返回 null。</param>
        /// <param name="material">找到时返回材质，否则返回 null。</param>
        /// <returns>找到对应 Sprite 时返回 true。</returns>
        static bool TryFindSprite(SpritesData[] spritesData, string spriteName,
            out Sprite sprite, out Material material)
        {
            sprite = null;
            material = null;
            bool isFound = false;
            bool hasName = !string.IsNullOrEmpty(spriteName);
            bool hasData = spritesData != null && spritesData.Length > 0;
            bool canSearch = hasName && hasData;
            if (canSearch)
            {
                for (int i = spritesData.Length - 1; i >= 0; --i)
                {
                    SpritesData data = spritesData[i];
                    bool isDataNull = data == null;
                    if (isDataNull)
                    {
                        continue;
                    }

                    Sprite foundSprite;
                    Material foundMaterial;
                    bool isItemFound = data.Find(spriteName, out foundSprite, out foundMaterial);
                    if (isItemFound)
                    {
                        sprite = foundSprite;
                        material = foundMaterial;
                        isFound = true;
                        break;
                    }
                }
            }

            return isFound;
        }

        /// <summary>把查找结果写入 UI Image，并在资源包模式下同步图集材质。</summary>
        /// <param name="image">目标图片组件。</param>
        /// <param name="sprite">待应用的 Sprite。</param>
        /// <param name="material">待应用的图集材质。</param>
        static void ApplySprite(Image image, Sprite sprite, Material material)
        {
            bool isImageNull = image == null;
            if (isImageNull)
            {
                STLogger.LogWarning("SpritesHandler: 目标 Image 为空。");
                return;
            }

            image.sprite = sprite;
#if UI_ASSETBUNDLE
            image.material = material;
#endif
        }
    }
}
