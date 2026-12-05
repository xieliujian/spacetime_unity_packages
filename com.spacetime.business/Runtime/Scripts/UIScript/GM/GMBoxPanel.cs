using System.Collections.Generic;
using ST.Core.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 面板，绑定参考工程 GMBoxPanel 预制体的层级与字段，提供菜单、命令、收藏、历史和输出能力。
    /// </summary>
    public partial class GMBoxPanel : AbstractPanel
    {
        /// <summary>初始化按钮、列表回调与右键收藏回调。</summary>
        protected override void OnCreate()
        {
            Canvas canvas = GetComponent<Canvas>();
            bool hasCanvas = canvas != null;
            if (hasCanvas)
            {
                canvas.overrideSorting = true;
            }

            CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
            bool hasCanvasGroup = canvasGroup != null;
            if (!hasCanvasGroup)
            {
                gameObject.AddComponent<CanvasGroup>();
            }

            m_Module = GMModule.S;
            m_CommandRightClickAction = OnCommandRightClick;

            if (m_SendButton != null)
            {
                m_SendButton.onClick.AddListener(OnClickSend);
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.AddListener(CloseSelfPanel);
            }

            if (m_ExitButton != null)
            {
                m_ExitButton.onClick.AddListener(CloseSelfPanel);
            }

            if (m_HistoryButton != null)
            {
                m_HistoryButton.onClick.AddListener(OpenHistory);
            }

            if (m_HistoryDismissButton != null)
            {
                m_HistoryDismissButton.onClick.AddListener(CloseHistory);
            }

            if (m_FavoritesButton != null)
            {
                m_FavoritesButton.onClick.AddListener(SelectFavoritesMenu);
            }

            if (m_ClientGMCmdListBtn != null)
            {
                m_ClientGMCmdListBtn.onClick.AddListener(SelectClientMenu);
            }

            if (m_SendAndCloseToggle != null)
            {
                m_SendAndCloseToggle.onValueChanged.AddListener(OnSendAndCloseChanged);
            }

            if (m_CarryToggle != null)
            {
                m_CarryToggle.onValueChanged.AddListener(OnCarryChanged);
            }

            if (m_ClientToggleBox != null)
            {
                m_ClientToggleBox.onValueChanged.AddListener(OnClientToggleChanged);
            }

            if (m_AlpheSlider != null)
            {
                m_AlpheSlider.onValueChanged.AddListener(OnAlphaChanged);
            }

            if (m_Input != null)
            {
                m_Input.onSubmit.AddListener(OnInputSubmitted);
            }

            if (m_BtnViewList != null)
            {
                m_BtnViewList.onCellUpdate = OnMenuCellUpdate;
            }

            if (m_GUIBtnViewList != null)
            {
                m_GUIBtnViewList.onCellUpdate = OnCommandCellUpdate;
            }

            if (m_HistoryList != null)
            {
                m_HistoryList.onCellUpdate = OnHistoryCellUpdate;
            }

            HideUnusedControls();
        }

        /// <summary>打开面板，订阅模块事件并刷新列表。</summary>
        /// <param name="args">打开参数。</param>
        protected override void OnOpen(object[] args)
        {
            m_Module = GMModule.S;
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                if (m_InfoText != null)
                {
                    m_InfoText.text = "GMModule 尚未创建。";
                }

                return;
            }

            m_Module.NotifyPanelOpened();
            SubscribeModuleEvents();
            LoadPanelPrefs();
            CloseHistory();
            CloseFavoriteMenu();
            m_HistoryCursor = m_Module.historyCount;
            RefreshMenus();
            RefreshOutput();

            if (m_Input != null)
            {
                m_Input.ActivateInputField();
            }
        }

        /// <summary>关闭面板，取消事件订阅。</summary>
        protected override void OnClose()
        {
            UnsubscribeModuleEvents();
            CloseHistory();
            CloseFavoriteMenu();

            bool hasModule = m_Module != null;
            if (hasModule)
            {
                m_Module.NotifyPanelClosed();
            }
        }

        /// <summary>销毁面板时移除按钮监听。</summary>
        protected override void OnDispose()
        {
            UnsubscribeModuleEvents();

            if (m_SendButton != null)
            {
                m_SendButton.onClick.RemoveAllListeners();
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveAllListeners();
            }

            if (m_ExitButton != null)
            {
                m_ExitButton.onClick.RemoveAllListeners();
            }

            if (m_HistoryButton != null)
            {
                m_HistoryButton.onClick.RemoveAllListeners();
            }

            if (m_HistoryDismissButton != null)
            {
                m_HistoryDismissButton.onClick.RemoveAllListeners();
            }

            if (m_FavoritesButton != null)
            {
                m_FavoritesButton.onClick.RemoveAllListeners();
            }

            if (m_ClientGMCmdListBtn != null)
            {
                m_ClientGMCmdListBtn.onClick.RemoveAllListeners();
            }

            if (m_Input != null)
            {
                m_Input.onSubmit.RemoveListener(OnInputSubmitted);
            }
        }

        /// <summary>处理历史浏览、关闭遮罩与回车发送。</summary>
        void Update()
        {
            bool isPanelOpened = isOpened;
            if (!isPanelOpened)
            {
                return;
            }

            bool isHistoryOpen = m_HistoryDismissButton != null && m_HistoryDismissButton.gameObject.activeSelf;
            bool isEscapePressed = Input.GetKeyDown(KeyCode.Escape);
            if (isHistoryOpen && isEscapePressed)
            {
                CloseHistory();
                return;
            }

            bool isInputFocused = m_Input != null && m_Input.isFocused;
            if (!isInputFocused)
            {
                return;
            }

            bool isUpPressed = Input.GetKeyDown(KeyCode.UpArrow);
            if (isUpPressed)
            {
                NavigateHistory(-1);
            }

            bool isDownPressed = Input.GetKeyDown(KeyCode.DownArrow);
            if (isDownPressed)
            {
                NavigateHistory(1);
            }
        }

        /// <summary>订阅 GM 模块数据变化事件。</summary>
        void SubscribeModuleEvents()
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            m_Module.outputChangedEvent.AddListener(RefreshOutput);
            m_Module.commandsChangedEvent.AddListener(RefreshMenus);
            m_Module.presetsChangedEvent.AddListener(RefreshMenus);
            m_Module.favoritesChangedEvent.AddListener(RefreshMenus);
            m_Module.historyChangedEvent.AddListener(RefreshHistory);
        }

        /// <summary>取消 GM 模块数据变化事件。</summary>
        void UnsubscribeModuleEvents()
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            m_Module.outputChangedEvent.RemoveListener(RefreshOutput);
            m_Module.commandsChangedEvent.RemoveListener(RefreshMenus);
            m_Module.presetsChangedEvent.RemoveListener(RefreshMenus);
            m_Module.favoritesChangedEvent.RemoveListener(RefreshMenus);
            m_Module.historyChangedEvent.RemoveListener(RefreshHistory);
        }

        /// <summary>关闭当前面板。</summary>
        void CloseSelfPanel()
        {
            UIModule uiModule = UIModule.S;
            bool hasUIModule = uiModule != null;
            if (!hasUIModule)
            {
                return;
            }

            uiModule.ClosePanel(uiID);
        }
    }
}
