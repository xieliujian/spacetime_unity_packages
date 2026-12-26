using UnityEngine;

namespace ST.Core
{
    /// <summary>音频模块的全局实例、播放后端与运行时状态字段。</summary>
    public sealed partial class AudioModule : ILogicModule
    {
        /// <summary>模块的全局实例，未初始化时为 null。</summary>
        static AudioModule s_Instance;

        /// <summary>由项目接入层注入的底层音频播放后端。</summary>
        readonly IAudioBackend m_Backend;

        /// <summary>是否使用微信 WebGL 的异步内存加载链路；本地平台保持原有同步链路。</summary>
        readonly bool m_UseAsyncBankLoading;

        /// <summary>UI 银行是否加载成功。</summary>
        bool m_IsBankLoaded;

        /// <summary>外部资源尚未下载时是否跳过初始化阶段的银行加载。</summary>
        bool m_IsBankLoadDeferred;

        /// <summary>银行加载批次号，用于忽略重载或关闭后的迟到回调。</summary>
        int m_BankLoadGeneration;

        /// <summary>总音量，范围 0 到 1。</summary>
        float m_MasterVolume = 1f;

        /// <summary>默认层音量，范围 0 到 1。</summary>
        float m_DefaultVolume = 1f;

        /// <summary>UI 层音量，范围 0 到 1。</summary>
        float m_UIVolume = 1f;

        /// <summary>事件创建失败是否已经记录过日志，避免每帧刷屏。</summary>
        bool m_IsMissingEventLogged;

        /// <summary>运行时补上的底层音频监听对象。</summary>
        GameObject m_ListenerObject;
    }
}
