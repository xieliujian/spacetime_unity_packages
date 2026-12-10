#if UNITY_ANDROID && !UNITY_EDITOR
using ST.Core.UI;
using UnityEngine;

namespace ST.Core.Native
{
    /// <summary>Android 原生桥接实现，复用 UI 层的 JNI 刘海读取。</summary>
    public sealed class AndroidNative : NativeBridgeBase
    {
        /// <summary>创建桥接并初始化复用的 Java 类。</summary>
        public AndroidNative()
        {
            AndroidScreenCutout.Initialize();
        }

        /// <summary>平台名称。</summary>
        public override string platformName
        {
            get
            {
                string result = "Android";
                return result;
            }
        }

        /// <summary>当前屏幕是否存在刘海或安全区。</summary>
        /// <returns>存在时返回 true。</returns>
        public override bool HasNotchInScreen()
        {
            NativeScreenInsets insets = GetSafeAreaInsets();
            bool result = insets.hasInset;
            return result;
        }

        /// <summary>返回刘海或安全区的最大单边像素值。</summary>
        /// <returns>最大单边像素值。</returns>
        public override int GetNotchSize()
        {
            NativeScreenInsets insets = GetSafeAreaInsets();
            float horizontal = insets.horizontal;
            float vertical = insets.vertical;
            float maxInset = Mathf.Max(horizontal, vertical);
            int result = Mathf.RoundToInt(maxInset);
            return result;
        }

        /// <summary>读取 Android 安全区四边内缩。</summary>
        /// <returns>安全区内缩。</returns>
        public override NativeScreenInsets GetSafeAreaInsets()
        {
            ScreenCutoutInsets cutout = AndroidScreenCutout.GetInsets(Screen.width, Screen.height);
            NativeScreenInsets result = new NativeScreenInsets(
                cutout.left, cutout.top, cutout.right, cutout.bottom);
            return result;
        }
    }
}
#endif
