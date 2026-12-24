namespace ST.Core.Native
{
    /// <summary>
    /// 原生能力统一入口。按平台创建 AndroidNative、IOSNative 或 NullNative。
    /// <para>接口应在 Unity 主线程调用。</para>
    /// </summary>
    public static class NativeModule
    {
        static INativeBridge s_Bridge;

        /// <summary>当前平台的原生桥接实例。</summary>
        public static INativeBridge bridge
        {
            get
            {
                INativeBridge currentBridge = s_Bridge;
                if (currentBridge == null)
                {
                    currentBridge = CreateBridge();
                    s_Bridge = currentBridge;
                }

                return currentBridge;
            }
        }

        /// <summary>当前原生桥接的平台名称。</summary>
        public static string platformName
        {
            get
            {
                INativeBridge currentBridge = bridge;
                string result = currentBridge.platformName;
                return result;
            }
        }

        /// <summary>当前屏幕是否存在刘海或安全区。</summary>
        /// <returns>存在时返回 true。</returns>
        public static bool HasNotchInScreen()
        {
            INativeBridge currentBridge = bridge;
            bool result = currentBridge.HasNotchInScreen();
            return result;
        }

        /// <summary>返回刘海或安全区的最大单边像素值。</summary>
        /// <returns>最大单边像素值。</returns>
        public static int GetNotchSize()
        {
            INativeBridge currentBridge = bridge;
            int result = currentBridge.GetNotchSize();
            return result;
        }

        /// <summary>返回安全区四边像素内缩。</summary>
        /// <returns>安全区内缩。</returns>
        public static NativeScreenInsets GetSafeAreaInsets()
        {
            INativeBridge currentBridge = bridge;
            NativeScreenInsets result = currentBridge.GetSafeAreaInsets();
            return result;
        }

        /// <summary>通知原生层游戏闪屏首帧已经显示。</summary>
        public static void NotifySplashReady()
        {
            INativeBridge currentBridge = bridge;
            currentBridge.NotifySplashReady();
        }

        /// <summary>在启动音频系统前把 iOS 音频会话配置为游戏播放模式。</summary>
        public static void PrepareAudioPlayback()
        {
            INativeBridge currentBridge = bridge;
            currentBridge.PrepareAudioPlayback();
        }

        /// <summary>按编译平台创建原生桥接。</summary>
        /// <returns>平台桥接实例。</returns>
        static INativeBridge CreateBridge()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNative androidBridge = new AndroidNative();
            return androidBridge;
#elif UNITY_IOS && !UNITY_EDITOR
            IOSNative iosBridge = new IOSNative();
            return iosBridge;
#elif UNITY_WEBGL && !UNITY_EDITOR
            bool isWeChat = WeChatNative.isSupported;
            if (isWeChat)
            {
                WeChatNative weChatBridge = new WeChatNative();
                return weChatBridge;
            }

            NullNative webGlBridge = new NullNative();
            return webGlBridge;
#else
            NullNative nullBridge = new NullNative();
            return nullBridge;
#endif
        }
    }
}
