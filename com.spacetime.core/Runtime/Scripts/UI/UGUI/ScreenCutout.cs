using UnityEngine;

using ST.Core.Native;

namespace ST.Core.UI
{
    /// <summary>
    /// 当前屏幕被刘海、挖孔或系统安全区占用的像素尺寸。
    /// </summary>
    public readonly struct ScreenCutoutInsets
    {
        /// <summary>左侧被占用的像素宽度。</summary>
        public float left { get; }

        /// <summary>右侧被占用的像素宽度。</summary>
        public float right { get; }

        /// <summary>顶部被占用的像素高度。</summary>
        public float top { get; }

        /// <summary>底部被占用的像素高度。</summary>
        public float bottom { get; }

        /// <summary>四边是否存在非零内缩。</summary>
        public bool hasCutout { get; }

        /// <summary>左右两侧中较大的内缩像素值。</summary>
        public float horizontal
        {
            get
            {
                float result = Mathf.Max(left, right);
                return result;
            }
        }

        /// <summary>上下两侧中较大的内缩像素值。</summary>
        public float vertical
        {
            get
            {
                float result = Mathf.Max(top, bottom);
                return result;
            }
        }

        /// <summary>
        /// 构造屏幕内缩尺寸，负值会被截断为 0。
        /// </summary>
        /// <param name="left">左侧像素宽度。</param>
        /// <param name="right">右侧像素宽度。</param>
        /// <param name="top">顶部像素高度。</param>
        /// <param name="bottom">底部像素高度。</param>
        public ScreenCutoutInsets(float left, float right, float top, float bottom)
        {
            this.left = Mathf.Max(0f, left);
            this.right = Mathf.Max(0f, right);
            this.top = Mathf.Max(0f, top);
            this.bottom = Mathf.Max(0f, bottom);

            bool hasHorizontal = this.left > 0f || this.right > 0f;
            bool hasVertical = this.top > 0f || this.bottom > 0f;
            hasCutout = hasHorizontal || hasVertical;
        }

        /// <summary>
        /// 按四边取最大值合并两组内缩尺寸。
        /// </summary>
        /// <param name="first">第一组内缩尺寸。</param>
        /// <param name="second">第二组内缩尺寸。</param>
        /// <returns>合并后的内缩尺寸。</returns>
        public static ScreenCutoutInsets Combine(ScreenCutoutInsets first, ScreenCutoutInsets second)
        {
            float left = Mathf.Max(first.left, second.left);
            float right = Mathf.Max(first.right, second.right);
            float top = Mathf.Max(first.top, second.top);
            float bottom = Mathf.Max(first.bottom, second.bottom);
            ScreenCutoutInsets result = new ScreenCutoutInsets(left, right, top, bottom);
            return result;
        }
    }

    /// <summary>
    /// 读取当前屏幕安全区，并在 Android 旧版本上补充厂商刘海检测。
    /// </summary>
    public static class ScreenCutout
    {
        /// <summary>安全区内缩判定阈值，用于过滤亚像素误差。</summary>
        const float SAFE_AREA_EPSILON = 0.5f;

        /// <summary>最近一次计算出的屏幕内缩。</summary>
        static ScreenCutoutInsets s_Insets;
        /// <summary>最近一次读取的 Unity 安全区。</summary>
        static Rect s_SafeArea;
        /// <summary>最近一次读取的屏幕像素宽度。</summary>
        static int s_ScreenWidth;
        /// <summary>最近一次读取的屏幕像素高度。</summary>
        static int s_ScreenHeight;
        /// <summary>最近一次读取的屏幕朝向。</summary>
        static ScreenOrientation s_Orientation;
        /// <summary>是否已有可用的缓存结果。</summary>
        static bool s_HasCache;

        /// <summary>最近一次读取的屏幕内缩尺寸。</summary>
        public static ScreenCutoutInsets insets
        {
            get { return s_Insets; }
        }

        /// <summary>当前屏幕是否存在安全区或刘海。</summary>
        public static bool hasCutout
        {
            get { return s_Insets.hasCutout; }
        }

