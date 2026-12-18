namespace ST.Core.Native
{
    /// <summary>平台原生桥接的统一接口。</summary>
    public interface INativeBridge
    {
        /// <summary>当前实现的平台名称。</summary>
        string platformName { get; }

        /// <summary>当前屏幕是否存在刘海或安全区。</summary>
        /// <returns>存在时返回 true。</returns>
        bool HasNotchInScreen();

        /// <summary>返回刘海或安全区的最大单边像素值。</summary>
        /// <returns>最大单边像素值。</returns>
        int GetNotchSize();

        /// <summary>返回安全区四边像素内缩。</summary>
        /// <returns>安全区内缩。</returns>
        NativeScreenInsets GetSafeAreaInsets();

        /// <summary>通知原生层游戏闪屏首帧已经显示。</summary>
        void NotifySplashReady();

        /// <summary>在启动音频系统前把 iOS 音频会话配置为游戏播放模式。</summary>
        void PrepareAudioPlayback();
    }
}
