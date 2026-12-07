using ST.Core;
using ST.Core.Logging;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ST.Business.Login
{
    /// <summary>登录表单界面构建部分，使用 UGUI 在运行时创建完整布局。</summary>
    public partial class LoginFormalPanel
    {
        /// <summary>创建登录表单全部控件。</summary>
        void BuildUI()
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                STLogger.LogError("[Login] LoginFormalPanel 初始化失败：模块为空。");
                return;
            }

            Canvas panelCanvas = canvas;
            bool hasCanvas = panelCanvas != null;
            if (hasCanvas)
            {
                panelCanvas.overrideSorting = true;
            }

            LoginUIUtility.SetFont(m_Font);

            m_CanvasGroup = gameObject.GetComponent<CanvasGroup>();
            bool isCanvasGroupNull = m_CanvasGroup == null;
            if (isCanvasGroupNull)
            {
                m_CanvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            m_CanvasGroup.alpha = 0f;

            BuildTopFunctions();
            BuildTitle();
            BuildLoginContent();
            BuildBottomText();
            BuildToast();
            BuildModal();
        }

        /// <summary>创建右上角公告、账号与修复入口。</summary>
        void BuildTopFunctions()
        {
            RectTransform functionBar = LoginUIUtility.CreateVerticalLayout("FunctionBar", transform, 12f,
                TextAnchor.UpperRight);
            functionBar.anchorMin = new Vector2(1f, 1f);
            functionBar.anchorMax = new Vector2(1f, 1f);
            functionBar.pivot = new Vector2(1f, 1f);
            functionBar.anchoredPosition = new Vector2(-38f, -34f);
            functionBar.sizeDelta = new Vector2(96f, 312f);

            m_NoticeButton = CreateFunctionButton("Notice", "告", "公告", OnClickNotice, functionBar);
            m_AccountButton = CreateFunctionButton("Account", "账", "账号", OnClickAccount, functionBar);
            m_RepairButton = CreateFunctionButton("Repair", "修", "修复", OnClickRepair, functionBar);
        }

        /// <summary>创建一个圆形图标加文字标签的功能入口。</summary>
        /// <param name="name">节点名称。</param>
        /// <param name="icon">图标文本。</param>
        /// <param name="label">底部标签。</param>
        /// <param name="onClick">点击回调。</param>
        /// <param name="parent">父节点。</param>
        /// <returns>创建出的按钮。</returns>
        Button CreateFunctionButton(string name, string icon, string label, Run onClick, Transform parent)
        {
            RectTransform entry = LoginUIUtility.CreateRect(name, parent);
            LoginUIUtility.SetLayoutSize(entry, 96f, 96f);

            Button button = LoginUIUtility.CreateButton("Icon", entry, icon,
                LoginUITheme.FUNCTION_ICON_FONT_SIZE, new Color(0f, 0f, 0f, 0.42f),
                LoginUITheme.TEXT_PRIMARY, onClick);
            RectTransform buttonRect = button.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 1f);
            buttonRect.anchorMax = new Vector2(0.5f, 1f);
            buttonRect.pivot = new Vector2(0.5f, 1f);
            buttonRect.anchoredPosition = Vector2.zero;
            buttonRect.sizeDelta = new Vector2(64f, 64f);

            Image ring = LoginUIUtility.CreateImage("Ring", button.transform,
                new Color(1f, 1f, 1f, 0.22f), LoginUIUtility.GetCircleSprite(), Image.Type.Simple);
            ring.raycastTarget = false;
            LoginUIUtility.Stretch(ring.rectTransform);
            ring.rectTransform.offsetMin = new Vector2(-3f, -3f);
            ring.rectTransform.offsetMax = new Vector2(3f, 3f);
            ring.transform.SetAsFirstSibling();

            Text labelText = LoginUIUtility.CreateText("Label", entry, label,
                LoginUITheme.FUNCTION_LABEL_FONT_SIZE, LoginUITheme.TEXT_SECONDARY, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 0f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = new Vector2(0f, 24f);

            return button;
        }

        /// <summary>创建左上角标题与副标题。</summary>
        void BuildTitle()
        {
            m_TitleText = LoginUIUtility.CreateText("Title", transform, m_Module.gameTitle,
                LoginUITheme.TITLE_FONT_SIZE, LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleLeft);
            m_TitleText.fontStyle = FontStyle.Bold;
            RectTransform titleRect = m_TitleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(0f, 1f);
            titleRect.anchoredPosition = new Vector2(70f, -40f);
            titleRect.sizeDelta = new Vector2(720f, 96f);

            m_SubtitleText = LoginUIUtility.CreateText("Subtitle", transform, "SPACETIME  ·  LOGIN",
                LoginUITheme.SUBTITLE_FONT_SIZE, LoginUITheme.TEXT_SECONDARY, TextAnchor.MiddleLeft);
            RectTransform subtitleRect = m_SubtitleText.rectTransform;
            subtitleRect.anchorMin = new Vector2(0f, 1f);
            subtitleRect.anchorMax = new Vector2(0f, 1f);
            subtitleRect.pivot = new Vector2(0f, 1f);
            subtitleRect.anchoredPosition = new Vector2(74f, -138f);
            subtitleRect.sizeDelta = new Vector2(520f, 30f);

            Image line = LoginUIUtility.CreateImage("TitleLine", transform,
                new Color(1f, 0.76f, 0.26f, 0.9f), LoginUIUtility.GetWhiteSprite(), Image.Type.Simple);
            RectTransform lineRect = line.rectTransform;
            lineRect.anchorMin = new Vector2(0f, 1f);
            lineRect.anchorMax = new Vector2(0f, 1f);
            lineRect.pivot = new Vector2(0f, 1f);
            lineRect.anchoredPosition = new Vector2(74f, -176f);
            lineRect.sizeDelta = new Vector2(128f, 4f);
        }

        /// <summary>创建账号、区服、开始游戏与协议区域。</summary>
        void BuildLoginContent()
        {
            RectTransform content = LoginUIUtility.CreateRect("LoginContent", transform);
            content.anchorMin = new Vector2(0.5f, 0.5f);
            content.anchorMax = new Vector2(0.5f, 0.5f);
            content.pivot = new Vector2(0.5f, 0.5f);
            content.anchoredPosition = new Vector2(0f, -26f);
            content.sizeDelta = new Vector2(780f, 470f);

            m_ContentCanvasGroup = content.gameObject.AddComponent<CanvasGroup>();
            m_ContentCanvasGroup.alpha = 0f;

            m_AccountInput = LoginUIUtility.CreateInputField("AccountInput", content,
                m_Module.account, "请输入账号", OnAccountEndEdit);
            RectTransform accountRect = m_AccountInput.GetComponent<RectTransform>();
            accountRect.anchorMin = new Vector2(0.5f, 1f);
            accountRect.anchorMax = new Vector2(0.5f, 1f);
            accountRect.pivot = new Vector2(0.5f, 1f);
            accountRect.anchoredPosition = Vector2.zero;
            accountRect.sizeDelta = new Vector2(LoginDefine.LOGIN_CONTENT_WIDTH, 60f);
            m_AccountBackground = m_AccountInput.GetComponent<Image>();

            BuildServerButton(content);
            BuildEnterButton(content);
            BuildAgreement(content);
        }

        /// <summary>创建区服选择按钮。</summary>
        /// <param name="parent">父节点。</param>
        void BuildServerButton(Transform parent)
        {
            Sprite roundedSprite = LoginUIUtility.GetRoundedSprite(16);
            Image background = LoginUIUtility.CreateImage("ServerButton", parent, LoginUITheme.FIELD_COLOR,
                roundedSprite, Image.Type.Sliced);
            background.raycastTarget = true;
            RectTransform backgroundRect = background.rectTransform;
            backgroundRect.anchorMin = new Vector2(0.5f, 1f);
            backgroundRect.anchorMax = new Vector2(0.5f, 1f);
            backgroundRect.pivot = new Vector2(0.5f, 1f);
            backgroundRect.anchoredPosition = new Vector2(0f, -76f);
            backgroundRect.sizeDelta = new Vector2(LoginDefine.LOGIN_CONTENT_WIDTH, 72f);

            m_ServerButton = background.gameObject.AddComponent<Button>();
            m_ServerButton.targetGraphic = background;
            m_ServerButton.transition = Selectable.Transition.ColorTint;
            m_ServerButton.onClick.AddListener(OnClickServer);

            LoginButtonFeedback feedback = background.gameObject.AddComponent<LoginButtonFeedback>();
            feedback.Initialize(backgroundRect);

            m_ServerStateIcon = LoginUIUtility.CreateImage("StateIcon", background.transform,
                LoginUITheme.STATUS_SMOOTH, LoginUIUtility.GetCircleSprite(), Image.Type.Simple);
            RectTransform iconRect = m_ServerStateIcon.rectTransform;
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(30f, 0f);
            iconRect.sizeDelta = new Vector2(16f, 16f);

            m_ServerNameText = LoginUIUtility.CreateText("ServerName", background.transform,
                "主干测试1服", 26, LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleLeft);
            RectTransform nameRect = m_ServerNameText.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(0.7f, 1f);
            nameRect.offsetMin = new Vector2(58f, 0f);
            nameRect.offsetMax = Vector2.zero;

            m_ServerStateText = LoginUIUtility.CreateText("ServerState", background.transform,
                "流畅", 19, LoginUITheme.STATUS_SMOOTH, TextAnchor.MiddleRight);
            RectTransform stateRect = m_ServerStateText.rectTransform;
            stateRect.anchorMin = new Vector2(0.7f, 0f);
            stateRect.anchorMax = new Vector2(1f, 1f);
            stateRect.offsetMin = Vector2.zero;
            stateRect.offsetMax = new Vector2(-70f, 0f);

            Text swapText = LoginUIUtility.CreateText("Swap", background.transform, "⇅", 30,
                LoginUITheme.TEXT_SECONDARY, TextAnchor.MiddleCenter);
            RectTransform swapRect = swapText.rectTransform;
            swapRect.anchorMin = new Vector2(1f, 0.5f);
            swapRect.anchorMax = new Vector2(1f, 0.5f);
            swapRect.pivot = new Vector2(1f, 0.5f);
            swapRect.anchoredPosition = new Vector2(-24f, 0f);
            swapRect.sizeDelta = new Vector2(36f, 40f);
        }

        /// <summary>创建开始游戏按钮。</summary>
        /// <param name="parent">父节点。</param>
        void BuildEnterButton(Transform parent)
        {
            Image glow = LoginUIUtility.CreateImage("EnterGlow", parent,
                new Color(1f, 0.76f, 0.26f, 0.2f), LoginUIUtility.GetRoundedSprite(24), Image.Type.Sliced);
            RectTransform glowRect = glow.rectTransform;
            glowRect.anchorMin = new Vector2(0.5f, 1f);
            glowRect.anchorMax = new Vector2(0.5f, 1f);
            glowRect.pivot = new Vector2(0.5f, 1f);
            glowRect.anchoredPosition = new Vector2(0f, -176f);
            glowRect.sizeDelta = new Vector2(440f, 104f);

            m_EnterButton = LoginUIUtility.CreateButton("EnterButton", parent, "开 始 游 戏",
                LoginUITheme.BUTTON_FONT_SIZE, LoginUITheme.BUTTON_COLOR, Color.white, OnClickEnter);
            RectTransform enterRect = m_EnterButton.GetComponent<RectTransform>();
            enterRect.anchorMin = new Vector2(0.5f, 1f);
            enterRect.anchorMax = new Vector2(0.5f, 1f);
            enterRect.pivot = new Vector2(0.5f, 1f);
            enterRect.anchoredPosition = new Vector2(0f, -172f);
            enterRect.sizeDelta = new Vector2(420f, 92f);

            m_EnterButtonText = m_EnterButton.GetComponentInChildren<Text>();
            m_EnterButtonText.fontStyle = FontStyle.Bold;

            Outline outline = m_EnterButtonText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.35f, 0.18f, 0.02f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            m_EnterCanvasGroup = m_EnterButton.gameObject.AddComponent<CanvasGroup>();
        }

        /// <summary>创建协议勾选与两个协议链接。</summary>
        /// <param name="parent">父节点。</param>
        void BuildAgreement(Transform parent)
        {
            RectTransform agreement = LoginUIUtility.CreateRect("Agreement", parent);
            agreement.anchorMin = new Vector2(0.5f, 1f);
            agreement.anchorMax = new Vector2(0.5f, 1f);
            agreement.pivot = new Vector2(0.5f, 1f);
            agreement.anchoredPosition = new Vector2(0f, -292f);
            agreement.sizeDelta = new Vector2(760f, 42f);

            m_AgreementToggle = LoginUIUtility.CreateToggle("Toggle", agreement, m_Module.isAgreeProtocol,
                OnAgreementChanged);
            RectTransform toggleRect = m_AgreementToggle.GetComponent<RectTransform>();
            toggleRect.anchorMin = new Vector2(0.5f, 0.5f);
            toggleRect.anchorMax = new Vector2(0.5f, 0.5f);
            toggleRect.pivot = new Vector2(0.5f, 0.5f);
            toggleRect.anchoredPosition = new Vector2(-350f, 0f);
            toggleRect.sizeDelta = new Vector2(28f, 28f);

            Text prefix = LoginUIUtility.CreateText("Prefix", agreement, "我已阅读并同意", 20,
                LoginUITheme.TEXT_SECONDARY, TextAnchor.MiddleLeft);
            RectTransform prefixRect = prefix.rectTransform;
            prefixRect.anchorMin = new Vector2(0.5f, 0.5f);
            prefixRect.anchorMax = new Vector2(0.5f, 0.5f);
            prefixRect.pivot = new Vector2(0.5f, 0.5f);
            prefixRect.anchoredPosition = new Vector2(-220f, 0f);
            prefixRect.sizeDelta = new Vector2(200f, 42f);

            m_ProtocolButton = LoginUIUtility.CreateLinkButton("Protocol", agreement, "《游戏用户协议》",
                OnClickProtocol);
            RectTransform protocolRect = m_ProtocolButton.GetComponent<RectTransform>();
            protocolRect.anchorMin = new Vector2(0.5f, 0.5f);
            protocolRect.anchorMax = new Vector2(0.5f, 0.5f);
            protocolRect.pivot = new Vector2(0.5f, 0.5f);
            protocolRect.anchoredPosition = new Vector2(-27f, 0f);
            protocolRect.sizeDelta = new Vector2(170f, 42f);

            Text conjunction = LoginUIUtility.CreateText("Conjunction", agreement, "和", 20,
                LoginUITheme.TEXT_SECONDARY, TextAnchor.MiddleCenter);
            RectTransform conjunctionRect = conjunction.rectTransform;
            conjunctionRect.anchorMin = new Vector2(0.5f, 0.5f);
            conjunctionRect.anchorMax = new Vector2(0.5f, 0.5f);
            conjunctionRect.pivot = new Vector2(0.5f, 0.5f);
            conjunctionRect.anchoredPosition = new Vector2(70f, 0f);
            conjunctionRect.sizeDelta = new Vector2(28f, 42f);

            m_PrivacyButton = LoginUIUtility.CreateLinkButton("Privacy", agreement, "《隐私保护指引》",
                OnClickPrivacy);
            RectTransform privacyRect = m_PrivacyButton.GetComponent<RectTransform>();
            privacyRect.anchorMin = new Vector2(0.5f, 0.5f);
            privacyRect.anchorMax = new Vector2(0.5f, 0.5f);
            privacyRect.pivot = new Vector2(0.5f, 0.5f);
            privacyRect.anchoredPosition = new Vector2(177f, 0f);
            privacyRect.sizeDelta = new Vector2(170f, 42f);
        }

        /// <summary>创建底部提示、版本号、出版物号与适龄按钮。</summary>
        void BuildBottomText()
        {
            m_LegalText = LoginUIUtility.CreateText("LegalText", transform, m_Module.legalText,
                LoginUITheme.LEGAL_FONT_SIZE, LoginUITheme.TEXT_MUTED, TextAnchor.MiddleCenter);
            m_LegalText.lineSpacing = 1.35f;
            RectTransform legalRect = m_LegalText.rectTransform;
            legalRect.anchorMin = new Vector2(0.5f, 0f);
            legalRect.anchorMax = new Vector2(0.5f, 0f);
            legalRect.pivot = new Vector2(0.5f, 0f);
            legalRect.anchoredPosition = new Vector2(0f, 78f);
            legalRect.sizeDelta = new Vector2(1500f, 58f);

            m_VersionText = LoginUIUtility.CreateText("VersionText", transform, m_Module.versionText,
                LoginUITheme.NORMAL_FONT_SIZE, LoginUITheme.TEXT_SECONDARY, TextAnchor.LowerLeft);
            RectTransform versionRect = m_VersionText.rectTransform;
            versionRect.anchorMin = new Vector2(0f, 0f);
            versionRect.anchorMax = new Vector2(0f, 0f);
            versionRect.pivot = new Vector2(0f, 0f);
            versionRect.anchoredPosition = new Vector2(44f, 24f);
            versionRect.sizeDelta = new Vector2(360f, 34f);

            m_IsbnText = LoginUIUtility.CreateText("IsbnText", transform, string.Empty,
                LoginUITheme.SMALL_FONT_SIZE, LoginUITheme.TEXT_MUTED, TextAnchor.LowerRight);
            RectTransform isbnRect = m_IsbnText.rectTransform;
            isbnRect.anchorMin = new Vector2(1f, 0f);
            isbnRect.anchorMax = new Vector2(1f, 0f);
            isbnRect.pivot = new Vector2(1f, 0f);
            isbnRect.anchoredPosition = new Vector2(-44f, 24f);
            isbnRect.sizeDelta = new Vector2(900f, 34f);

            m_AdultButton = LoginUIUtility.CreateButton("AdultButton", transform, "适龄提示", 17,
                LoginUITheme.SECONDARY_BUTTON_COLOR, LoginUITheme.TEXT_SECONDARY, OnClickAdult);
            RectTransform adultRect = m_AdultButton.GetComponent<RectTransform>();
            adultRect.anchorMin = new Vector2(1f, 0f);
            adultRect.anchorMax = new Vector2(1f, 0f);
            adultRect.pivot = new Vector2(1f, 0f);
            adultRect.anchoredPosition = new Vector2(-44f, 64f);
            adultRect.sizeDelta = new Vector2(132f, 34f);
            m_AdultButton.gameObject.SetActive(false);
        }

        /// <summary>创建顶部浮动提示。</summary>
        void BuildToast()
        {
            Image toast = LoginUIUtility.CreateImage("Toast", transform, LoginUITheme.TOAST_COLOR,
                LoginUIUtility.GetRoundedSprite(20), Image.Type.Sliced);
            m_ToastRoot = toast.rectTransform;
            m_ToastRoot.anchorMin = new Vector2(0.5f, 1f);
            m_ToastRoot.anchorMax = new Vector2(0.5f, 1f);
            m_ToastRoot.pivot = new Vector2(0.5f, 1f);
            m_ToastRoot.anchoredPosition = new Vector2(0f, -72f);
            m_ToastRoot.sizeDelta = new Vector2(660f, 58f);

            m_ToastCanvasGroup = toast.gameObject.AddComponent<CanvasGroup>();
            m_ToastText = LoginUIUtility.CreateText("Text", toast.transform, string.Empty,
                LoginUITheme.TOAST_FONT_SIZE, LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleCenter);
            LoginUIUtility.Stretch(m_ToastText.rectTransform);
            m_ToastRoot.gameObject.SetActive(false);
        }

        /// <summary>创建通用弹窗。</summary>
        void BuildModal()
        {
            RectTransform modalRect = LoginUIUtility.CreateRect("Modal", transform);
            LoginUIUtility.Stretch(modalRect);
            m_Modal = modalRect.gameObject.AddComponent<LoginModalView>();
            m_Modal.Initialize(m_Module);
        }
    }
}