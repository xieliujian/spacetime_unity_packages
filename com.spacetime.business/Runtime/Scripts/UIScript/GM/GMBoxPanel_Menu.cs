using System.Collections.Generic;
using ST.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 面板菜单部分，负责菜单与命令列表的刷新、选择以及收藏星标。
    /// </summary>
    public partial class GMBoxPanel
    {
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
            TMP_Text label = FindCellText(root);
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
            TMP_Text label = FindCellText(root);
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

        /// <summary>关闭收藏菜单遮罩。</summary>
        void CloseFavoriteMenu()
        {
            bool hasOverlay = m_FavoriteMenuDismiss != null;
            if (hasOverlay)
            {
                m_FavoriteMenuDismiss.gameObject.SetActive(false);
            }
        }

        /// <summary>查找列表项中的文本组件。</summary>
        /// <param name="root">列表项根节点。</param>
        /// <returns>文本组件，未找到时返回 null。</returns>
        TMP_Text FindCellText(Transform root)
        {
            Transform textTransform = root.Find("Graphic/BtnNameText");
            bool hasTextTransform = textTransform != null;
            if (hasTextTransform)
            {
                TMP_Text text = textTransform.GetComponent<TMP_Text>();
                bool hasText = text != null;
                if (hasText)
                {
                    return text;
                }
            }

            TMP_Text fallbackText = root.GetComponentInChildren<TMP_Text>(true);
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