        /// <summary>
        /// 重新读取安全区；分辨率和安全区未变化时直接返回缓存。
        /// </summary>
        /// <returns>当前屏幕内缩尺寸，单位为像素。</returns>
        public static ScreenCutoutInsets Refresh()
        {
            Rect safeArea = Screen.safeArea;
            int screenWidth = Screen.width;
            int screenHeight = Screen.height;
            ScreenOrientation orientation = Screen.orientation;

            bool isCacheValid = s_HasCache
                && screenWidth == s_ScreenWidth
                && screenHeight == s_ScreenHeight
                && orientation == s_Orientation
                && safeArea == s_SafeArea;

            if (isCacheValid)
                return s_Insets;

            ScreenCutoutInsets newInsets = Calculate(safeArea, screenWidth, screenHeight);

            s_Insets = newInsets;
            s_SafeArea = safeArea;
            s_ScreenWidth = screenWidth;
            s_ScreenHeight = screenHeight;
            s_Orientation = orientation;
            s_HasCache = true;
            return newInsets;
        }

        /// <summary>
        /// 计算安全区内缩，并在移动端与微信小游戏运行时合并原生刘海数据。
        /// </summary>
        /// <param name="safeArea">Unity 报告的屏幕安全区。</param>
        /// <param name="screenWidth">当前屏幕像素宽度。</param>
        /// <param name="screenHeight">当前屏幕像素高度。</param>
        /// <returns>合并后的屏幕内缩尺寸。</returns>
        static ScreenCutoutInsets Calculate(Rect safeArea, int screenWidth, int screenHeight)
        {
            if (screenWidth <= 0 || screenHeight <= 0)
                return default(ScreenCutoutInsets);

#if (UNITY_IOS || UNITY_ANDROID || UNITY_WEBGL) && !UNITY_EDITOR

#if UNITY_WEBGL && !UNITY_EDITOR
            // 普通浏览器不是小游戏目标；只有微信运行时才采用系统安全区，保持桌面 WebGL 无内缩。
            if (!WeChatNative.isSupported)
                return default(ScreenCutoutInsets);
#endif

            ScreenCutoutInsets safeAreaInsets = GetSafeAreaInsets(safeArea, screenWidth, screenHeight);
            NativeScreenInsets nativeInsets = NativeModule.GetSafeAreaInsets();
            ScreenCutoutInsets bridgeInsets = new ScreenCutoutInsets(
                nativeInsets.left, nativeInsets.right, nativeInsets.top, nativeInsets.bottom);
            ScreenCutoutInsets result = ScreenCutoutInsets.Combine(safeAreaInsets, bridgeInsets);
            return result;

#else

            // Editor 和桌面端的 Screen.safeArea 可能使用游戏视图尺寸，和 Screen.width 不一致。
            // 该差异会被误判为左右刘海并缩小面板根节点，桌面端固定返回无内缩。
            return default(ScreenCutoutInsets);

#endif
        }

        /// <summary>
        /// 把 Unity 安全区转换为四边像素内缩。
        /// </summary>
        /// <param name="safeArea">Unity 报告的屏幕安全区。</param>
        /// <param name="screenWidth">当前屏幕像素宽度。</param>
        /// <param name="screenHeight">当前屏幕像素高度。</param>
        /// <returns>安全区四边内缩。</returns>
        static ScreenCutoutInsets GetSafeAreaInsets(Rect safeArea, int screenWidth, int screenHeight)
        {
            bool hasValidSafeArea = safeArea.width > SAFE_AREA_EPSILON
                && safeArea.height > SAFE_AREA_EPSILON;
            if (!hasValidSafeArea)
                return default(ScreenCutoutInsets);

            float left = Mathf.Max(0f, safeArea.xMin);
            float right = Mathf.Max(0f, (float)screenWidth - safeArea.xMax);
            float bottom = Mathf.Max(0f, safeArea.yMin);
            float top = Mathf.Max(0f, (float)screenHeight - safeArea.yMax);
            ScreenCutoutInsets result = new ScreenCutoutInsets(left, right, top, bottom);
            return result;
        }
    }
}
