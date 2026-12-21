using ST.Core.Logging;
using UnityEngine;

namespace ST.Core
{
    /// <summary>音频模块的 UI 交互响应、音量读取与缺失事件日志部分。</summary>
    public sealed partial class AudioModule
    {
        /// <summary>按钮点击的默认音效。</summary>
        void OnButtonClick()
        {
            PlayUI(AudioID.CommonOperate);
        }

        /// <summary>页签切换的默认音效。</summary>
        /// <param name="isOn">切换后的开关状态。</param>
        void OnToggleChanged(bool isOn)
        {
            PlayUI(AudioID.CommonTabClick);
        }

        /// <summary>列表拖动时播放默认滑动音效。</summary>
        void OnScrollDrag()
        {
            PlayUI(AudioID.UISlidCommon);
        }

        /// <summary>读取本地存档中的三层音量。</summary>
        void LoadVolumes()
        {
            m_MasterVolume = PlayerPrefs.GetFloat(AudioDefine.k_PrefMasterVolume, 1f);
            m_DefaultVolume = PlayerPrefs.GetFloat(AudioDefine.k_PrefDefaultVolume, 1f);
            m_UIVolume = PlayerPrefs.GetFloat(AudioDefine.k_PrefUIVolume, 1f);
        }

        /// <summary>读取指定层的音量倍率。</summary>
        /// <param name="layer">音效所属层。</param>
        /// <returns>该层当前音量倍率。</returns>
        float GetLayerVolume(AudioLayer layer)
        {
            float result = m_DefaultVolume;
            bool isUI = layer == AudioLayer.UI;
            if (isUI)
            {
                result = m_UIVolume;
            }

            return result;
        }

        /// <summary>事件缺失时只记录一次日志。</summary>
        /// <param name="eventPath">未能播放的事件路径。</param>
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
