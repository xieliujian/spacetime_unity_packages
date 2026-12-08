using System.Collections.Generic;
using ST.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 面板成员定义部分，集中存放预制体控件引用、列表缓存与面板交互状态。
    /// </summary>
    public partial class GMBoxPanel
    {
        /// <summary>命令输入框。</summary>
        [SerializeField] TMP_InputField m_Input;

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
        [SerializeField] TMP_Text m_InfoText;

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
        [SerializeField] TMP_Text m_FavoriteMenuLabel;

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
    }
}
