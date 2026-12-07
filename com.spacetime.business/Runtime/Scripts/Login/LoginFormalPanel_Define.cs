using System.Collections;
using System.Collections.Generic;
using ST.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Business.Login
{
    /// <summary>登录表单成员定义部分，集中存放界面引用、协程与临时数据。</summary>
    public partial class LoginFormalPanel : AbstractPanel
    {
        LoginModule m_Module; // 登录模块

        [SerializeField]
        Font m_Font; // 登录界面字体

        [SerializeField]
        Sprite m_Logo; // 游戏 Logo

        [SerializeField]
        Sprite m_PillSprite; // 深色胶囊背景

        [SerializeField]
        Sprite m_FunctionButtonSprite; // 功能按钮圆形底

        [SerializeField]
        Sprite m_AnnouncementIcon; // 公告图标

        [SerializeField]
        Sprite m_AccountIcon; // 账号图标

        [SerializeField]
        Sprite m_RepairIcon; // 修复图标

        [SerializeField]
        Sprite m_SwapIcon; // 区服切换图标

        [SerializeField]
        Sprite m_StatusGreen; // 流畅状态图标

        [SerializeField]
        Sprite m_StatusYellow; // 繁忙状态图标

        [SerializeField]
        Sprite m_StatusGrey; // 维护状态图标

        [SerializeField]
        Sprite m_StatusRed; // 爆满状态图标

        [SerializeField]
        Sprite m_CheckboxBackground; // 协议勾选框底

        [SerializeField]
        Sprite m_Checkmark; // 协议勾选标记

        [SerializeField]
        CanvasGroup m_CanvasGroup; // 面板根透明度
        [SerializeField]
        CanvasGroup m_ContentCanvasGroup; // 登录主内容透明度
        [SerializeField]
        TextMeshProUGUI m_TitleText; // 游戏标题
        [SerializeField]
        TextMeshProUGUI m_SubtitleText; // 标题副文本
        [SerializeField]
        TMP_InputField m_AccountInput; // 账号输入框
        [SerializeField]
        Image m_AccountBackground; // 账号输入框背景
        [SerializeField]
        Button m_ServerButton; // 区服选择按钮
        [SerializeField]
        Image m_ServerStateIcon; // 区服状态点
        [SerializeField]
        TextMeshProUGUI m_ServerNameText; // 区服名称
        [SerializeField]
        TextMeshProUGUI m_ServerStateText; // 区服状态文本
        [SerializeField]
        Button m_EnterButton; // 开始游戏按钮
        [SerializeField]
        TextMeshProUGUI m_EnterButtonText; // 开始游戏按钮文本
        [SerializeField]
        CanvasGroup m_EnterCanvasGroup; // 开始游戏按钮透明度
        [SerializeField]
        Toggle m_AgreementToggle; // 用户协议勾选
        [SerializeField]
        Button m_ProtocolButton; // 用户协议链接
        [SerializeField]
        Button m_PrivacyButton; // 隐私指引链接
        [SerializeField]
        Button m_NoticeButton; // 公告按钮
        [SerializeField]
        Button m_AccountButton; // 账号按钮
        [SerializeField]
        Button m_RepairButton; // 修复按钮
        [SerializeField]
        Button m_AdultButton; // 适龄提示按钮
        [SerializeField]
        TextMeshProUGUI m_VersionText; // 版本号
        [SerializeField]
        TextMeshProUGUI m_LegalText; // 底部健康游戏提示
        [SerializeField]
        TextMeshProUGUI m_IsbnText; // 出版物号
        [SerializeField]
        RectTransform m_ToastRoot; // 浮动提示根节点
        [SerializeField]
        TextMeshProUGUI m_ToastText; // 浮动提示文本
        [SerializeField]
        CanvasGroup m_ToastCanvasGroup; // 浮动提示透明度
        [SerializeField]
        LoginModalView m_Modal; // 通用弹窗

        readonly List<LoginServerInfo> m_TempServers = new List<LoginServerInfo>(8); // 刷新区服时的临时列表

        Coroutine m_ToastRoutine; // 浮动提示协程
        Coroutine m_PreviewRoutine; // 演示登录协程
        Coroutine m_FadeRoutine; // 淡入协程
        bool m_IsSubscribed; // 是否已订阅模块事件
        bool m_IsClosed; // 面板是否已关闭
    }
}