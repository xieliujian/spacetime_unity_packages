using System;
using System.Collections.Generic;
using ST.Core;
using ST.Core.Launch;
using ST.Core.Logging;
using ST.Core.UI;
using UnityEngine;

namespace ST.Business.Login
{
    /// <summary>
    /// 登录模块，持有账号、区服、协议状态与登录面板生命周期。
    /// <para>面板通过 UIModule 从 UI Bundle 加载，实际进入游戏的流程通过 <see cref="SetEnterGameAction"/> 注入。</para>
    /// </summary>
    public partial class LoginModule : ILogicModule
    {
        static LoginModule s_Instance; // 全局单例

        string m_Account; // 当前账号
        string m_VersionText; // 登录界面版本号
        string m_GameTitle; // 游戏标题
        string m_LegalText; // 底部健康游戏提示
        string m_NoticeTitle; // 公告标题
        string m_NoticeContent; // 公告内容
        string m_ProtocolTitle; // 用户协议标题
        string m_ProtocolContent; // 用户协议内容
        string m_PrivacyTitle; // 隐私指引标题
        string m_PrivacyContent; // 隐私指引内容
        string m_ProtocolUrl; // 用户协议外部链接
        string m_PrivacyUrl; // 隐私指引外部链接
        string m_IsbnText; // 出版物号文本

        int m_SelectedServerId; // 当前选择的区服 ID
        bool m_IsAgreeProtocol; // 是否已勾选用户协议
        bool m_IsOpen; // 登录界面是否已打开
        bool m_IsLoggingIn; // 是否正在处理登录
        bool m_IsNeedInputAccount; // 是否允许手动输入账号
        bool m_ShowAdultButton; // 是否显示适龄提示按钮

        UIModule m_UIModule; // 缓存的 UI 模块
        ResourceModule m_ResourceModule; // 缓存的资源模块

        readonly List<LoginServerInfo> m_Servers = new List<LoginServerInfo>(8); // 区服列表
        readonly RunEvent m_ServerChangedEvent = new RunEvent(); // 区服变化事件
        readonly RunEvent m_AccountChangedEvent = new RunEvent(); // 账号变化事件
        readonly RunEvent m_AgreementChangedEvent = new RunEvent(); // 协议变化事件
        readonly RunEvent m_LoginStateChangedEvent = new RunEvent(); // 登录状态变化事件
        readonly RunEvent m_PanelOpenedEvent = new RunEvent(); // 登录界面打开事件
        readonly RunEvent m_PanelClosedEvent = new RunEvent(); // 登录界面关闭事件
        readonly RunEvent m_LoginSucceededEvent = new RunEvent(); // 登录成功事件

        Run m_EnterGameAction; // 项目注入的进入游戏回调
        Run m_RepairAction; // 项目注入的修复回调

        /// <summary>创建模块并登记为全局实例。</summary>
        public LoginModule()
        {
            s_Instance = this;
        }

        /// <summary>登录模块全局实例；未创建时为 null。</summary>
        public static LoginModule S
        {
            get
            {
                return s_Instance;
            }
        }

        /// <summary>登录界面是否已打开。</summary>
        public bool isOpen
        {
            get
            {
                return m_IsOpen;
            }
        }

        /// <summary>是否正在处理登录请求。</summary>
        public bool isLoggingIn
        {
            get
            {
                return m_IsLoggingIn;
            }
        }

        /// <summary>是否已同意用户协议。</summary>
        public bool isAgreeProtocol
        {
            get
            {
                return m_IsAgreeProtocol;
            }
        }

        /// <summary>当前账号。</summary>
        public string account
        {
            get
            {
                return m_Account;
            }
        }

        /// <summary>当前选择的区服 ID。</summary>
        public int selectedServerId
        {
            get
            {
                return m_SelectedServerId;
            }
        }

        /// <summary>当前选择的区服；没有有效区服时为 null。</summary>
        public LoginServerInfo selectedServer
        {
            get
            {
                LoginServerInfo server = FindServer(m_SelectedServerId);
                return server;
            }
        }

