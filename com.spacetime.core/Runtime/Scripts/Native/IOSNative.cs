#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
using ST.Core.UI;
using UnityEngine;

namespace ST.Core.Native
{
    /// <summary>iOS 原生桥接实现，复用 Plugins/iOS 的安全区实现。</summary>
    public sealed class IOSNative : NativeBridgeBase
    {
        /// <summary>通知原生层移除 Unity 启动期间使用的启动图遮罩。</summary>
        [DllImport("__Internal")]
        static extern void STScreenRemoveLaunchOverlay();

        /// <summary>把 AVAudioSession 配置为 Playback 并激活输出。</summary>
        [DllImport("__Internal")]
        static extern void STScreenConfigureAudioPlayback();

        /// <summary>平台名称。</summary>
        public override string platformName
        {
            get
            {
                string result = "iOS";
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

        /// <summary>读取 iOS 安全区四边内缩。</summary>
        /// <returns>安全区内缩。</returns>
        public override NativeScreenInsets GetSafeAreaInsets()
        {
            ScreenCutoutInsets cutout = IOSScreenCutout.GetInsets();
            NativeScreenInsets result = new NativeScreenInsets(
                cutout.left, cutout.top, cutout.right, cutout.bottom);
            return result;
        }

        /// <summary>通知原生层游戏闪屏首帧已经显示并移除原生启动遮罩。</summary>
        public override void NotifySplashReady()
        {
            STScreenRemoveLaunchOverlay();
        }

        /// <summary>在 FMOD 初始化前启用 iOS 游戏音频播放会话。</summary>
        public override void PrepareAudioPlayback()
        {
            STScreenConfigureAudioPlayback();
        }
    }
}
#endif
