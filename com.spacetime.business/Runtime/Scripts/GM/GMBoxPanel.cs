using System;
using System.Collections.Generic;
using ST.Core;
using ST.Core.Logging;
using ST.Core.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 面板，绑定参考工程 GMBoxPanel 预制体的层级与字段，提供菜单、命令、收藏、历史和输出能力。
    /// </summary>
    public class GMBoxPanel : AbstractPanel
    {
        /// <summary>命令输入框。</summary>
        [SerializeField] InputField m_Input;

        /// <summary>发送按钮。</summary>
        [SerializeField] Button m_SendButton;

        /// <summary>关闭按钮。</summary>
        [SerializeField] Button m_CloseButton;

        /// <summary>退出按钮。</summary>
        [SerializeField] Button m_ExitButton;

        /// <summary>命令地址按钮。</summary>
        [SerializeField] Button m_CommandLinkButton;

        /// <summary>面板主体节点。</summary>
        [SerializeField] RectTransform m_RootTrans;

        /// <summary>说明与输出文本。</summary>
        [SerializeField] Text m_InfoText;

        /// <summary>历史记录按钮。</summary>
        [SerializeField] Button m_HistoryButton;

        /// <summary>历史记录遮罩按钮。</summary>
        [SerializeField] Button m_HistoryDismissButton;

        /// <summary>历史记录列表。</summary>
        [SerializeField] ScrollView m_HistoryList;

        /// <summary>收藏按钮。</summary>
        [SerializeField] Button m_FavoritesButton;

        /// <summary>收藏菜单遮罩。</summary>
        [SerializeField] Button m_FavoriteMenuDismiss;

        /// <summary>收藏菜单操作按钮。</summary>
        [SerializeField] Button m_FavoriteMenuAction;

        /// <summary>收藏菜单文本。</summary>
        [SerializeField] Text m_FavoriteMenuLabel;

        /// <summary>收藏为空提示节点。</summary>
        [SerializeField] GameObject m_FavoritesEmptyTip;

        /// <summary>菜单列表。</summary>
        [SerializeField] ScrollView m_BtnViewList;

        /// <summary>客户端命令按钮。</summary>
        [SerializeField] Button m_ClientGMCmdListBtn;

        /// <summary>命令列表。</summary>
        [SerializeField] ScrollView m_GUIBtnViewList;

        /// <summary>发送后关闭开关。</summary>
        [SerializeField] Toggle m_SendAndCloseToggle;

        /// <summary>客户端命令视图开关。</summary>
        [SerializeField] Toggle m_ClientToggleBox;

        /// <summary>点击后立即执行开关。</summary>
        [SerializeField] Toggle m_CarryToggle;

        /// <summary>发送到机器人开关。</summary>
        [SerializeField] Toggle m_SendToRobotToggle;

        /// <summary>背景透明度滑条。</summary>
        [SerializeField] Slider m_AlpheSlider;

        /// <summary>面板背景图。</summary>
        [SerializeField] Image m_DialogBg;

        /// <summary>角色浏览按钮。</summary>
        [SerializeField] Button m_CharacterExplorerButton;

        /// <summary>GM 模块实例。</summary>
        GMModule m_Module;

        /// <summary>菜单数据缓存。</summary>
        readonly List<GMMenuInfo> m_MenuList = new List<GMMenuInfo>(CommonDefine.s_ListConst_16);

        /// <summary>命令数据缓存。</summary>
        readonly List<GMCommandInfo> m_CommandList = new List<GMCommandInfo>(CommonDefine.s_ListConst_64);

        /// <summary>当前选中的菜单 ID。</summary>
        int m_SelectedMenuID = GMDefine.MENU_ALL;

        /// <summary>当前选中命令的说明。</summary>
        string m_SelectedDescription = string.Empty;

        /// <summary>历史浏览游标。</summary>
        int m_HistoryCursor;

        /// <summary>命令列表右键收藏回调。</summary>
        Run<string, PointerEventData> m_CommandRightClickAction;

        /// <summary>面板在同层内的排序索引。</summary>
        public override int sortIndex
        {
            get
            {
                return GMDefine.PANEL_SORT_INDEX;
            }
        }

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

        /// <summary>刷新菜单列表与命令列表。</summary>
        void RefreshMenus()
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            m_Module.GetMenuList(m_MenuList);
            int selectedIndex = FindMenuIndex(m_SelectedMenuID);
            bool isFavoriteSelection = m_SelectedMenuID == GMDefine.MENU_FAVORITES;
            bool isSelectionValid = selectedIndex >= 0 || isFavoriteSelection;
            if (!isSelectionValid)
            {
                m_SelectedMenuID = GMDefine.MENU_ALL;
                selectedIndex = FindMenuIndex(m_SelectedMenuID);
            }

            if (m_BtnViewList != null)
            {
                m_BtnViewList.onCellUpdate = OnMenuCellUpdate;
                m_BtnViewList.Refresh(m_MenuList.Count, true);
                m_BtnViewList.selectIndex = selectedIndex;
            }

            if (m_FavoriteMenuLabel != null)
            {
                int favoriteCount = m_Module != null ? m_Module.favoriteCount : 0;
                m_FavoriteMenuLabel.text = string.Format("收藏 ({0})", favoriteCount);
            }

            RefreshCommands();
        }

        /// <summary>查找菜单索引。</summary>
        /// <param name="menuID">菜单 ID。</param>
        /// <returns>菜单索引，未找到时返回 -1。</returns>
        int FindMenuIndex(int menuID)
        {
            int index = -1;
            for (int i = 0; i < m_MenuList.Count; i++)
            {
                bool isMatched = m_MenuList[i].menuID == menuID;
                if (isMatched)
                {
                    index = i;
                    break;
                }
            }

            return index;
        }

        /// <summary>刷新当前菜单下的命令列表。</summary>
        void RefreshCommands()
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            m_Module.GetMenuCommands(m_SelectedMenuID, m_CommandList);

            if (m_GUIBtnViewList != null)
            {
                m_GUIBtnViewList.onCellUpdate = OnCommandCellUpdate;
                m_GUIBtnViewList.Refresh(m_CommandList.Count, true);
                m_GUIBtnViewList.selectIndex = -1;
            }

            bool isFavoritesMenu = m_SelectedMenuID == GMDefine.MENU_FAVORITES;
            bool isFavoritesEmpty = isFavoritesMenu && m_CommandList.Count == 0;
            if (m_FavoritesEmptyTip != null)
            {
                m_FavoritesEmptyTip.SetActive(isFavoritesEmpty);
            }

            m_SelectedDescription = string.Empty;
            RefreshInfoText();
        }

        /// <summary>刷新菜单列表项。</summary>
        /// <param name="root">列表项根节点。</param>
        /// <param name="index">列表项索引。</param>
        void OnMenuCellUpdate(Transform root, int index)
        {
            bool isIndexInvalid = index < 0 || index >= m_MenuList.Count;
            if (isIndexInvalid)
            {
                return;
            }

            GMMenuInfo menu = m_MenuList[index];
            Text label = FindCellText(root);
            if (label != null)
            {
                label.text = string.Format("{0} ({1})", menu.menuName, menu.commandCount);
            }

            bool isSelected = menu.menuID == m_SelectedMenuID;
            SetSelectVisible(root, isSelected);

            Button button = FindCellButton(root);
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => SelectMenu(menu.menuID));
            }
        }

        /// <summary>刷新命令列表项。</summary>
        /// <param name="root">列表项根节点。</param>
        /// <param name="index">列表项索引。</param>
        void OnCommandCellUpdate(Transform root, int index)
        {
            bool isIndexInvalid = index < 0 || index >= m_CommandList.Count;
            if (isIndexInvalid)
            {
                return;
            }

            GMCommandInfo info = m_CommandList[index];
            Text label = FindCellText(root);
            if (label != null)
            {
                string displayName = string.IsNullOrEmpty(info.buttonName) ? info.command : info.buttonName;
                label.text = displayName;
            }

            bool isSelected = m_GUIBtnViewList != null && index == m_GUIBtnViewList.selectIndex;
            SetSelectVisible(root, isSelected);

            GMCommandContextTarget target = root.GetComponent<GMCommandContextTarget>();
            if (target != null)
            {
                target.Bind(info.command, m_CommandRightClickAction);
                bool isFavorite = m_Module != null && m_Module.IsFavorite(info.command);
                target.SetFavorite(isFavorite);
            }

            Button button = FindCellButton(root);
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => SelectCommand(index));
            }
        }

        /// <summary>刷新历史列表项。</summary>
        /// <param name="root">列表项根节点。</param>
        /// <param name="index">列表项索引，0 表示最新记录。</param>
        void OnHistoryCellUpdate(Transform root, int index)
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            int historyIndex = m_Module.historyCount - 1 - index;
            string command = m_Module.GetHistoryItem(historyIndex);
            Text label = FindCellText(root);
            if (label != null)
            {
                string displayName = m_Module.GetCommandDisplayName(command);
                label.text = string.IsNullOrEmpty(displayName) ? command : displayName;
            }

            SetSelectVisible(root, false);

            GMCommandContextTarget target = root.GetComponent<GMCommandContextTarget>();
            if (target != null)
            {
                target.Bind(command, m_CommandRightClickAction);
                target.SetFavorite(m_Module.IsFavorite(command));
            }

            Button button = FindCellButton(root);
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => SelectHistoryCommand(command));
            }
        }

        /// <summary>切换当前菜单。</summary>
        /// <param name="menuID">菜单 ID。</param>
        void SelectMenu(int menuID)
        {
            m_SelectedMenuID = menuID;
            int index = FindMenuIndex(menuID);
            if (m_BtnViewList != null && index >= 0)
            {
                m_BtnViewList.selectIndex = index;
            }

            if (m_ClientToggleBox != null)
            {
                bool isClientMenu = menuID == GMDefine.MENU_CLIENT;
                m_ClientToggleBox.SetIsOnWithoutNotify(isClientMenu);
            }

            RefreshCommands();
        }

        /// <summary>切换到收藏菜单。</summary>
        void SelectFavoritesMenu()
        {
            SelectMenu(GMDefine.MENU_FAVORITES);
        }

        /// <summary>切换到客户端命令菜单。</summary>
        void SelectClientMenu()
        {
            SelectMenu(GMDefine.MENU_CLIENT);
        }

        /// <summary>选中命令，把命令文本填入输入框。</summary>
        /// <param name="index">命令列表索引。</param>
        void SelectCommand(int index)
        {
            bool isIndexInvalid = index < 0 || index >= m_CommandList.Count;
            if (isIndexInvalid)
            {
                return;
            }

            GMCommandInfo info = m_CommandList[index];
            m_SelectedDescription = info.description;
            SetInputText(info.command);

            if (m_GUIBtnViewList != null)
            {
                m_GUIBtnViewList.selectIndex = index;
            }

            RefreshInfoText();

            bool isCarry = m_CarryToggle != null && m_CarryToggle.isOn;
            if (isCarry)
            {
                ExecuteCurrentInput();
            }
        }

        /// <summary>选中历史命令。</summary>
        /// <param name="command">历史命令文本。</param>
        void SelectHistoryCommand(string command)
        {
            m_SelectedDescription = m_Module == null ? string.Empty : m_Module.GetCommandDescription(command);
            SetInputText(command);
            RefreshInfoText();
            CloseHistory();
        }

        /// <summary>右键命令，切换收藏状态并刷新星标。</summary>
        /// <param name="command">命令文本。</param>
        /// <param name="eventData">指针事件数据。</param>
        void OnCommandRightClick(string command, PointerEventData eventData)
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            m_Module.ToggleFavorite(command);
            RefreshFavoriteStars();
        }

        /// <summary>刷新当前命令列表中所有列表项的收藏星标。</summary>
        void RefreshFavoriteStars()
        {
            bool hasModule = m_Module != null;
            bool hasList = m_GUIBtnViewList != null;
            if (!hasModule || !hasList)
            {
                return;
            }

            List<GameObject> cells = m_GUIBtnViewList.GetAllCell();
            for (int i = 0; i < cells.Count; i++)
            {
                GameObject cell = cells[i];
                bool isCellActive = cell != null && cell.activeSelf;
                if (!isCellActive)
                {
                    continue;
                }

                GMCommandContextTarget target = cell.GetComponent<GMCommandContextTarget>();
                bool hasTarget = target != null;
                if (hasTarget)
                {
                    bool isFavorite = m_Module.IsFavorite(target.command);
                    target.SetFavorite(isFavorite);
                }
            }
        }

        /// <summary>发送按钮点击，执行输入框中的命令。</summary>
        void OnClickSend()
        {
            ExecuteCurrentInput();
        }

        /// <summary>输入框提交，执行当前命令。</summary>
        /// <param name="text">输入文本。</param>
        void OnInputSubmitted(string text)
        {
            ExecuteCurrentInput();
        }

        /// <summary>执行输入框中的命令。</summary>
        void ExecuteCurrentInput()
        {
            bool hasModule = m_Module != null;
            bool hasInput = m_Input != null;
            if (!hasModule || !hasInput)
            {
                return;
            }

            string inputText = m_Input.text;
            string normalized = inputText;
            bool isNull = normalized == null;
            if (isNull)
            {
                normalized = string.Empty;
            }

            normalized = normalized.Replace('\u00A0', ' ');
            normalized = normalized.Trim();
            bool isEmpty = normalized.Length == 0;
            if (isEmpty)
            {
                m_Module.AddOutput("[提示] 请输入 GM 命令。");
                return;
            }

            m_Module.ExecuteCommand(normalized);
            m_HistoryCursor = m_Module.historyCount;

            bool isSendAndClose = m_SendAndCloseToggle != null && m_SendAndCloseToggle.isOn;
            if (isSendAndClose)
            {
                CloseSelfPanel();
            }
        }

        /// <summary>设置输入框文本并移动光标到末尾。</summary>
        /// <param name="command">命令文本。</param>
        void SetInputText(string command)
        {
            bool hasInput = m_Input != null;
            if (!hasInput)
            {
                return;
            }

            m_Input.text = command;
            m_Input.ActivateInputField();
            m_Input.MoveTextEnd(false);
        }

        /// <summary>刷新说明与输出文本。</summary>
        void RefreshOutput()
        {
            RefreshInfoText();
        }

        /// <summary>组合命令说明与模块输出并写入文本组件。</summary>
        void RefreshInfoText()
        {
            bool hasInfoText = m_InfoText != null;
            if (!hasInfoText)
            {
                return;
            }

            string output = m_Module == null ? string.Empty : m_Module.outputText;
            bool hasDescription = m_SelectedDescription.Length > 0;
            if (hasDescription)
            {
                m_InfoText.text = string.Format("【{0}】\n{1}", m_SelectedDescription, output);
                return;
            }

            bool hasOutput = output.Length > 0;
            m_InfoText.text = hasOutput ? output : string.Empty;
        }

        /// <summary>打开历史记录遮罩并刷新列表。</summary>
        void OpenHistory()
        {
            bool hasOverlay = m_HistoryDismissButton != null;
            if (hasOverlay)
            {
                m_HistoryDismissButton.gameObject.SetActive(true);
            }

            RefreshHistory();
        }

        /// <summary>关闭历史记录遮罩。</summary>
        void CloseHistory()
        {
            bool hasOverlay = m_HistoryDismissButton != null;
            if (hasOverlay)
            {
                m_HistoryDismissButton.gameObject.SetActive(false);
            }
        }

        /// <summary>刷新历史记录列表。</summary>
        void RefreshHistory()
        {
            bool hasModule = m_Module != null;
            bool hasList = m_HistoryList != null;
            if (!hasModule || !hasList)
            {
                return;
            }

            m_HistoryList.onCellUpdate = OnHistoryCellUpdate;
            m_HistoryList.Refresh(m_Module.historyCount, false);
            m_HistoryList.selectIndex = -1;
        }

        /// <summary>关闭收藏菜单遮罩。</summary>
        void CloseFavoriteMenu()
        {
            bool hasOverlay = m_FavoriteMenuDismiss != null;
            if (hasOverlay)
            {
                m_FavoriteMenuDismiss.gameObject.SetActive(false);
            }
        }

        /// <summary>按方向浏览历史命令。</summary>
        /// <param name="direction">-1 更早，1 更新。</param>
        void NavigateHistory(int direction)
        {
            bool hasModule = m_Module != null;
            bool hasInput = m_Input != null;
            if (!hasModule || !hasInput)
            {
                return;
            }

            int count = m_Module.historyCount;
            bool isEmpty = count == 0;
            if (isEmpty)
            {
                return;
            }

            int nextCursor = m_HistoryCursor + direction;
            m_HistoryCursor = Mathf.Clamp(nextCursor, 0, count);

            bool isAtEnd = m_HistoryCursor >= count;
            if (isAtEnd)
            {
                m_Input.text = string.Empty;
                return;
            }

            string command = m_Module.GetHistoryItem(m_HistoryCursor);
            m_Input.text = command;
            m_Input.MoveTextEnd(false);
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

        /// <summary>查找列表项中的文本组件。</summary>
        /// <param name="root">列表项根节点。</param>
        /// <returns>文本组件，未找到时返回 null。</returns>
        Text FindCellText(Transform root)
        {
            Transform textTransform = root.Find("Graphic/BtnNameText");
            bool hasTextTransform = textTransform != null;
            if (hasTextTransform)
            {
                Text text = textTransform.GetComponent<Text>();
                bool hasText = text != null;
                if (hasText)
                {
                    return text;
                }
            }

            Text fallbackText = root.GetComponentInChildren<Text>(true);
            return fallbackText;
        }

        /// <summary>查找列表项中的按钮。</summary>
        /// <param name="root">列表项根节点。</param>
        /// <returns>按钮组件，未找到时返回 null。</returns>
        Button FindCellButton(Transform root)
        {
            Button button = root.GetComponent<Button>();
            bool hasButton = button != null;
            if (hasButton)
            {
                return button;
            }

            Button fallbackButton = root.GetComponentInChildren<Button>(true);
            return fallbackButton;
        }

        /// <summary>设置列表项选中标记的显示状态。</summary>
        /// <param name="root">列表项根节点。</param>
        /// <param name="isSelected">是否选中。</param>
        void SetSelectVisible(Transform root, bool isSelected)
        {
            Transform selectTransform = root.Find("Graphic/select");
            bool hasSelect = selectTransform != null;
            if (hasSelect)
            {
                selectTransform.gameObject.SetActive(isSelected);
            }
        }
    }
}