#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core.UI
{
    /// <summary>
    /// Android 刘海读取实现，优先使用 DisplayCutout，旧系统再按厂商 API 兜底。
    /// </summary>
    internal static class AndroidScreenCutout
    {
        /// <summary>vivo 刘海特性位。</summary>
        const int VIVO_NOTCH_FEATURE = 0x00000020;

        /// <summary>是否已经记录过读取失败，避免轮询时刷屏。</summary>
        static bool s_HasLoggedError;
        /// <summary>缓存的状态栏高度，-1 表示尚未读取。</summary>
        static int s_StatusBarHeight = -1;
        /// <summary>sdkbase Java 桥是否不可用，避免重复查找类。</summary>
        static bool s_SdkBridgeUnavailable;

        /// <summary>缓存的 UnityPlayer Java 类。</summary>
        static AndroidJavaClass s_UnityPlayerClass;
        /// <summary>缓存的 SDKBase 刘海适配 Java 类。</summary>
        static AndroidJavaClass s_ScreenAdaptationClass;
        /// <summary>缓存的华为刘海 Java 类。</summary>
        static AndroidJavaClass s_HuaweiNotchClass;
        /// <summary>缓存的 vivo 刘海特性 Java 类。</summary>
        static AndroidJavaClass s_VivoFeatureClass;
        /// <summary>缓存的系统属性 Java 类。</summary>
        static AndroidJavaClass s_SystemPropertiesClass;
        /// <summary>Java 类是否已经完成初始化。</summary>
        static bool s_IsJavaClassInitialized;

        /// <summary>
        /// 初始化并缓存运行时反复使用的 Java 类，缺失的厂商类保留为 null。
        /// </summary>
        internal static void Initialize()
        {
            bool isInitialized = s_IsJavaClassInitialized;
            if (isInitialized)
            {
                return;
            }

            s_IsJavaClassInitialized = true;
            s_UnityPlayerClass = TryCreateJavaClass("com.unity3d.player.UnityPlayer");
            s_ScreenAdaptationClass = TryCreateJavaClass("com.spacetime.sdkbase.ScreenAdaptation");
            s_HuaweiNotchClass = TryCreateJavaClass("com.huawei.android.util.HwNotchSizeUtil");
            s_VivoFeatureClass = TryCreateJavaClass("android.util.FtFeature");
            s_SystemPropertiesClass = TryCreateJavaClass("android.os.SystemProperties");

            bool hasSdkBridge = s_ScreenAdaptationClass != null;
            if (!hasSdkBridge)
            {
                s_SdkBridgeUnavailable = true;
            }
        }

        /// <summary>
        /// 尝试创建 Java 类包装，类不存在时返回 null。
        /// </summary>
        /// <param name="className">完整 Java 类名。</param>
        /// <returns>可复用的 Java 类包装，失败时为 null。</returns>
        static AndroidJavaClass TryCreateJavaClass(string className)
        {
            AndroidJavaClass result;
            try
            {
                result = new AndroidJavaClass(className);
            }
            catch (Exception)
            {
                result = null;
            }

            return result;
        }

        /// <summary>
        /// 读取当前 Android 屏幕的刘海尺寸。
        /// </summary>
        /// <param name="screenWidth">当前屏幕像素宽度。</param>
        /// <param name="screenHeight">当前屏幕像素高度。</param>
        /// <returns>刘海四边内缩，单位为像素。</returns>
        internal static ScreenCutoutInsets GetInsets(int screenWidth, int screenHeight)
        {
            Initialize();

            ScreenCutoutInsets sdkInsets;
            bool hasSdkInsets = TryGetSdkInsets(out sdkInsets);
            if (hasSdkInsets)
                return sdkInsets;

            ScreenCutoutInsets windowInsets = GetWindowInsets(screenWidth, screenHeight);
            bool hasWindowCutout = windowInsets.hasCutout;
            if (hasWindowCutout)
                return windowInsets;

            ScreenCutoutInsets vendorInsets = GetVendorInsets(screenWidth, screenHeight);
            return vendorInsets;
        }

        /// <summary>
        /// 优先调用 sdkbase 的 Java ScreenAdaptation，未接入 SDK 时返回 false。
        /// </summary>
        /// <param name="insets">输出 Java 层返回的四边像素内缩。</param>
        /// <returns>Java 层检测到刘海时返回 true。</returns>
        static bool TryGetSdkInsets(out ScreenCutoutInsets insets)
        {
            insets = default(ScreenCutoutInsets);
            bool isSdkBridgeUnavailable = s_SdkBridgeUnavailable;
            if (isSdkBridgeUnavailable)
                return false;

            AndroidJavaClass unityPlayerClass = s_UnityPlayerClass;
            AndroidJavaClass adaptationClass = s_ScreenAdaptationClass;
            bool hasUnityPlayerClass = unityPlayerClass != null;
            bool hasAdaptationClass = adaptationClass != null;
            bool canRead = hasUnityPlayerClass && hasAdaptationClass;
            if (!canRead)
                return false;

            try
            {
                using (AndroidJavaObject activity = unityPlayerClass.GetStatic<AndroidJavaObject>(
                    "currentActivity"))
                {
                    if (activity == null)
                        return false;

                    int[] values = adaptationClass.CallStatic<int[]>("getSafeAreaInsets", activity);
                    bool hasValues = values != null && values.Length >= 4;
                    if (!hasValues)
                        return false;

                    ScreenCutoutInsets result = new ScreenCutoutInsets(
                        values[0], values[2], values[1], values[3]);
                    insets = result;
                    return result.hasCutout;
                }
            }
            catch (Exception)
            {
                s_SdkBridgeUnavailable = true;
                return false;
            }
        }

        /// <summary>
        /// 通过 Android 9 的 DisplayCutout 读取刘海矩形。
        /// </summary>
        /// <param name="screenWidth">当前屏幕像素宽度。</param>
        /// <param name="screenHeight">当前屏幕像素高度。</param>
        /// <returns>刘海四边内缩，未检测到时返回零值。</returns>
        static ScreenCutoutInsets GetWindowInsets(int screenWidth, int screenHeight)
        {
            AndroidJavaClass unityPlayerClass = s_UnityPlayerClass;
            bool hasUnityPlayerClass = unityPlayerClass != null;
            if (!hasUnityPlayerClass)
                return default(ScreenCutoutInsets);

            try
            {
                using (AndroidJavaObject activity = unityPlayerClass.GetStatic<AndroidJavaObject>(
                    "currentActivity"))
                {
                    if (activity == null)
                        return default(ScreenCutoutInsets);

                    using (AndroidJavaObject window = activity.Call<AndroidJavaObject>("getWindow"))
                    using (AndroidJavaObject decorView = window.Call<AndroidJavaObject>("getDecorView"))
                    using (AndroidJavaObject rootInsets = decorView.Call<AndroidJavaObject>(
                        "getRootWindowInsets"))
                    {
                        if (rootInsets == null)
                            return default(ScreenCutoutInsets);

                        using (AndroidJavaObject displayCutout = rootInsets.Call<AndroidJavaObject>(
                            "getDisplayCutout"))
                        {
                            if (displayCutout == null)
                                return default(ScreenCutoutInsets);

                            using (AndroidJavaObject boundingRects = displayCutout.Call<AndroidJavaObject>(
                                "getBoundingRects"))
                            {
                                if (boundingRects == null)
                                    return default(ScreenCutoutInsets);

                                ScreenCutoutInsets result = ReadBoundingRects(
                                    boundingRects, screenWidth, screenHeight);
                                return result;
                            }
                        }
                    }
                }
            }
            catch (Exception exception)
            {
                LogErrorOnce("DisplayCutout", exception);
                return default(ScreenCutoutInsets);
            }
        }

        /// <summary>
        /// 把 Java 的刘海矩形列表转换成屏幕四边内缩。
        /// </summary>
        /// <param name="boundingRects">Java List&lt;Rect&gt; 包装对象。</param>
        /// <param name="screenWidth">当前屏幕像素宽度。</param>
        /// <param name="screenHeight">当前屏幕像素高度。</param>
        /// <returns>刘海四边内缩，单位为像素。</returns>
        static ScreenCutoutInsets ReadBoundingRects(
            AndroidJavaObject boundingRects,
            int screenWidth,
            int screenHeight)
        {
            int rectCount = boundingRects.Call<int>("size");
            float left = 0f;
            float right = 0f;
            float top = 0f;
            float bottom = 0f;

            for (int i = 0; i < rectCount; i++)
            {
                using (AndroidJavaObject rect = boundingRects.Call<AndroidJavaObject>("get", i))
                {
                    if (rect == null)
                        continue;

                    int rectLeft = rect.Get<int>("left");
                    int rectTop = rect.Get<int>("top");
                    int rectRight = rect.Get<int>("right");
                    int rectBottom = rect.Get<int>("bottom");
                    int centerX = (rectLeft + rectRight) / 2;
                    int centerY = (rectTop + rectBottom) / 2;
                    bool isLeftNotch = centerX < screenWidth / 2;
                    bool isRightNotch = centerX > screenWidth / 2;
                    bool isTopNotch = centerY < screenHeight / 2;

                    if (isLeftNotch)
                    {
                        left = Mathf.Max(left, rectRight);
                    }
                    else if (isRightNotch)
                    {
                        float rightInset = screenWidth - rectLeft;
                        right = Mathf.Max(right, rightInset);
                    }
                    else if (isTopNotch)
                    {
                        top = Mathf.Max(top, rectBottom);
                    }
                    else
                    {
                        float bottomInset = screenHeight - rectTop;
                        bottom = Mathf.Max(bottom, bottomInset);
                    }
                }
            }

            ScreenCutoutInsets result = new ScreenCutoutInsets(left, right, top, bottom);
            return result;
        }

        /// <summary>
        /// 在旧 Android 系统上依次尝试华为、OPPO、小米和 vivo 的刘海接口。
        /// </summary>
        /// <param name="screenWidth">当前屏幕像素宽度。</param>
        /// <param name="screenHeight">当前屏幕像素高度。</param>
        /// <returns>厂商刘海四边内缩，未检测到时返回零值。</returns>
        static ScreenCutoutInsets GetVendorInsets(int screenWidth, int screenHeight)
        {
            float side = 0f;
            bool hasNotch = TryGetHuaweiNotch(out side);

            if (!hasNotch)
                hasNotch = TryGetOppoNotch(out side);

            if (!hasNotch)
                hasNotch = TryGetXiaomiNotch(out side);

            if (!hasNotch)
                hasNotch = TryGetVivoNotch(out side);

            if (!hasNotch || side <= 0f)
                return default(ScreenCutoutInsets);

            ScreenCutoutInsets result = CreateSideInsets(side, screenWidth, screenHeight);
            return result;
        }

        /// <summary>
        /// 把单个侧边刘海宽度转换为横屏或竖屏内缩。
        /// </summary>
        /// <param name="side">刘海突出宽度，单位为像素。</param>
        /// <param name="screenWidth">当前屏幕像素宽度。</param>
        /// <param name="screenHeight">当前屏幕像素高度。</param>
        /// <returns>横屏时左右内缩，竖屏时顶部内缩。</returns>
        static ScreenCutoutInsets CreateSideInsets(float side, int screenWidth, int screenHeight)
        {
            bool isLandscape = screenWidth >= screenHeight;
            ScreenCutoutInsets result;

            if (isLandscape)
            {
                result = new ScreenCutoutInsets(side, side, 0f, 0f);
            }
            else
            {
                result = new ScreenCutoutInsets(0f, 0f, side, 0f);
            }

            return result;
        }

        /// <summary>
        /// 读取华为刘海宽度。
        /// </summary>
        /// <param name="side">输出刘海侧边宽度，单位为像素。</param>
        /// <returns>检测到华为刘海时返回 true。</returns>
        static bool TryGetHuaweiNotch(out float side)
        {
            side = 0f;

            AndroidJavaClass notchClass = s_HuaweiNotchClass;
            bool hasNotchClass = notchClass != null;
            if (!hasNotchClass)
                return false;

            try
            {
                bool hasNotch = notchClass.CallStatic<bool>("hasNotchInScreen");
                if (!hasNotch)
                    return false;

                int[] notchSize = notchClass.CallStatic<int[]>("getNotchSize");
                if (notchSize == null || notchSize.Length < 2)
                    return false;

                int notchWidth = notchSize[0];
                int notchHeight = notchSize[1];
                side = Mathf.Min(notchWidth, notchHeight);
                bool hasSide = side > 0f;
                return hasSide;
            }
            catch (Exception exception)
            {
                LogErrorOnce("Huawei", exception);
                return false;
            }
        }

        /// <summary>
        /// 读取 OPPO 系统属性中的刘海尺寸。
        /// </summary>
        /// <param name="side">输出刘海侧边宽度，单位为像素。</param>
        /// <returns>检测到 OPPO 刘海时返回 true。</returns>
        static bool TryGetOppoNotch(out float side)
        {
            side = 0f;
            string propertyValue = string.Empty;
            bool hasProperty = TryGetSystemProperty(
                "ro.oppo.screen.heteromorphism", out propertyValue);
            bool hasValue = hasProperty && !string.IsNullOrEmpty(propertyValue);

            if (!hasValue)
                return false;

            int lastCommaIndex = propertyValue.LastIndexOf(',');
            string lastToken = propertyValue;
            if (lastCommaIndex >= 0 && lastCommaIndex + 1 < propertyValue.Length)
                lastToken = propertyValue.Substring(lastCommaIndex + 1);

            int notchSize = 0;
            bool isParsed = int.TryParse(lastToken, out notchSize);
            bool hasSize = isParsed && notchSize > 0;

            if (!hasSize)
                return false;

            side = notchSize;
            return true;
        }

        /// <summary>
        /// 读取小米刘海开关，并用状态栏高度估算侧边宽度。
        /// </summary>
        /// <param name="side">输出刘海侧边宽度，单位为像素。</param>
        /// <returns>检测到小米刘海时返回 true。</returns>
        static bool TryGetXiaomiNotch(out float side)
        {
            side = 0f;
            string propertyValue = string.Empty;
            bool hasProperty = TryGetSystemProperty("ro.miui.notch", out propertyValue);
            bool hasNotch = hasProperty && propertyValue == "1";

            if (!hasNotch)
                return false;

            int statusBarHeight = GetStatusBarHeight();
            side = statusBarHeight;
            bool hasSide = statusBarHeight > 0;
            return hasSide;
        }

        /// <summary>
        /// 读取 vivo 刘海开关，并用状态栏高度估算侧边宽度。
        /// </summary>
        /// <param name="side">输出刘海侧边宽度，单位为像素。</param>
        /// <returns>检测到 vivo 刘海时返回 true。</returns>
        static bool TryGetVivoNotch(out float side)
        {
            side = 0f;

            AndroidJavaClass featureClass = s_VivoFeatureClass;
            bool hasFeatureClass = featureClass != null;
            if (!hasFeatureClass)
                return false;

            try
            {
                bool hasNotch = featureClass.CallStatic<bool>(
                    "isFeatureSupport", VIVO_NOTCH_FEATURE);
                if (!hasNotch)
                    return false;

                int statusBarHeight = GetStatusBarHeight();
                side = statusBarHeight;
                bool hasSide = statusBarHeight > 0;
                return hasSide;
            }
            catch (Exception exception)
            {
                LogErrorOnce("Vivo", exception);
                return false;
            }
        }

        /// <summary>
        /// 读取 Android 系统属性。
        /// </summary>
        /// <param name="key">属性名。</param>
        /// <param name="value">输出属性值，失败时为空字符串。</param>
        /// <returns>读取到非空属性时返回 true。</returns>
        static bool TryGetSystemProperty(string key, out string value)
        {
            value = string.Empty;

            AndroidJavaClass systemProperties = s_SystemPropertiesClass;
            bool hasSystemProperties = systemProperties != null;
            if (!hasSystemProperties)
                return false;

            try
            {
                string propertyValue = systemProperties.CallStatic<string>("get", key);
                bool hasValue = !string.IsNullOrEmpty(propertyValue);
                if (!hasValue)
                    return false;

                value = propertyValue;
                return true;
            }
            catch (Exception exception)
            {
                LogErrorOnce(key, exception);
                return false;
            }
        }

        /// <summary>
        /// 读取 Android 状态栏高度并缓存。
        /// </summary>
        /// <returns>状态栏高度，单位为像素；读取失败时返回 0。</returns>
        static int GetStatusBarHeight()
        {
            bool hasCache = s_StatusBarHeight >= 0;
            if (hasCache)
                return s_StatusBarHeight;

            s_StatusBarHeight = 0;

            AndroidJavaClass unityPlayerClass = s_UnityPlayerClass;
            bool hasUnityPlayerClass = unityPlayerClass != null;
            if (!hasUnityPlayerClass)
                return s_StatusBarHeight;

            try
            {
                using (AndroidJavaObject activity = unityPlayerClass.GetStatic<AndroidJavaObject>(
                    "currentActivity"))
                {
                    if (activity == null)
                        return s_StatusBarHeight;

                    using (AndroidJavaObject resources = activity.Call<AndroidJavaObject>(
                        "getResources"))
                    {
                        int resourceId = resources.Call<int>(
                            "getIdentifier", "status_bar_height", "dimen", "android");
                        if (resourceId <= 0)
                            return s_StatusBarHeight;

                        int height = resources.Call<int>("getDimensionPixelSize", resourceId);
                        s_StatusBarHeight = height;
                    }
                }
            }
            catch (Exception exception)
            {
                LogErrorOnce("status_bar_height", exception);
            }

            return s_StatusBarHeight;
        }

        /// <summary>
        /// 只记录一次 Android 刘海读取失败，避免轮询时刷屏。
        /// </summary>
        /// <param name="source">失败的检测来源。</param>
        /// <param name="exception">捕获到的异常。</param>
        static void LogErrorOnce(string source, Exception exception)
        {
            if (s_HasLoggedError)
                return;

            s_HasLoggedError = true;
            STLogger.LogWarningF("[ScreenCutout] Android {0} 读取失败：{1}", source, exception.Message);
        }
    }
}
#endif
