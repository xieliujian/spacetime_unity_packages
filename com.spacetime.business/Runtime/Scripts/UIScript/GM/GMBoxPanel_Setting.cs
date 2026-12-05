using System.Collections.Generic;
using ST.Core.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 面板设置部分，负责面板偏好开关、背景透明度与未使用控件显隐。
    /// </summary>
    public partial class GMBoxPanel
    {
        /// <summary>隐藏参考工程专用按钮。</summary>
        void HideUnusedControls()
        {
            if (m_CommandLinkButton != null)
            {
                m_CommandLinkButton.gameObject.SetActive(false);
            }

            if (m_SendToRobotToggle != null)
            {
                m_SendToRobotToggle.gameObject.SetActive(false);
            }


            if (m_ClientGMCmdListBtn != null)
            {
                m_ClientGMCmdListBtn.gameObject.SetActive(false);
            }

            if (m_ClientToggleBox != null)
            {
                m_ClientToggleBox.SetIsOnWithoutNotify(false);
                m_ClientToggleBox.gameObject.SetActive(false);
            }

            if (m_CarryToggle != null)
            {
                m_CarryToggle.SetIsOnWithoutNotify(false);
                m_CarryToggle.gameObject.SetActive(false);
            }

            if (m_SendAndCloseToggle != null)
            {
                m_SendAndCloseToggle.SetIsOnWithoutNotify(false);
                m_SendAndCloseToggle.gameObject.SetActive(false);
            }

            if (m_CharacterExplorerButton != null)
            {
                m_CharacterExplorerButton.gameObject.SetActive(false);
            }

            if (m_FavoriteMenuDismiss != null)
            {
                m_FavoriteMenuDismiss.gameObject.SetActive(false);
            }

            if (m_FavoritesEmptyTip != null)
            {
                m_FavoritesEmptyTip.SetActive(false);
            }
        }

        /// <summary>读取面板开关与透明度配置。</summary>
        void LoadPanelPrefs()
        {
            bool isSendAndClose = PlayerPrefs.GetInt(GMDefine.PREF_SEND_AND_CLOSE, 0) == 1;
            bool isCarry = PlayerPrefs.GetInt(GMDefine.PREF_CARRY_EXECUTE, 0) == 1;
            float alpha = PlayerPrefs.GetFloat(GMDefine.PREF_PANEL_ALPHA, 0f);

            if (m_SendAndCloseToggle != null)
            {
                m_SendAndCloseToggle.SetIsOnWithoutNotify(isSendAndClose);
            }

            if (m_CarryToggle != null)
            {
                m_CarryToggle.SetIsOnWithoutNotify(isCarry);
            }

            if (m_AlpheSlider != null)
            {
                m_AlpheSlider.SetValueWithoutNotify(alpha);
            }

            ApplyBackgroundAlpha(alpha);
        }

        /// <summary>保存发送后关闭开关。</summary>
        /// <param name="isOn">开关状态。</param>
        void OnSendAndCloseChanged(bool isOn)
        {
            PlayerPrefs.SetInt(GMDefine.PREF_SEND_AND_CLOSE, isOn ? 1 : 0);
        }

        /// <summary>保存点击执行开关。</summary>
        /// <param name="isOn">开关状态。</param>
        void OnCarryChanged(bool isOn)
        {
            PlayerPrefs.SetInt(GMDefine.PREF_CARRY_EXECUTE, isOn ? 1 : 0);
        }

        /// <summary>切换客户端命令菜单。</summary>
        /// <param name="isOn">是否显示客户端命令。</param>
        void OnClientToggleChanged(bool isOn)
        {
            int menuID = isOn ? GMDefine.MENU_CLIENT : GMDefine.MENU_ALL;
            SelectMenu(menuID);
        }

        /// <summary>调整背景透明度并保存。</summary>
        /// <param name="value">滑条值，0 为不透明，1 为最透明。</param>
        void OnAlphaChanged(float value)
        {
            ApplyBackgroundAlpha(value);
            PlayerPrefs.SetFloat(GMDefine.PREF_PANEL_ALPHA, value);
        }

        /// <summary>按滑条值设置背景透明度。</summary>
        /// <param name="value">滑条值。</param>
        void ApplyBackgroundAlpha(float value)
        {
            bool hasBackground = m_DialogBg != null;
            if (!hasBackground)
            {
                return;
            }

            float alpha = 1f - value;
            m_DialogBg.color = new Color(43f / 255f, 43f / 255f, 43f / 255f, alpha);
        }
    }
}
