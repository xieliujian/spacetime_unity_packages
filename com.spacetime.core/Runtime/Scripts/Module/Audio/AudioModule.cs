using System;
using System.IO;
using FMODUnity;
using ST.Core.Logging;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core
{
    /// <summary>
    /// 音频模块，负责加载 UI 音效银行、播放音效并维护 Default 与 UI 两层音量。
    /// <para>
    /// 底层使用 FMOD，UI 点击音由 ugui 的全局事件统一触发，业务按钮不需要单独挂组件。
    /// </para>
    /// </summary>
    public sealed class AudioModule : ILogicModule
    {
        /// <summary>模块的全局实例，未初始化时为 null。</summary>
        static AudioModule s_Instance;

        /// <summary>UI 银行是否加载成功。</summary>
        bool m_IsBankLoaded;

        /// <summary>总音量，范围 0 到 1。</summary>
        float m_MasterVolume = 1f;

        /// <summary>默认层音量，范围 0 到 1。</summary>
        float m_DefaultVolume = 1f;

        /// <summary>UI 层音量，范围 0 到 1。</summary>
        float m_UIVolume = 1f;

        /// <summary>事件创建失败是否已经记录过日志，避免每帧刷屏。</summary>
        bool m_IsMissingEventLogged;

        /// <summary>音频模块的全局实例，未初始化时为 null。</summary>
        public static AudioModule S
        {
            get
            {
                return s_Instance;
            }
        }

        /// <summary>总音量，赋值后立即写入本地存档。</summary>
        public float masterVolume
        {
            get
            {
                return m_MasterVolume;
            }
            set
            {
                m_MasterVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(AudioDefine.k_PrefMasterVolume, m_MasterVolume);
            }
        }

        /// <summary>默认层音量，赋值后立即写入本地存档。</summary>
        public float defaultVolume
        {
            get
            {
                return m_DefaultVolume;
            }
            set
            {
                m_DefaultVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(AudioDefine.k_PrefDefaultVolume, m_DefaultVolume);
            }
        }

        /// <summary>UI 层音量，赋值后立即写入本地存档。</summary>
        public float uiVolume
        {
            get
            {
                return m_UIVolume;
            }
            set
            {
                m_UIVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(AudioDefine.k_PrefUIVolume, m_UIVolume);
            }
        }

        /// <summary>初始化时登记全局实例、加载音量与银行，并接管 ugui 的全局点击事件。</summary>
        public override void DoInit()
        {
            s_Instance = this;
            LoadVolumes();
            LoadUIBanks();

            Button.onClickGlobal += OnButtonClick;
            Toggle.onValueChangedGlobal += OnToggleChanged;
        }

        /// <summary>关闭时注销全局事件并清理实例引用。</summary>
        public override void DoClose()
        {
            Button.onClickGlobal -= OnButtonClick;
            Toggle.onValueChangedGlobal -= OnToggleChanged;
            m_IsBankLoaded = false;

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
            PlayEffect(eventPath, AudioLayer.UI);
        }

        /// <summary>按事件路径播放一次音效，音量取总音量与层音量的乘积。</summary>
        /// <param name="eventPath">FMOD 事件路径。</param>
        /// <param name="layer">音效所属层。</param>
        public void PlayEffect(string eventPath, AudioLayer layer)
        {
            bool isPathEmpty = string.IsNullOrEmpty(eventPath);
            if (isPathEmpty)
            {
                return;
            }

            bool canPlay = m_IsBankLoaded;
            if (!canPlay)
            {
                return;
            }

            try
            {
                FMOD.Studio.EventInstance instance = RuntimeManager.CreateInstance(eventPath);
                bool isValid = instance.isValid();
                if (!isValid)
                {
                    LogMissingEvent(eventPath);
                    return;
                }

                float layerVolume = GetLayerVolume(layer);
                instance.setVolume(m_MasterVolume * layerVolume);
                instance.start();
                instance.release();
            }
            catch (Exception exception)
            {
                STLogger.LogException(exception);
            }
        }

        /// <summary>按钮点击的默认音效。</summary>
        void OnButtonClick()
        {
            PlayUI(AudioID.CommonOperate);
        }

        /// <summary>页签切换的默认音效。</summary>
        void OnToggleChanged(bool isOn)
        {
            PlayUI(AudioID.CommonTabClick);
        }

        /// <summary>加载 UI 音效银行，银行缺失时只记录警告，不影响启动。</summary>
        void LoadUIBanks()
        {
            string bankDir = Path.Combine(Application.streamingAssetsPath, AudioDefine.k_BankDir);
            string uiBankPath = Path.Combine(bankDir, AudioDefine.k_UIBank);
            string stringsBankPath = Path.Combine(bankDir, AudioDefine.k_UIStringsBank);

            bool isUIBankExists = File.Exists(uiBankPath);
            if (!isUIBankExists)
            {
                STLogger.LogWarningF("[Audio] UI 银行不存在：{0}", uiBankPath);
                return;
            }

            try
            {
                RuntimeManager.LoadBankLR(uiBankPath, true);

                bool isStringsBankExists = File.Exists(stringsBankPath);
                if (isStringsBankExists)
                {
                    RuntimeManager.LoadBankLR(stringsBankPath, true);
                }

                m_IsBankLoaded = true;
                STLogger.LogInfoF("[Audio] UI 银行已加载：{0}", uiBankPath);
            }
            catch (Exception exception)
            {
                STLogger.LogException(exception);
            }
        }

        /// <summary>读取本地存档中的三层音量。</summary>
        void LoadVolumes()
        {
            m_MasterVolume = PlayerPrefs.GetFloat(AudioDefine.k_PrefMasterVolume, 1f);
            m_DefaultVolume = PlayerPrefs.GetFloat(AudioDefine.k_PrefDefaultVolume, 1f);
            m_UIVolume = PlayerPrefs.GetFloat(AudioDefine.k_PrefUIVolume, 1f);
        }

        /// <summary>读取指定层的音量倍率。</summary>
        float GetLayerVolume(AudioLayer layer)
        {
            bool isUI = layer == AudioLayer.UI;
            if (isUI)
            {
                return m_UIVolume;
            }

            return m_DefaultVolume;
        }

        /// <summary>事件缺失时只记录一次日志。</summary>
        void LogMissingEvent(string eventPath)
        {
            bool isLogged = m_IsMissingEventLogged;
            if (isLogged)
            {
                return;
            }

            m_IsMissingEventLogged = true;
            STLogger.LogWarningF("[Audio] 事件不存在或未加载：{0}", eventPath);
        }
    }
}
