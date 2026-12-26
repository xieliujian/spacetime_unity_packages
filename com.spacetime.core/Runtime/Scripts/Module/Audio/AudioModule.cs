using System;
using ST.Core.Logging;
using ST.Core.Native;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core
{
    /// <summary>
    /// 音频模块，负责加载 UI 音效银行、播放音效并维护 Default 与 UI 两层音量。
    /// <para>Core 管理模块状态与公开接口，具体音频 SDK 由项目注入的 IAudioBackend 实现。</para>
    /// </summary>
    public sealed partial class AudioModule
    {
        /// <summary>创建音频模块并注入项目侧底层播放后端。</summary>
        /// <param name="backend">底层音频后端，允许为空以便无音频环境运行。</param>
        public AudioModule(IAudioBackend backend)
            : this(backend, ShouldUseAsyncBankLoading())
        {
        }

        /// <summary>创建音频模块并显式指定银行加载链路，供 WebGL 编译分支与自动化测试使用。</summary>
        /// <param name="backend">底层音频后端，允许为空以便无音频环境运行。</param>
        /// <param name="useAsyncBankLoading">为 true 时使用微信 WebGL 异步内存加载链路。</param>
        public AudioModule(IAudioBackend backend, bool useAsyncBankLoading)
        {
            m_Backend = backend;
            m_UseAsyncBankLoading = useAsyncBankLoading;
        }

        /// <summary>仅在 WebGL 非编辑器构建启用异步内存加载，Android、iOS 等平台继续使用原同步链路。</summary>
        static bool ShouldUseAsyncBankLoading()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }

        /// <summary>音频模块的全局实例，未初始化时为 null。</summary>
        public static AudioModule S
        {
            get { return s_Instance; }
        }

        /// <summary>总音量，赋值后立即写入本地存档。</summary>
        public float masterVolume
        {
            get { return m_MasterVolume; }
            set
            {
                m_MasterVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(AudioDefine.k_PrefMasterVolume, m_MasterVolume);
            }
        }

        /// <summary>默认层音量，赋值后立即写入本地存档。</summary>
        public float defaultVolume
        {
            get { return m_DefaultVolume; }
            set
            {
                m_DefaultVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(AudioDefine.k_PrefDefaultVolume, m_DefaultVolume);
            }
        }

        /// <summary>UI 层音量，赋值后立即写入本地存档。</summary>
        public float uiVolume
        {
            get { return m_UIVolume; }
            set
            {
                m_UIVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(AudioDefine.k_PrefUIVolume, m_UIVolume);
            }
        }

        /// <summary>初始化时登记全局实例、加载音量与银行，并接管全局 UI 交互事件。</summary>
        public override void DoInit()
        {
            s_Instance = this;
            m_IsMissingEventLogged = false;
            LoadVolumes();
            NativeModule.PrepareAudioPlayback();
            if (!m_UseAsyncBankLoading)
            {
                LoadUIBanks();
            }
            else if (m_IsBankLoadDeferred)
            {
                STLogger.LogInfo("[Audio] 外部资源尚未就绪，已延迟 UI 银行加载。");
            }
            else
            {
                LoadUIBanksAsync();
            }

            CreateListener();

            Button.onClickGlobal += OnButtonClick;
            Toggle.onValueChangedGlobal += OnToggleChanged;
            UISoundEvent.onScrollDrag.AddListener(OnScrollDrag);
        }

        /// <summary>关闭时注销全局事件、释放底层实例并销毁监听对象。</summary>
        public override void DoClose()
        {
            Button.onClickGlobal -= OnButtonClick;
            Toggle.onValueChangedGlobal -= OnToggleChanged;
            UISoundEvent.onScrollDrag.RemoveListener(OnScrollDrag);
            if (m_UseAsyncBankLoading)
            {
                STLogger.LogInfoF(
                    "[Audio] 关闭音频模块：作废银行加载批次 {0}，已加载={1}",
                    m_BankLoadGeneration,
                    m_IsBankLoaded);
                m_BankLoadGeneration++;
            }

            m_IsBankLoaded = false;

            bool hasListener = m_ListenerObject != null;
            if (hasListener)
            {
                UnityEngine.Object.Destroy(m_ListenerObject);
                m_ListenerObject = null;
            }

            ReleaseUIInstances();

            bool isSelf = ReferenceEquals(s_Instance, this);
            if (isSelf)
            {
                s_Instance = null;
            }
        }

        /// <summary>播放 UI 层音效。</summary>
        /// <param name="audioID">音效编号，未配置的事件会被忽略。</param>
        public void PlayUI(AudioID audioID)
        {
            string eventPath = AudioDefine.GetEventPath(audioID);
            bool isPathEmpty = string.IsNullOrEmpty(eventPath);
            if (isPathEmpty)
            {
                return;
            }

            IAudioBackend backend = m_Backend;
            bool canPlay = m_IsBankLoaded && backend != null;
            if (!canPlay)
            {
                return;
            }

            try
            {
                float volume = m_MasterVolume * m_UIVolume;
                bool isPlayed = backend.PlayUISound(audioID, eventPath, volume);
                if (!isPlayed)
                {
                    LogMissingEvent(eventPath);
                }
            }
            catch (Exception exception)
            {
                STLogger.LogException(exception);
            }
        }

        /// <summary>按事件路径播放一次音效，音量取总音量与层音量的乘积。</summary>
        /// <param name="eventPath">底层事件路径。</param>
        /// <param name="layer">音效所属层。</param>
        public void PlayEffect(string eventPath, AudioLayer layer)
        {
            bool isPathEmpty = string.IsNullOrEmpty(eventPath);
            if (isPathEmpty)
            {
                return;
            }

            IAudioBackend backend = m_Backend;
            bool canPlay = m_IsBankLoaded && backend != null;
            if (!canPlay)
            {
                return;
            }

            try
            {
                float layerVolume = GetLayerVolume(layer);
                float volume = m_MasterVolume * layerVolume;
                bool isPlayed = backend.PlayEffectSound(eventPath, volume);
                if (!isPlayed)
                {
                    LogMissingEvent(eventPath);
                }
            }
            catch (Exception exception)
            {
                STLogger.LogException(exception);
            }
        }
    }
}
