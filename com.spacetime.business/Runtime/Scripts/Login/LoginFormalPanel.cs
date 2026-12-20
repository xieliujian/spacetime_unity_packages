using System.Collections;
using ST.Core.Logging;
using ST.Core.Launch;
using ST.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Business.Login
{
    /// <summary>
    /// 登录表单面板，对应参考工程 LoginFormalPanel。
    /// <para>负责账号、区服、开始游戏、协议勾选、公告/账号/修复入口与弹窗交互。</para>
    /// </summary>
    public partial class LoginFormalPanel : AbstractPanel
    {
        /// <summary>面板创建时读取登录模块并构建全部界面控件。</summary>
        protected override void OnCreate()
        {
            m_Module = LoginModule.S;
            LoginUIUtility.SetFont(m_Font);
            BuildUI();
        }

        /// <summary>面板打开时订阅模块事件并刷新界面。</summary>
        /// <param name="args">打开参数。</param>
        protected override void OnOpen(object[] args)
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                STLogger.LogError("[Login] LoginFormalPanel 打开失败：LoginModule 尚未创建。");
                return;
            }

            m_IsClosed = false;
            SubscribeEvents();
            RefreshAll();
            StartFadeIn();
            m_Module.NotifyLoginPanelOpened();
        }

        /// <summary>面板关闭时取消事件订阅并停止协程。</summary>
        protected override void OnClose()
        {
            if (m_IsClosed)
            {
                return;
            }

            m_IsClosed = true;
            UnsubscribeEvents();
            StopAllCoroutines();
            m_ToastRoutine = null;
            m_PreviewRoutine = null;
            m_FadeRoutine = null;

            bool hasModal = m_Modal != null;
            if (hasModal)
            {
                m_Modal.Hide();
            }

            bool hasModule = m_Module != null;
            if (hasModule)
            {
                m_Module.NotifyLoginPanelClosed();
            }
        }

        /// <summary>面板销毁时确保事件已经取消订阅。</summary>
        protected override void OnDispose()
        {
            UnsubscribeEvents();
        }

        /// <summary>刷新标题、版本、协议、区服与登录按钮状态。</summary>
        public void RefreshAll()
        {
            RefreshStaticText();
            RefreshAccount();
            RefreshServer();
            RefreshAgreement();
            RefreshLoginState();
        }

        /// <summary>刷新标题、底部提示、版本与出版物号。</summary>
        public void RefreshStaticText()
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            m_TitleText.text = m_Module.gameTitle;
            m_LegalText.text = m_Module.legalText;
            RefreshVersion();

            string isbn = m_Module.isbnText;
            bool hasIsbn = !string.IsNullOrEmpty(isbn);
            m_IsbnText.text = isbn;
            m_IsbnText.gameObject.SetActive(hasIsbn);

            bool showAdult = m_Module.showAdultButton;
            m_AdultButton.gameObject.SetActive(showAdult);

            bool needInput = m_Module.isNeedInputAccount;
            m_AccountInput.interactable = needInput;
            Color accountColor = Color.white;
            if (!needInput)
            {
                accountColor = new Color(1f, 1f, 1f, 0.55f);
            }

            m_AccountBackground.color = accountColor;
        }

        /// <summary>刷新版本号文本。</summary>
        public void RefreshVersion()
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            TextMeshProUGUI versionText = m_VersionText;
            bool hasVersionText = versionText != null;
            if (!hasVersionText)
            {
                return;
            }

            // 静态预制体曾把版本文本保存为隐藏，登录打开时显式恢复，确保始终显示。
            versionText.gameObject.SetActive(true);
            versionText.text = BuildDisplayVersionText();
        }

        /// <summary>在客户端版本后附加当前生效的资源版本，登录完成更新后可立即显示新版本。</summary>
        /// <returns>登录界面左下角显示的版本文本。</returns>
        string BuildDisplayVersionText()
        {
            string versionText = m_Module.versionText;
            LaunchModule launchModule = LaunchModule.S;
            bool hasLaunchModule = launchModule != null;
            bool isHotUpdateEnabled = hasLaunchModule && launchModule.isResourceHotUpdateEnabled;
            if (!isHotUpdateEnabled)
            {
                return versionText;
            }

            int activeVersion = launchModule.resourceUpdateSnapshot.activeVersion;
            bool hasResourceVersion = activeVersion > 0;
            if (hasResourceVersion)
            {
                versionText = string.Format("{0}  r{1}", versionText, activeVersion);
            }

            return versionText;
        }

        /// <summary>在顶部显示浮动提示。</summary>
        /// <param name="message">提示文本。</param>
        public void ShowToast(string message)
        {
            bool isMessageEmpty = string.IsNullOrEmpty(message);
            bool hasToast = m_ToastRoot != null;
            if (isMessageEmpty || !hasToast)
            {
                return;
            }

            m_ToastText.text = message;
            m_ToastRoot.gameObject.SetActive(true);
            m_ToastRoot.SetAsLastSibling();
            m_ToastCanvasGroup.alpha = 1f;

            bool isRunning = m_ToastRoutine != null;
            if (isRunning)
            {
                StopCoroutine(m_ToastRoutine);
            }

            m_ToastRoutine = StartCoroutine(PlayToast());
        }

        /// <summary>显示公告弹窗。</summary>
        /// <param name="title">公告标题。</param>
        /// <param name="content">公告内容。</param>
        public void ShowNotice(string title, string content)
        {
            bool hasModal = m_Modal != null;
            if (!hasModal)
            {
                return;
            }

            m_Modal.ShowMessage(title, content);
        }

        /// <summary>显示协议或隐私指引弹窗。</summary>
        /// <param name="title">标题。</param>
        /// <param name="content">内容。</param>
        /// <param name="url">外部链接，允许为空。</param>
        public void ShowProtocol(string title, string content, string url)
        {
            bool hasModal = m_Modal != null;
            if (!hasModal)
            {
                return;
            }

            string showContent = content;
            bool isContentEmpty = string.IsNullOrEmpty(showContent);
            bool hasUrl = !string.IsNullOrEmpty(url);
            if (isContentEmpty && hasUrl)
            {
                showContent = "点击下方按钮查看完整内容。";
            }

            m_Modal.ShowProtocol(title, showContent, url);
        }

        /// <summary>打开展示区服列表的弹窗。</summary>
        public void ShowServerSelect()
        {
            bool hasModal = m_Modal != null;
            if (!hasModal)
            {
                return;
            }

            m_Modal.ShowServerList("选择服务器");
        }

        /// <summary>订阅登录模块事件。</summary>
        void SubscribeEvents()
        {
            bool hasModule = m_Module != null;
            bool isSubscribed = m_IsSubscribed;
            if (!hasModule || isSubscribed)
            {
                return;
            }

            m_Module.serverChangedEvent.AddListener(OnServerChanged);
            m_Module.accountChangedEvent.AddListener(OnAccountChanged);
            m_Module.agreementChangedEvent.AddListener(OnAgreementChanged);
            m_Module.loginStateChangedEvent.AddListener(RefreshLoginState);
            m_IsSubscribed = true;
        }

        /// <summary>取消登录模块事件订阅。</summary>
        void UnsubscribeEvents()
        {
            bool hasModule = m_Module != null;
            bool isSubscribed = m_IsSubscribed;
            if (!hasModule || !isSubscribed)
            {
                return;
            }

            m_Module.serverChangedEvent.RemoveListener(OnServerChanged);
            m_Module.accountChangedEvent.RemoveListener(OnAccountChanged);
            m_Module.agreementChangedEvent.RemoveListener(OnAgreementChanged);
            m_Module.loginStateChangedEvent.RemoveListener(RefreshLoginState);
            m_IsSubscribed = false;
        }

        /// <summary>区服变化后刷新区服按钮。</summary>
        void OnServerChanged()
        {
            RefreshServer();
            RefreshLoginState();
        }

        /// <summary>账号变化后同步输入框。</summary>
        void OnAccountChanged()
        {
            RefreshAccount();
        }

        /// <summary>协议变化后同步勾选框。</summary>
        void OnAgreementChanged()
        {
            RefreshAgreement();
        }

        /// <summary>刷新账号输入框。</summary>
        void RefreshAccount()
        {
            bool hasModule = m_Module != null;
            bool hasInput = m_AccountInput != null;
            if (!hasModule || !hasInput)
            {
                return;
            }

            m_AccountInput.SetTextWithoutNotify(m_Module.account);
        }

        /// <summary>刷新区服名称、状态点与状态文本。</summary>
        void RefreshServer()
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            LoginServerInfo server = m_Module.selectedServer;
            bool hasServer = server != null;
            if (!hasServer)
            {
                m_ServerNameText.text = "请选择区服";
                m_ServerStateText.text = string.Empty;
                m_ServerStateIcon.sprite = ResolveStatusSprite(LoginServerLoadState.Maintenance);
                m_ServerStateIcon.color = Color.white;
                return;
            }

            m_ServerNameText.text = server.name;

            int loadStateValue = server.loadState;
            Color stateColor = LoginUITheme.STATUS_SMOOTH;
            string stateText = "流畅";
            if (loadStateValue == (int)LoginServerLoadState.Busy)
            {
                stateColor = LoginUITheme.STATUS_BUSY;
                stateText = "繁忙";
            }
            else if (loadStateValue == (int)LoginServerLoadState.Maintenance)
            {
                stateColor = LoginUITheme.STATUS_MAINTENANCE;
                stateText = "维护中";
            }

            LoginServerLoadState loadState = (LoginServerLoadState)loadStateValue;
            Sprite statusSprite = ResolveStatusSprite(loadState);
            m_ServerStateIcon.sprite = statusSprite;
            m_ServerStateIcon.color = Color.white;
            m_ServerStateText.color = stateColor;
            m_ServerStateText.text = stateText;
        }

        /// <summary>刷新协议勾选状态。</summary>
        void RefreshAgreement()
        {
            bool hasModule = m_Module != null;
            bool hasToggle = m_AgreementToggle != null;
            if (!hasModule || !hasToggle)
            {
                return;
            }

            m_AgreementToggle.SetIsOnWithoutNotify(m_Module.isAgreeProtocol);
        }

        /// <summary>刷新开始游戏按钮的文本与可点击状态。</summary>
        void RefreshLoginState()
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            bool isLogging = m_Module.isLoggingIn;
            m_EnterButtonText.text = isLogging ? "登 录 中" : "开 始 游 戏";

            LoginServerInfo server = m_Module.selectedServer;
            bool hasServer = server != null;
            bool canClick = !isLogging && hasServer;
            m_EnterButton.interactable = canClick;

            float alpha = canClick ? 1f : 0.68f;
            m_EnterCanvasGroup.alpha = alpha;
        }

        /// <summary>点击开始游戏，处理校验结果并触发登录。</summary>
        void OnClickEnter()
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            LoginEnterResult result = m_Module.TryEnterGame();
            if (result == LoginEnterResult.AlreadyRunning)
            {
                ShowToast("登录请求处理中");
                return;
            }

            if (result == LoginEnterResult.NoServer)
            {
                ShowToast("请选择区服");
                return;
            }

            if (result == LoginEnterResult.AccountRequired)
            {
                ShowToast("请输入有效账号");
                return;
            }

            if (result != LoginEnterResult.Started)
            {
                return;
            }

            bool hasAction = m_Module.hasEnterGameAction;
            if (!hasAction)
            {
                StartPreviewLogin();
            }
        }

        /// <summary>打开区服选择弹窗。</summary>
        void OnClickServer()
        {
            ShowServerSelect();
        }

        /// <summary>账号编辑完成后写入模块。</summary>
        /// <param name="value">输入框文本。</param>
        void OnAccountEndEdit(string value)
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            m_Module.SetAccount(value);
        }

        /// <summary>协议勾选变化。</summary>
        /// <param name="isOn">是否勾选。</param>
        void OnAgreementChanged(bool isOn)
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            m_Module.SetAgreement(isOn);
        }

        /// <summary>打开用户协议。</summary>
        void OnClickProtocol()
        {
            bool hasModule = m_Module != null;
            if (hasModule)
            {
                m_Module.OpenProtocol(false);
            }
        }

        /// <summary>打开隐私指引。</summary>
        void OnClickPrivacy()
        {
            bool hasModule = m_Module != null;
            if (hasModule)
            {
                m_Module.OpenProtocol(true);
            }
        }

        /// <summary>打开公告。</summary>
        void OnClickNotice()
        {
            bool hasModule = m_Module != null;
            if (hasModule)
            {
                m_Module.OpenNotice();
            }
        }

        /// <summary>复制账号。</summary>
        void OnClickAccount()
        {
            bool hasModule = m_Module != null;
            if (hasModule)
            {
                m_Module.CopyAccount();
            }
        }

        /// <summary>点击修复入口。</summary>
        void OnClickRepair()
        {
            bool hasModal = m_Modal != null;
            if (!hasModal)
            {
                return;
            }

            m_Modal.ShowConfirm("修复", "将清理本地登录缓存并重新载入区服，是否继续？", OnConfirmRepair);
        }

        /// <summary>确认修复。</summary>
        void OnConfirmRepair()
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            m_Module.RequestRepair();
            RefreshAll();
        }

        /// <summary>点击适龄提示。</summary>
        void OnClickAdult()
        {
            bool hasModal = m_Modal != null;
            if (!hasModal)
            {
                return;
            }

            m_Modal.ShowMessage("适龄提示", "本游戏适合年满12周岁及以上的用户。\n\n请合理安排游戏时间，享受健康生活。");
        }

        /// <summary>演示模式下延迟回写登录成功，方便验证完整交互。</summary>
        void StartPreviewLogin()
        {
            bool isRunning = m_PreviewRoutine != null;
            if (isRunning)
            {
                StopCoroutine(m_PreviewRoutine);
            }

            m_PreviewRoutine = StartCoroutine(PlayPreviewLogin());
        }

        /// <summary>演示登录协程。</summary>
        IEnumerator PlayPreviewLogin()
        {
            yield return new WaitForSecondsRealtime(LoginDefine.PREVIEW_LOGIN_DELAY);

            m_PreviewRoutine = null;
            bool hasModule = m_Module != null;
            bool isClosed = m_IsClosed;
            if (!hasModule || isClosed)
            {
                yield break;
            }

            m_Module.NotifyLoginResult(true, "演示登录成功");
        }

        /// <summary>浮动提示自动消失协程。</summary>
        IEnumerator PlayToast()
        {
            float holdTime = LoginDefine.TOAST_DURATION;
            yield return new WaitForSecondsRealtime(holdTime);

            float elapsed = 0f;
            float fadeTime = 0.25f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float ratio = Mathf.Clamp01(elapsed / fadeTime);
                m_ToastCanvasGroup.alpha = 1f - ratio;
                yield return null;
            }

            m_ToastRoot.gameObject.SetActive(false);
            m_ToastRoutine = null;
        }

        /// <summary>登录内容淡入。</summary>
        void StartFadeIn()
        {
            bool isRunning = m_FadeRoutine != null;
            if (isRunning)
            {
                StopCoroutine(m_FadeRoutine);
            }

            m_FadeRoutine = StartCoroutine(PlayFadeIn());
        }

        /// <summary>根透明度与内容缩放渐变。</summary>
        IEnumerator PlayFadeIn()
        {
            m_CanvasGroup.alpha = 0f;
            m_ContentCanvasGroup.alpha = 0f;
            m_ContentCanvasGroup.transform.localScale = new Vector3(0.98f, 0.98f, 1f);

            float elapsed = 0f;
            float duration = LoginDefine.PANEL_FADE_DURATION;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float ratio = Mathf.Clamp01(elapsed / duration);
                m_CanvasGroup.alpha = ratio;
                m_ContentCanvasGroup.alpha = ratio;

                float scaleValue = Mathf.Lerp(0.98f, 1f, ratio);
                m_ContentCanvasGroup.transform.localScale = new Vector3(scaleValue, scaleValue, 1f);
                yield return null;
            }

            m_CanvasGroup.alpha = 1f;
            m_ContentCanvasGroup.alpha = 1f;
            m_ContentCanvasGroup.transform.localScale = Vector3.one;
            m_FadeRoutine = null;
        }
    }
}
