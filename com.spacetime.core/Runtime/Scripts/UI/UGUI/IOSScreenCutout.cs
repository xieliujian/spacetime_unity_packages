#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace ST.Core.UI
{
    /// <summary>
    /// iOS 原生安全区读取桥，调用 Plugins/iOS/ScreenAdaptation.mm。
    /// </summary>
    internal static class IOSScreenCutout
    {
        /// <summary>是否存在安全区或刘海。</summary>
        [DllImport("__Internal")]
        static extern int STScreenHasNotch();

        /// <summary>左侧安全区像素。</summary>
        [DllImport("__Internal")]
        static extern float STScreenSafeAreaLeft();

        /// <summary>顶部安全区像素。</summary>
        [DllImport("__Internal")]
        static extern float STScreenSafeAreaTop();

        /// <summary>右侧安全区像素。</summary>
        [DllImport("__Internal")]
        static extern float STScreenSafeAreaRight();

        /// <summary>底部安全区像素。</summary>
        [DllImport("__Internal")]
        static extern float STScreenSafeAreaBottom();

        /// <summary>
        /// 读取 iOS 原生安全区四边内缩。
        /// </summary>
        /// <returns>安全区四边内缩，单位为像素。</returns>
        internal static ScreenCutoutInsets GetInsets()
        {
            float left = STScreenSafeAreaLeft();
            float right = STScreenSafeAreaRight();
            float top = STScreenSafeAreaTop();
            float bottom = STScreenSafeAreaBottom();
            ScreenCutoutInsets result = new ScreenCutoutInsets(left, right, top, bottom);
            return result;
        }

        /// <summary>
        /// 查询原生层是否存在安全区。
        /// </summary>
        /// <returns>存在安全区时返回 true。</returns>
        internal static bool HasNotch()
        {
            int value = STScreenHasNotch();
            bool result = value != 0;
            return result;
        }
    }
}
#endif