        /// <summary>版本号文本。</summary>
        public string versionText
        {
            get
            {
                return m_VersionText;
            }
        }

        /// <summary>游戏标题。</summary>
        public string gameTitle
        {
            get
            {
                return m_GameTitle;
            }
        }

        /// <summary>底部健康游戏提示。</summary>
        public string legalText
        {
            get
            {
                return m_LegalText;
            }
        }

        /// <summary>出版物号文本。</summary>
        public string isbnText
        {
            get
            {
                return m_IsbnText;
            }
        }
        /// <summary>是否允许手动输入账号。</summary>
        public bool isNeedInputAccount
        {
            get
            {
                return m_IsNeedInputAccount;
            }
        }

        /// <summary>是否显示适龄提示按钮。</summary>
        public bool showAdultButton
        {
            get
            {
                return m_ShowAdultButton;
            }
        }

        /// <summary>是否已经注入进入游戏回调。</summary>
        public bool hasEnterGameAction
        {
            get
            {
                bool hasAction = m_EnterGameAction != null;
                return hasAction;
            }
        }

        /// <summary>区服变化事件。</summary>
        public RunEvent serverChangedEvent
        {
            get
            {
                return m_ServerChangedEvent;
            }
        }

        /// <summary>账号变化事件。</summary>
        public RunEvent accountChangedEvent
        {
            get
            {
                return m_AccountChangedEvent;
            }
        }

        /// <summary>协议状态变化事件。</summary>
        public RunEvent agreementChangedEvent
        {
            get
            {
                return m_AgreementChangedEvent;
            }
        }

        /// <summary>登录状态变化事件。</summary>
        public RunEvent loginStateChangedEvent
        {
            get
            {
                return m_LoginStateChangedEvent;
            }
        }

        /// <summary>登录界面打开事件。</summary>
        public RunEvent panelOpenedEvent
        {
            get
            {
                return m_PanelOpenedEvent;
            }
        }

        /// <summary>登录界面关闭事件。</summary>
        public RunEvent panelClosedEvent
        {
            get
            {
                return m_PanelClosedEvent;
            }
        }

        /// <summary>登录成功事件。</summary>
        public RunEvent loginSucceededEvent
        {
            get
            {
                return m_LoginSucceededEvent;
            }
        }

        /// <summary>模块初始化：缓存 UI 与资源模块并读取账号、协议与区服配置。</summary>
        public override void DoInit()
        {
            s_Instance = this;
            m_UIModule = m_Kernel.GetModule<UIModule>();
            m_ResourceModule = m_Kernel.GetModule<ResourceModule>();
            LoadPersistentState();
            LoadServerConfig();
            EnsureSelectedServer();
            BindLaunchModule();
        }

        /// <summary>模块关闭：销毁登录界面并清理全局实例。</summary>
        public override void DoClose()
        {
            UnbindLaunchModule();
            CloseLogin();
            m_Servers.Clear();

            bool isSelf = ReferenceEquals(s_Instance, this);
            if (isSelf)
            {
                s_Instance = null;
            }
        }

        /// <summary>绑定启动模块的打开登录界面事件，让登录流程由登录模块自身驱动。</summary>
        void BindLaunchModule()
        {
            LaunchModule launchModule = LaunchModule.S;
            bool hasLaunchModule = launchModule != null;
            if (!hasLaunchModule)
            {
                STLogger.LogWarning("[Login] 未找到 LaunchModule，启动节点无法触发登录界面。");
                return;
            }

            launchModule.openLoginPanelEvent.AddListener(OnLaunchOpenLoginPanel);
        }

        /// <summary>解除启动模块事件监听，避免模块关闭后残留回调。</summary>
        void UnbindLaunchModule()
        {
            LaunchModule launchModule = LaunchModule.S;
            bool hasLaunchModule = launchModule != null;
            if (!hasLaunchModule)
            {
                return;
            }

            launchModule.openLoginPanelEvent.RemoveListener(OnLaunchOpenLoginPanel);
        }

        /// <summary>响应启动节点的打开登录界面事件。</summary>
        void OnLaunchOpenLoginPanel()
        {
            OpenLogin();
        }

