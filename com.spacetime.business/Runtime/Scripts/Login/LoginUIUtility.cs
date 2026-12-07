using System.Collections.Generic;
using ST.Core;
using ST.Core.Logging;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
using UnityEngine.TextCore.LowLevel;

namespace ST.Business.Login
{
    /// <summary>
    /// 登录界面代码构建工具，统一创建 Canvas、文本、按钮、圆角背景与缓存 Sprite。
    /// <para>登录面板在运行时创建，避免依赖旧工程的 LRUI 组件与预制体引用。</para>
    /// </summary>
    public static class LoginUIUtility
    {
        static Font s_Font; // 缓存登录界面字体
        static TMP_FontAsset s_TmpFont; // 缓存运行时生成的 TMP 字体
        static readonly List<OutlineMaterialEntry> s_OutlineMaterials = new List<OutlineMaterialEntry>(4); // 描边材质缓存
        static Sprite s_CircleSprite; // 缓存圆形 Sprite
        static Sprite s_WhiteSprite; // 缓存纯白 Sprite
        static Sprite s_VerticalFadeSprite; // 缓存纵向渐变 Sprite
        static readonly Dictionary<int, Sprite> s_RoundedSprites = new Dictionary<int, Sprite>(8); // 圆角 Sprite 缓存

        /// <summary>创建铺满父节点的面板根节点，并写入独立 Canvas 排序。</summary>
        /// <param name="name">根节点名称。</param>
        /// <param name="parent">父节点。</param>
        /// <param name="sortingOrder">Canvas 排序值。</param>
        /// <returns>创建出的根节点。</returns>
        public static GameObject CreateRoot(string name, Transform parent, int sortingOrder)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            int parentLayer = parent.gameObject.layer;
            root.layer = parentLayer;
            root.transform.SetParent(parent, false);

            RectTransform rect = root.GetComponent<RectTransform>();
            Stretch(rect);

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;

            CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            return root;
        }

        /// <summary>把 RectTransform 拉伸到父节点四边。</summary>
        /// <param name="rect">目标 RectTransform。</param>
        public static void Stretch(RectTransform rect)
        {
            bool isRectNull = rect == null;
            if (isRectNull)
            {
                return;
            }

            rect.localScale = Vector3.one;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
        }

