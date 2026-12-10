using UnityEngine;

namespace ST.Core.UI
{
    /// <summary>
    /// 统一的刘海、挖孔和系统安全区查询接口。
    /// <para>
    /// Android 优先调用 sdkbase 的 Java ScreenAdaptation，未接入 SDK 时使用内置 JNI。
    /// iOS 使用原生 ScreenAdaptation.mm，并与 Unity Screen.safeArea 取并集。
    /// </para>
    /// </summary>
    public static class ScreenNotch
    {
        /// <summary>当前屏幕四边安全区内缩，单位为像素。</summary>
        public static ScreenCutoutInsets insets
        {
            get
            {
                ScreenCutoutInsets result = ScreenCutout.Refresh();
                return result;
            }
        }

        /// <summary>当前屏幕是否存在刘海或安全区。</summary>
        public static bool hasNotch
        {
            get
            {
                ScreenCutoutInsets currentInsets = ScreenCutout.Refresh();
                bool result = currentInsets.hasCutout;
                return result;
            }
        }

        /// <summary>刘海或安全区的最大单边像素值。</summary>
        public static int notchSize
        {
            get
            {
                ScreenCutoutInsets currentInsets = ScreenCutout.Refresh();
                float horizontal = currentInsets.horizontal;
                float vertical = currentInsets.vertical;
                float maxInset = Mathf.Max(horizontal, vertical);
                int result = Mathf.RoundToInt(maxInset);
                return result;
            }
        }

        /// <summary>重新读取并返回当前安全区。</summary>
        /// <returns>四边安全区内缩。</returns>
        public static ScreenCutoutInsets Refresh()
        {
            ScreenCutoutInsets result = ScreenCutout.Refresh();
            return result;
        }

        /// <summary>兼容旧 NativeModule 的刘海查询接口。</summary>
        /// <returns>存在刘海或安全区时返回 true。</returns>
        public static bool HasNotchInScreen()
        {
            bool result = hasNotch;
            return result;
        }

        /// <summary>兼容旧 NativeModule 的刘海尺寸接口。</summary>
        /// <returns>最大单边像素值。</returns>
        public static int GetNotchSize()
        {
            int result = notchSize;
            return result;
        }
    }
}