        /// <summary>设置进入游戏回调；回调内完成登录后应调用 <see cref="NotifyLoginResult"/>。</summary>
        /// <param name="action">进入游戏回调。</param>
        public void SetEnterGameAction(Run action)
        {
            m_EnterGameAction = action;
        }

        /// <summary>设置修复回调；未设置时使用清理本地登录缓存的默认实现。</summary>
        /// <param name="action">修复回调。</param>
        public void SetRepairAction(Run action)
        {
            m_RepairAction = action;
        }

        /// <summary>设置游戏标题与底部提示文案。</summary>
        /// <param name="title">游戏标题。</param>
        /// <param name="legal">健康游戏提示，允许为空。</param>
        public void SetTextContent(string title, string legal)
        {
            bool hasTitle = !string.IsNullOrEmpty(title);
            if (hasTitle)
            {
                m_GameTitle = title;
            }

            bool hasLegal = !string.IsNullOrEmpty(legal);
            if (hasLegal)
            {
                m_LegalText = legal;
            }

            LoginFormalPanel loginPanel = FindLoginPanel();
            bool hasPanel = loginPanel != null;
            if (hasPanel)
            {
                loginPanel.RefreshStaticText();
            }
        }

        /// <summary>设置协议与公告文案及外部链接。</summary>
        /// <param name="protocolUrl">用户协议外部链接。</param>
        /// <param name="privacyUrl">隐私指引外部链接。</param>
        /// <param name="isbn">出版物号文本，为空时隐藏。</param>
        public void SetLinkContent(string protocolUrl, string privacyUrl, string isbn)
        {
            m_ProtocolUrl = protocolUrl;
            m_PrivacyUrl = privacyUrl;
            m_IsbnText = isbn;

            LoginFormalPanel loginPanel = FindLoginPanel();
            bool hasPanel = loginPanel != null;
            if (hasPanel)
            {
                loginPanel.RefreshStaticText();
            }
        }

        /// <summary>设置是否允许手动输入账号。</summary>
        /// <param name="isNeedInput">true 时显示账号输入框。</param>
        public void SetNeedInputAccount(bool isNeedInput)
        {
            m_IsNeedInputAccount = isNeedInput;

            LoginFormalPanel loginPanel = FindLoginPanel();
            bool hasPanel = loginPanel != null;
            if (hasPanel)
            {
                loginPanel.RefreshStaticText();
            }
        }

        /// <summary>设置是否显示适龄提示按钮。</summary>
        /// <param name="isShow">是否显示。</param>
        public void SetShowAdultButton(bool isShow)
        {
            m_ShowAdultButton = isShow;

            LoginFormalPanel loginPanel = FindLoginPanel();
            bool hasPanel = loginPanel != null;
            if (hasPanel)
            {
                loginPanel.RefreshStaticText();
            }
        }

        /// <summary>设置版本号文本并刷新已打开的面板。</summary>
        /// <param name="version">版本号文本。</param>
        public void SetVersion(string version)
        {
            m_VersionText = version;
            LoginFormalPanel loginPanel = FindLoginPanel();
            bool hasPanel = loginPanel != null;
            if (hasPanel)
            {
                loginPanel.RefreshVersion();
            }
        }

        /// <summary>设置账号并持久化。</summary>
        /// <param name="value">账号文本。</param>
        public void SetAccount(string value)
        {
            string account = value;
            bool isAccountNull = account == null;
            if (isAccountNull)
            {
                account = string.Empty;
            }

            account = account.Trim();
            bool isSame = string.Equals(m_Account, account, StringComparison.Ordinal);
            if (isSame)
            {
                return;
            }

            m_Account = account;
            PlayerPrefs.SetString(LoginDefine.ACCOUNT_KEY, account);
            PlayerPrefs.Save();
            m_AccountChangedEvent.Invoke();
        }