        /// <summary>按锚点与尺寸摆放 RectTransform。</summary>
        /// <param name="rect">目标 RectTransform。</param>
        /// <param name="anchorMin">左下锚点。</param>
        /// <param name="anchorMax">右上锚点。</param>
        /// <param name="pivot">轴心。</param>
        /// <param name="anchoredPosition">锚点位置。</param>
        /// <param name="sizeDelta">尺寸。</param>
        public static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            bool isRectNull = rect == null;
            if (isRectNull)
            {
                return;
            }

            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            rect.localScale = Vector3.one;
        }

        /// <summary>创建一个空的 RectTransform 节点。</summary>
        /// <param name="name">节点名称。</param>
        /// <param name="parent">父节点。</param>
        /// <returns>节点 RectTransform。</returns>
        public static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            int parentLayer = parent.gameObject.layer;
            go.layer = parentLayer;
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.localScale = Vector3.one;
            return rect;
        }

        /// <summary>创建单色或九宫格图片。</summary>
        /// <param name="name">节点名称。</param>
        /// <param name="parent">父节点。</param>
        /// <param name="color">图片颜色。</param>
        /// <param name="sprite">Sprite，允许为空。</param>
        /// <param name="imageType">Image 类型。</param>
        /// <returns>创建出的 Image。</returns>
        public static Image CreateImage(string name, Transform parent, Color color, Sprite sprite, Image.Type imageType)
        {
            RectTransform rect = CreateRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.type = imageType;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>创建 TMP 文本控件。</summary>
        /// <param name="name">节点名称。</param>
        /// <param name="parent">父节点。</param>
        /// <param name="content">文本内容。</param>
        /// <param name="fontSize">字号。</param>
        /// <param name="color">文本颜色。</param>
        /// <param name="anchor">对齐方式。</param>
        /// <returns>创建出的 TMP 文本。</returns>
        public static TextMeshProUGUI CreateText(string name, Transform parent, string content, int fontSize,
            Color color, TextAnchor anchor)
        {
            RectTransform rect = CreateRect(name, parent);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = GetTmpFont();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = ConvertAlignment(anchor);
            text.text = content;
            text.richText = false;
            text.raycastTarget = false;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Truncate;
            text.enableAutoSizing = false;
            return text;
        }

        /// <summary>给 TMP 文本设置描边，按颜色与宽度复用材质，避免共享材质被全局覆盖。</summary>
        /// <param name="text">目标文本。</param>
        /// <param name="color">描边颜色。</param>
        /// <param name="distance">描边距离，按像素换算成 SDF 描边宽度。</param>
        public static void AddOutline(TextMeshProUGUI text, Color color, float distance)
        {
            bool isTextNull = text == null;
            if (isTextNull)
            {
                return;
            }

            float width = Mathf.Clamp(distance * 0.035f, 0.05f, 0.4f);
            Material outlineMaterial = GetOutlineMaterial(color, width);
            bool hasMaterial = outlineMaterial != null;
            if (!hasMaterial)
            {
                return;
            }

            text.extraPadding = true;
            text.fontSharedMaterial = outlineMaterial;
        }

        /// <summary>创建带背景的文本按钮。</summary>
        /// <param name="name">节点名称。</param>
        /// <param name="parent">父节点。</param>
        /// <param name="label">按钮文本。</param>
        /// <param name="fontSize">文本字号。</param>
        /// <param name="backgroundColor">背景颜色。</param>
        /// <param name="textColor">文本颜色。</param>
        /// <param name="onClick">点击回调。</param>
        /// <returns>创建出的 Button。</returns>
        public static Button CreateButton(string name, Transform parent, string label, int fontSize,
            Color backgroundColor, Color textColor, Run onClick)
        {
            Sprite roundedSprite = GetRoundedSprite(16);
            Image background = CreateImage(name, parent, backgroundColor, roundedSprite, Image.Type.Sliced);
            background.raycastTarget = true;

            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            TextMeshProUGUI text = CreateText("Label", background.transform, label, fontSize, textColor,
                TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);

            bool hasClick = onClick != null;
            if (hasClick)
            {
                button.onClick.AddListener(() => onClick());
            }

            LoginButtonFeedback feedback = background.gameObject.AddComponent<LoginButtonFeedback>();
            feedback.Initialize(background.rectTransform);
            return button;
        }

        /// <summary>创建无底色的文本链接按钮。</summary>
        /// <param name="name">节点名称。</param>
        /// <param name="parent">父节点。</param>
        /// <param name="label">链接文本。</param>
        /// <param name="onClick">点击回调。</param>
        /// <returns>创建出的 Button。</returns>
        public static Button CreateLinkButton(string name, Transform parent, string label, Run onClick)
        {
            Image hitArea = CreateImage(name, parent, new Color(1f, 1f, 1f, 0.01f),
                GetWhiteSprite(), Image.Type.Simple);
            hitArea.raycastTarget = true;

            Button button = hitArea.gameObject.AddComponent<Button>();
            button.targetGraphic = hitArea;
            button.transition = Selectable.Transition.None;

            TextMeshProUGUI text = CreateText("Label", hitArea.transform, label, LoginUITheme.SMALL_FONT_SIZE,
                LoginUITheme.LINK_COLOR, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);

            bool hasClick = onClick != null;
            if (hasClick)
            {
                button.onClick.AddListener(() => onClick());
            }

            return button;
        }
        /// <summary>创建纵向排布容器。</summary>
        /// <param name="name">节点名称。</param>
        /// <param name="parent">父节点。</param>
        /// <param name="spacing">子节点间距。</param>
        /// <param name="alignment">整体对齐方式。</param>
        /// <returns>容器 RectTransform。</returns>
        public static RectTransform CreateVerticalLayout(string name, Transform parent, float spacing,
            TextAnchor alignment)
        {
            RectTransform rect = CreateRect(name, parent);
            VerticalLayoutGroup layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return rect;
        }

        /// <summary>创建横向排布容器。</summary>
        /// <param name="name">节点名称。</param>
        /// <param name="parent">父节点。</param>
        /// <param name="spacing">子节点间距。</param>
        /// <param name="alignment">整体对齐方式。</param>
        /// <returns>容器 RectTransform。</returns>
        public static RectTransform CreateHorizontalLayout(string name, Transform parent, float spacing,
            TextAnchor alignment)
        {
            RectTransform rect = CreateRect(name, parent);
            HorizontalLayoutGroup layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return rect;
        }

        /// <summary>给布局子节点设置固定尺寸。</summary>
        /// <param name="rect">目标节点。</param>
        /// <param name="width">布局首选宽度。</param>
        /// <param name="height">布局首选高度。</param>
        public static void SetLayoutSize(RectTransform rect, float width, float height)
        {
            bool isRectNull = rect == null;
            if (isRectNull)
            {
                return;
            }

            LayoutElement layoutElement = rect.gameObject.GetComponent<LayoutElement>();
            bool isElementNull = layoutElement == null;
            if (isElementNull)
            {
                layoutElement = rect.gameObject.AddComponent<LayoutElement>();
            }

            layoutElement.preferredWidth = width;
            layoutElement.preferredHeight = height;
        }

        /// <summary>设置登录界面字体，由面板预制体序列化引用传入。</summary>
        /// <param name="font">预制体上配置的字体。</param>
        public static void SetFont(Font font)
        {
            bool hasFont = font != null;
            if (!hasFont)
            {
                return;
            }

            bool isChanged = !ReferenceEquals(s_Font, font);
            s_Font = font;
            if (isChanged)
            {
                s_TmpFont = null;
                s_OutlineMaterials.Clear();
            }
        }

        /// <summary>获取运行时生成的 TMP 字体，首次使用时创建动态 SDF 图集。</summary>
        /// <returns>可用于 TMP 文本的字体资产。</returns>
        public static TMP_FontAsset GetTmpFont()
        {
            bool hasFont = s_TmpFont != null;
            if (hasFont)
            {
                return s_TmpFont;
            }

            Font font = GetFont();
            bool isFontNull = font == null;
            if (isFontNull)
            {
                TMP_FontAsset missingFontAsset = GetDefaultTmpFont("登录界面源字体为空");
                return missingFontAsset;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA,
                2048, 2048, AtlasPopulationMode.Dynamic, true);
            bool isAssetNull = fontAsset == null;
            if (isAssetNull)
            {
                TMP_FontAsset fallbackAsset = GetDefaultTmpFont("TMP_FontAsset.CreateFontAsset 返回空");
                return fallbackAsset;
            }

            fontAsset.name = "fzhjtTmpRuntime";
            s_TmpFont = fontAsset;
            return s_TmpFont;
        }

        /// <summary>动态字体创建失败时回退到 TMP 默认字体，保证文字仍然可见。</summary>
        /// <param name="reason">失败原因，写入日志便于排查。</param>
        /// <returns>TMP 默认字体，未导入 TMP 资源时可能为空。</returns>
        static TMP_FontAsset GetDefaultTmpFont(string reason)
        {
            TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
            bool isDefaultNull = defaultFont == null;
            if (isDefaultNull)
            {
                STLogger.LogErrorF("登录界面 TMP 字体不可用：{0}，且未找到 TMP 默认字体。", reason);
                return null;
            }

            STLogger.LogWarningF("登录界面 TMP 字体不可用：{0}，改用 TMP 默认字体。", reason);
            s_TmpFont = defaultFont;
            return s_TmpFont;
        }

        /// <summary>按颜色与宽度获取描边材质，相同组合只创建一次，保持 TMP 批处理。</summary>
        /// <param name="color">描边颜色。</param>
        /// <param name="width">SDF 描边宽度。</param>
        /// <returns>可用于 TMP 文本的描边材质。</returns>
        static Material GetOutlineMaterial(Color color, float width)
        {
            for (int i = 0; i < s_OutlineMaterials.Count; ++i)
            {
                OutlineMaterialEntry entry = s_OutlineMaterials[i];
                bool isColorMatched = entry.color == color;
                bool isWidthMatched = Mathf.Abs(entry.width - width) < 0.001f;
                if (isColorMatched && isWidthMatched)
                {
                    return entry.material;
                }
            }

            TMP_FontAsset fontAsset = GetTmpFont();
            bool isFontNull = fontAsset == null;
            if (isFontNull)
            {
                return null;
            }

            Material baseMaterial = fontAsset.material;
            bool isBaseNull = baseMaterial == null;
            if (isBaseNull)
            {
                return null;
            }

            Material outlineMaterial = new Material(baseMaterial);
            outlineMaterial.name = "fzhjtTmpRuntime Outline";
            outlineMaterial.EnableKeyword("OUTLINE_ON");
            outlineMaterial.SetColor(ShaderUtilities.ID_OutlineColor, color);
            outlineMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            outlineMaterial.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0f);

            OutlineMaterialEntry newEntry = new OutlineMaterialEntry();
            newEntry.color = color;
            newEntry.width = width;
            newEntry.material = outlineMaterial;
            s_OutlineMaterials.Add(newEntry);
            return outlineMaterial;
        }

        /// <summary>把 UGUI 文本锚点转换为 TMP 对齐方式。</summary>
        /// <param name="anchor">UGUI 文本锚点。</param>
        /// <returns>TMP 对齐方式。</returns>
        static TextAlignmentOptions ConvertAlignment(TextAnchor anchor)
        {
            TextAlignmentOptions alignment = TextAlignmentOptions.Center;
            switch (anchor)
            {
                case TextAnchor.UpperLeft:
                    alignment = TextAlignmentOptions.TopLeft;
                    break;
                case TextAnchor.UpperCenter:
                    alignment = TextAlignmentOptions.Top;
                    break;
                case TextAnchor.UpperRight:
                    alignment = TextAlignmentOptions.TopRight;
                    break;
                case TextAnchor.MiddleLeft:
                    alignment = TextAlignmentOptions.Left;
                    break;
                case TextAnchor.MiddleCenter:
                    alignment = TextAlignmentOptions.Center;
                    break;
                case TextAnchor.MiddleRight:
                    alignment = TextAlignmentOptions.Right;
                    break;
                case TextAnchor.LowerLeft:
                    alignment = TextAlignmentOptions.BottomLeft;
                    break;
                case TextAnchor.LowerCenter:
                    alignment = TextAlignmentOptions.Bottom;
                    break;
                case TextAnchor.LowerRight:
                    alignment = TextAlignmentOptions.BottomRight;
                    break;
            }

            return alignment;
        }

        /// <summary>读取登录界面字体。</summary>
        /// <returns>可用于 UGUI Text 的字体。</returns>
        public static Font GetFont()
        {
            bool hasFont = s_Font != null;
            if (hasFont)
            {
                return s_Font;
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bool isFontNull = font == null;
            if (isFontNull)
            {
                STLogger.LogError("登录界面字体未配置，且内置字体加载失败。");
            }

            s_Font = font;
            return s_Font;
        }

        /// <summary>获取指定圆角的九宫格 Sprite，同半径只生成一次。</summary>
        /// <param name="radius">圆角像素半径。</param>
        /// <returns>可用于 Image.Type.Sliced 的 Sprite。</returns>
        public static Sprite GetRoundedSprite(int radius)
        {
            int safeRadius = Mathf.Max(2, radius);
            Sprite cachedSprite;
            bool isCached = s_RoundedSprites.TryGetValue(safeRadius, out cachedSprite);
            if (isCached)
            {
                return cachedSprite;
            }

            int size = (safeRadius * 2) + 8;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "LoginRounded" + safeRadius;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float inner = half - safeRadius;
            for (int y = 0; y < size; ++y)
            {
                for (int x = 0; x < size; ++x)
                {
                    float px = Mathf.Abs(x - half) - inner;
                    float py = Mathf.Abs(y - half) - inner;
                    float outsideX = Mathf.Max(px, 0f);
                    float outsideY = Mathf.Max(py, 0f);
                    float outside = Mathf.Sqrt((outsideX * outsideX) + (outsideY * outsideY));
                    float inside = Mathf.Min(Mathf.Max(px, py), 0f);
                    float distance = outside + inside - safeRadius;
                    float alpha = Mathf.Clamp01(0.5f - distance);
                    byte alphaByte = (byte)(alpha * 255f);
                    pixels[(y * size) + x] = new Color32(255, 255, 255, alphaByte);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);

            float border = safeRadius;
            Vector4 spriteBorder = new Vector4(border, border, border, border);
            Rect spriteRect = new Rect(0f, 0f, size, size);
            Sprite sprite = Sprite.Create(texture, spriteRect, new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, spriteBorder);
            sprite.name = "LoginRounded" + safeRadius;
            s_RoundedSprites.Add(safeRadius, sprite);
            return sprite;
        }

        /// <summary>获取圆形 Sprite，用于状态点与功能按钮。</summary>
        /// <returns>圆形白色 Sprite。</returns>
        public static Sprite GetCircleSprite()
        {
            bool hasSprite = s_CircleSprite != null;
            if (hasSprite)
            {
                return s_CircleSprite;
            }

            int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "LoginCircle";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float radius = half - 1f;
            for (int y = 0; y < size; ++y)
            {
                for (int x = 0; x < size; ++x)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float distance = Mathf.Sqrt((dx * dx) + (dy * dy));
                    float alpha = Mathf.Clamp01(radius + 0.5f - distance);
                    byte alphaByte = (byte)(alpha * 255f);
                    pixels[(y * size) + x] = new Color32(255, 255, 255, alphaByte);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            s_CircleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            s_CircleSprite.name = "LoginCircle";
            return s_CircleSprite;
        }

        /// <summary>获取纯白 Sprite，用于单色图片。</summary>
        /// <returns>纯白 Sprite。</returns>
        public static Sprite GetWhiteSprite()
        {
            bool hasSprite = s_WhiteSprite != null;
            if (hasSprite)
            {
                return s_WhiteSprite;
            }

            Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; ++i)
            {
                pixels[i] = new Color32(255, 255, 255, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            s_WhiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
            s_WhiteSprite.name = "LoginWhite";
            return s_WhiteSprite;
        }

        /// <summary>获取从透明到深色的纵向渐变 Sprite，用于底部压暗。</summary>
        /// <returns>纵向渐变 Sprite。</returns>
        public static Sprite GetVerticalFadeSprite()
        {
            bool hasSprite = s_VerticalFadeSprite != null;
            if (hasSprite)
            {
                return s_VerticalFadeSprite;
            }

            int height = 64;
            Texture2D texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
            texture.name = "LoginVerticalFade";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[height];
            for (int y = 0; y < height; ++y)
            {
                float ratio = y / (height - 1f);
                float alpha = Mathf.Lerp(0.72f, 0f, ratio);
                byte alphaByte = (byte)(alpha * 255f);
                pixels[y] = new Color32(255, 255, 255, alphaByte);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            s_VerticalFadeSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, height),
                new Vector2(0.5f, 0.5f), 100f);
            s_VerticalFadeSprite.name = "LoginVerticalFade";
            return s_VerticalFadeSprite;
        }

        /// <summary>描边材质缓存条目，按颜色与宽度复用同一份材质。</summary>
        struct OutlineMaterialEntry
        {
            public Color color; // 描边颜色
            public float width; // SDF 描边宽度
            public Material material; // 生成的描边材质
        }
    }
}
