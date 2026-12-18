namespace ST.Core.Native
{
    /// <summary>原生桥接基类，提供无原生能力时的默认实现。</summary>
    public abstract class NativeBridgeBase : INativeBridge
    {
        /// <summary>当前实现的平台名称。</summary>
        public abstract string platformName { get; }

        /// <summary>默认不存在刘海。</summary>
        /// <returns>false。</returns>
        public virtual bool HasNotchInScreen()
        {
            bool result = false;
            return result;
        }

        /// <summary>默认刘海尺寸为 0。</summary>
        /// <returns>0。</returns>
        public virtual int GetNotchSize()
        {
            int result = 0;
            return result;
        }

        /// <summary>默认没有安全区内缩。</summary>
        /// <returns>空的四边内缩。</returns>
        public virtual NativeScreenInsets GetSafeAreaInsets()
        {
            NativeScreenInsets result = default(NativeScreenInsets);
            return result;
        }

        /// <summary>默认不处理闪屏首帧就绪通知。</summary>
        public virtual void NotifySplashReady()
        {
        }

        /// <summary>默认不需要额外配置音频会话。</summary>
        public virtual void PrepareAudioPlayback()
        {
        }
    }
}