        /// <summary>设置协议勾选状态并持久化。</summary>
        /// <param name="isAgree">是否同意。</param>
        public void SetAgreement(bool isAgree)
        {
            bool isSame = (m_IsAgreeProtocol == isAgree);
            if (isSame)
            {
                return;
            }

            m_IsAgreeProtocol = isAgree;
            int savedValue = isAgree ? 1 : 0;
            PlayerPrefs.SetInt(LoginDefine.AGREEMENT_KEY, savedValue);
            PlayerPrefs.Save();
            m_AgreementChangedEvent.Invoke();
        }

        /// <summary>选择区服并持久化。</summary>
        /// <param name="serverId">区服 ID。</param>
        public void SelectServer(int serverId)
        {
            LoginServerInfo server = FindServer(serverId);
            bool hasServer = server != null;
            if (!hasServer)
            {
                ShowToast("区服不存在");
                return;
            }

            bool isSame = (m_SelectedServerId == serverId);
            if (isSame)
            {
                return;
            }

            m_SelectedServerId = serverId;
            PlayerPrefs.SetInt(LoginDefine.SERVER_ID_KEY, serverId);
            PlayerPrefs.Save();
            m_ServerChangedEvent.Invoke();
        }

        /// <summary>把当前区服列表填充到调用方容器，避免每次查询创建新列表。</summary>
        /// <param name="result">接收区服列表的容器。</param>
        public void GetServers(List<LoginServerInfo> result)
        {
            bool isResultNull = result == null;
            if (isResultNull)
            {
                return;
            }

            result.Clear();
            for (int i = 0; i < m_Servers.Count; ++i)
            {
                LoginServerInfo server = m_Servers[i];
                result.Add(server);
            }
        }

        /// <summary>尝试开始登录，返回失败原因供界面提示。</summary>
        /// <returns>登录处理结果。</returns>
        public LoginEnterResult TryEnterGame()
        {
            bool isLogging = m_IsLoggingIn;
            if (isLogging)
            {
                return LoginEnterResult.AlreadyRunning;
            }

            LoginServerInfo server = this.selectedServer;
            bool hasServer = server != null;
            if (!hasServer)
            {
                return LoginEnterResult.NoServer;
            }

            bool isAgree = m_IsAgreeProtocol;
            if (!isAgree)
            {
                return LoginEnterResult.AgreementRequired;
            }

            bool isAccountEmpty = string.IsNullOrEmpty(m_Account);
            bool isNeedInput = m_IsNeedInputAccount;
            if (isNeedInput && isAccountEmpty)
            {
                return LoginEnterResult.AccountRequired;
            }

            m_IsLoggingIn = true;
            m_LoginStateChangedEvent.Invoke();

            Run action = m_EnterGameAction;
            bool hasAction = action != null;
            if (hasAction)
            {
                action();
            }

            return LoginEnterResult.Started;
        }

        /// <summary>由项目或演示流程回写登录结果。</summary>
        /// <param name="isSuccess">是否成功。</param>
        /// <param name="message">结果提示。</param>
        public void NotifyLoginResult(bool isSuccess, string message)
        {
            m_IsLoggingIn = false;
            m_LoginStateChangedEvent.Invoke();

            string tip = message;
            bool isTipEmpty = string.IsNullOrEmpty(tip);
            if (isTipEmpty)
            {
                tip = isSuccess ? "登录成功" : "登录失败";
            }

            ShowToast(tip);
            STLogger.LogInfoF("[Login] 登录结果：{0}，{1}", isSuccess, tip);

            if (isSuccess)
            {
                m_LoginSucceededEvent.Invoke();
            }
        }

        /// <summary>由登录面板在 OnOpen 中回调，记录界面已打开并派发事件。</summary>
        public void NotifyLoginPanelOpened()
        {
            bool isOpen = m_IsOpen;
            if (isOpen)
            {
                return;
            }

            m_IsOpen = true;
            m_PanelOpenedEvent.Invoke();

            LaunchModule launchModule = LaunchModule.S;
            bool hasLaunchModule = launchModule != null;
            if (hasLaunchModule)
            {
                launchModule.NotifyLoginPanelOpened();
            }

            STLogger.LogInfoF("[Login] 登录界面已打开，账号={0}，区服={1}", m_Account, m_SelectedServerId);
        }

        /// <summary>由登录面板在 OnClose 中回调，记录界面已关闭并派发事件。</summary>
        public void NotifyLoginPanelClosed()
        {
            bool isOpen = m_IsOpen;
            if (!isOpen)
            {
                return;
            }

            m_IsOpen = false;
            m_PanelClosedEvent.Invoke();
            STLogger.LogInfo("[Login] 登录界面已关闭");
        }

        /// <summary>查找当前运行中的登录面板。</summary>
        /// <returns>登录面板；未打开或仍在加载时为 null。</returns>
        LoginFormalPanel FindLoginPanel()
        {
            bool hasUIModule = m_UIModule != null;
            LoginFormalPanel panel = null;
            if (hasUIModule)
            {
                panel = m_UIModule.FindPanel<LoginFormalPanel>();
            }

            return panel;
        }
        /// <summary>把当前账号复制到系统剪贴板。</summary>
        public void CopyAccount()
        {
            string account = m_Account;
            bool isAccountEmpty = string.IsNullOrEmpty(account);
            if (isAccountEmpty)
            {
                ShowToast("当前没有可复制的账号");
                return;
            }

            GUIUtility.systemCopyBuffer = account;
            ShowToast("账号已复制");
        }

        /// <summary>执行修复流程；未注入回调时清理登录缓存。</summary>
        public void RequestRepair()
        {
            Run action = m_RepairAction;
            bool hasAction = action != null;
            if (hasAction)
            {
                action();
                return;
            }

            m_Account = string.Empty;
            m_SelectedServerId = 0;
            PlayerPrefs.DeleteKey(LoginDefine.ACCOUNT_KEY);
            PlayerPrefs.DeleteKey(LoginDefine.SERVER_ID_KEY);
            PlayerPrefs.Save();
            EnsureSelectedServer();

            m_AccountChangedEvent.Invoke();
            m_ServerChangedEvent.Invoke();
            ShowToast("已清理本地登录缓存");
        }

        /// <summary>打开公告弹窗。</summary>
        public void OpenNotice()
        {
            LoginFormalPanel loginPanel = FindLoginPanel();
            bool hasPanel = loginPanel != null;
            if (!hasPanel)
            {
                return;
            }

            loginPanel.ShowNotice(m_NoticeTitle, m_NoticeContent);
        }

        /// <summary>打开用户协议或隐私指引。</summary>
        /// <param name="isPrivacy">true 打开隐私指引，false 打开用户协议。</param>
        public void OpenProtocol(bool isPrivacy)
        {
            LoginFormalPanel loginPanel = FindLoginPanel();
            bool hasPanel = loginPanel != null;
            if (!hasPanel)
            {
                return;
            }

            string title = isPrivacy ? m_PrivacyTitle : m_ProtocolTitle;
            string content = isPrivacy ? m_PrivacyContent : m_ProtocolContent;
            string url = isPrivacy ? m_PrivacyUrl : m_ProtocolUrl;
            loginPanel.ShowProtocol(title, content, url);
        }

        /// <summary>在登录面板顶部显示浮动提示。</summary>
        /// <param name="message">提示文本。</param>
        public void ShowToast(string message)
        {
            bool isMessageEmpty = string.IsNullOrEmpty(message);
            if (isMessageEmpty)
            {
                return;
            }

            LoginFormalPanel loginPanel = FindLoginPanel();
            bool hasPanel = loginPanel != null;
            if (hasPanel)
            {
                loginPanel.ShowToast(message);
                return;
            }

            STLogger.LogInfoF("[Login] {0}", message);
        }

        /// <summary>查找区服。</summary>
        /// <param name="serverId">区服 ID。</param>
        /// <returns>匹配的区服；不存在时为 null。</returns>
        LoginServerInfo FindServer(int serverId)
        {
            for (int i = 0; i < m_Servers.Count; ++i)
            {
                LoginServerInfo server = m_Servers[i];
                bool isMatch = (server.id == serverId);
                if (isMatch)
                {
                    return server;
                }
            }

            return null;
        }
    }
}
