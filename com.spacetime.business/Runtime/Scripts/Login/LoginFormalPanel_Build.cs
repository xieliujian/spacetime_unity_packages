using ST.Core;
using ST.Core.Logging;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ST.Business.Login
{
    /// <summary>登录表单界面构建部分，按参考工程样式创建 Logo、胶囊输入框、功能入口和协议栏。</summary>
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

            GraphicRaycaster raycaster = gameObject.GetComponent<GraphicRaycaster>();
            bool hasRaycaster = raycaster != null;
            if (!hasRaycaster)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            LoginUIUtility.SetFont(m_Font);

            m_CanvasGroup = gameObject.GetComponent<CanvasGroup>();
            bool isCanvasGroupNull = m_CanvasGroup == null;
            if (isCanvasGroupNull)
            {
                m_CanvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            m_CanvasGroup.alpha = 0f;

            Image shade = LoginUIUtility.CreateImage("Shade", transform, new Color(0f, 0f, 0f, 0.10f),
                LoginUIUtility.GetWhiteSprite(), Image.Type.Simple);
            LoginUIUtility.Stretch(shade.rectTransform);

            bool hasStaticLayout = m_TitleText != null;
            if (hasStaticLayout)
            {
                WireCallbacks();
                InitializeModal();
                return;
            }

            BuildTitle();
            BuildTopFunctions();
            BuildLoginContent();
            BuildBottomText();
            BuildToast();
            BuildModal();
        }

        /// <summary>静态预制体已经摆好控件时，只补按钮与输入框的回调。</summary>
        void WireCallbacks()
        {
            bool hasNotice = m_NoticeButton != null;
            if (hasNotice)
            {
                m_NoticeButton.onClick.AddListener(OnClickNotice);
            }

            bool hasAccount = m_AccountButton != null;
            if (hasAccount)
            {
                m_AccountButton.onClick.AddListener(OnClickAccount);
            }

            bool hasRepair = m_RepairButton != null;
            if (hasRepair)
            {
                m_RepairButton.onClick.AddListener(OnClickRepair);
            }

            bool hasServer = m_ServerButton != null;
            if (hasServer)
            {
                m_ServerButton.onClick.AddListener(OnClickServer);
            }

            bool hasEnter = m_EnterButton != null;
            if (hasEnter)
            {
                m_EnterButton.onClick.AddListener(OnClickEnter);
            }

            bool hasAdult = m_AdultButton != null;
            if (hasAdult)
            {
                m_AdultButton.onClick.AddListener(OnClickAdult);
            }

            bool hasProtocol = m_ProtocolButton != null;
            if (hasProtocol)
            {
                m_ProtocolButton.onClick.AddListener(OnClickProtocol);
            }

            bool hasPrivacy = m_PrivacyButton != null;
            if (hasPrivacy)
            {
                m_PrivacyButton.onClick.AddListener(OnClickPrivacy);
            }

            bool hasInput = m_AccountInput != null;
            if (hasInput)
            {
                m_AccountInput.onEndEdit.AddListener(OnAccountEndEdit);
            }

            bool hasToggle = m_AgreementToggle != null;
            if (hasToggle)
            {
                m_AgreementToggle.onValueChanged.AddListener(OnAgreementChanged);
            }
        }

        /// <summary>静态预制体已摆好弹窗时，把登录模块与状态图标传入弹窗。</summary>
        void InitializeModal()
        {
            bool hasModal = m_Modal != null;
            if (!hasModal)
            {
                STLogger.LogError("[Login] LoginFormalPanel 预制体缺少 Modal 节点。");
                return;
            }

            m_Modal.Initialize(m_Module, m_StatusGreen, m_StatusYellow, m_StatusGrey, m_StatusRed);
        }

        /// <summary>创建左上角游戏 Logo。</summary>
        void BuildTitle()
        {
            bool hasLogo = m_Logo != null;
            if (hasLogo)
            {
                Image logo = LoginUIUtility.CreateImage("Logo", transform, Color.white, m_Logo,
                    Image.Type.Simple);
                logo.preserveAspect = true;
                RectTransform logoRect = logo.rectTransform;
                logoRect.anchorMin = new Vector2(0f, 1f);
                logoRect.anchorMax = new Vector2(0f, 1f);
                logoRect.pivot = new Vector2(0f, 1f);
                logoRect.anchoredPosition = new Vector2(58f, -30f);
                logoRect.sizeDelta = new Vector2(420f, 210f);
            }

            m_TitleText = LoginUIUtility.CreateText("Title", transform, m_Module.gameTitle,
                LoginUITheme.TITLE_FONT_SIZE, LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleLeft);
            m_TitleText.fontStyle = FontStyles.Bold;
            LoginUIUtility.AddOutline(m_TitleText, LoginUITheme.TEXT_OUTLINE, 2.5f);
            RectTransform titleRect = m_TitleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(0f, 1f);
            titleRect.anchoredPosition = new Vector2(64f, -238f);
            titleRect.sizeDelta = new Vector2(620f, 72f);
            m_TitleText.gameObject.SetActive(!hasLogo);

            m_SubtitleText = LoginUIUtility.CreateText("Subtitle", transform, "SPACETIME  ·  LOGIN",
                LoginUITheme.SUBTITLE_FONT_SIZE, LoginUITheme.TEXT_SECONDARY, TextAnchor.MiddleLeft);
            LoginUIUtility.AddOutline(m_SubtitleText, LoginUITheme.TEXT_OUTLINE, 1.8f);
            RectTransform subtitleRect = m_SubtitleText.rectTransform;
            subtitleRect.anchorMin = new Vector2(0f, 1f);
            subtitleRect.anchorMax = new Vector2(0f, 1f);
            subtitleRect.pivot = new Vector2(0f, 1f);
            subtitleRect.anchoredPosition = new Vector2(64f, -284f);
            subtitleRect.sizeDelta = new Vector2(500f, 30f);
            m_SubtitleText.gameObject.SetActive(!hasLogo);
        }

        /// <summary>创建右上角公告、账号与修复入口。</summary>
        void BuildTopFunctions()
        {
            RectTransform functionBar = LoginUIUtility.CreateVerticalLayout("FunctionBar", transform, 16f,
                TextAnchor.UpperRight);
            functionBar.anchorMin = new Vector2(1f, 1f);
            functionBar.anchorMax = new Vector2(1f, 1f);
            functionBar.pivot = new Vector2(1f, 1f);
            functionBar.anchoredPosition = new Vector2(-36f, -46f);
            functionBar.sizeDelta = new Vector2(110f, 428f);

            m_NoticeButton = CreateFunctionButton("Notice", "公告", m_AnnouncementIcon, OnClickNotice, functionBar);
            m_AccountButton = CreateFunctionButton("Account", "账号", m_AccountIcon, OnClickAccount, functionBar);
            m_RepairButton = CreateFunctionButton("Repair", "修复", m_RepairIcon, OnClickRepair, functionBar);
        }

        /// <summary>创建一个圆形图标加文字标签的功能入口。</summary>
        /// <param name="name">节点名称。</param>
        /// <param name="label">底部标签。</param>
        /// <param name="icon">图标 Sprite。</param>
        /// <param name="onClick">点击回调。</param>
        /// <param name="parent">父节点。</param>
        /// <returns>创建出的按钮。</returns>
        Button CreateFunctionButton(string name, string label, Sprite icon, Run onClick, Transform parent)
        {
            RectTransform entry = LoginUIUtility.CreateRect(name, parent);
            LoginUIUtility.SetLayoutSize(entry, 110f, 132f);

            Sprite buttonSprite = m_FunctionButtonSprite;
            bool hasButtonSprite = buttonSprite != null;
            if (!hasButtonSprite)
            {
                buttonSprite = LoginUIUtility.GetCircleSprite();
            }

            Image circle = LoginUIUtility.CreateImage("IconButton", entry, Color.white, buttonSprite,
                Image.Type.Simple);
            circle.raycastTarget = true;
            RectTransform circleRect = circle.rectTransform;
            circleRect.anchorMin = new Vector2(0.5f, 1f);
            circleRect.anchorMax = new Vector2(0.5f, 1f);
            circleRect.pivot = new Vector2(0.5f, 1f);
            circleRect.anchoredPosition = Vector2.zero;
            circleRect.sizeDelta = new Vector2(82f, 82f);

            Button button = circle.gameObject.AddComponent<Button>();
            button.targetGraphic = circle;
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(() => onClick());

            bool hasIcon = icon != null;
            if (hasIcon)
            {
                Image iconImage = LoginUIUtility.CreateImage("Icon", circle.transform, Color.white, icon,
                    Image.Type.Simple);
                iconImage.preserveAspect = true;
                RectTransform iconRect = iconImage.rectTransform;
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = Vector2.zero;
                iconRect.sizeDelta = new Vector2(54f, 54f);
            }

            TextMeshProUGUI labelText = LoginUIUtility.CreateText("Label", entry, label,
                LoginUITheme.FUNCTION_LABEL_FONT_SIZE, LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleCenter);
            labelText.fontStyle = FontStyles.Bold;
            LoginUIUtility.AddOutline(labelText, LoginUITheme.TEXT_OUTLINE, 2f);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 0f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = new Vector2(0f, 30f);

            LoginButtonFeedback feedback = circle.gameObject.AddComponent<LoginButtonFeedback>();
            feedback.Initialize(circleRect);
            return button;
        }

        /// <summary>创建账号、区服、开始游戏与协议区域。</summary>
        void BuildLoginContent()
        {
            RectTransform content = LoginUIUtility.CreateRect("LoginContent", transform);
            content.anchorMin = new Vector2(0.5f, 0.5f);
            content.anchorMax = new Vector2(0.5f, 0.5f);
            content.pivot = new Vector2(0.5f, 0.5f);
            content.anchoredPosition = new Vector2(0f, -120f);
            content.sizeDelta = new Vector2(800f, 560f);

            m_ContentCanvasGroup = content.gameObject.AddComponent<CanvasGroup>();
            m_ContentCanvasGroup.alpha = 0f;

            BuildAccountInput(content);
            BuildServerButton(content);
            BuildEnterButton(content);
            BuildAgreement(content);
        }

        /// <summary>创建账号胶囊输入框。</summary>
        /// <param name="parent">父节点。</param>
        void BuildAccountInput(Transform parent)
        {
            Sprite pillSprite = ResolvePillSprite();
            Image background = LoginUIUtility.CreateImage("AccountInput", parent, Color.white, pillSprite,
                Image.Type.Sliced);
            background.raycastTarget = true;
            RectTransform backgroundRect = background.rectTransform;
            backgroundRect.anchorMin = new Vector2(0.5f, 1f);
            backgroundRect.anchorMax = new Vector2(0.5f, 1f);
            backgroundRect.pivot = new Vector2(0.5f, 1f);
            backgroundRect.anchoredPosition = Vector2.zero;
            backgroundRect.sizeDelta = new Vector2(465f, 64f);

            TMP_InputField inputField = background.gameObject.AddComponent<TMP_InputField>();
            inputField.targetGraphic = background;
            inputField.transition = Selectable.Transition.None;
            inputField.lineType = TMP_InputField.LineType.SingleLine;
            inputField.contentType = TMP_InputField.ContentType.Standard;

            TextMeshProUGUI text = LoginUIUtility.CreateText("Text", background.transform, m_Module.account,
                LoginUITheme.NORMAL_FONT_SIZE, LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleCenter);
            text.fontStyle = FontStyles.Bold;
            LoginUIUtility.AddOutline(text, LoginUITheme.TEXT_OUTLINE, 2f);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(24f, 0f);
            text.rectTransform.offsetMax = new Vector2(-24f, 0f);
            text.overflowMode = TextOverflowModes.Overflow;

            TextMeshProUGUI placeholder = LoginUIUtility.CreateText("Placeholder", background.transform, "请输入账号",
                LoginUITheme.SMALL_FONT_SIZE, new Color(1f, 1f, 1f, 0.65f), TextAnchor.MiddleCenter);
            LoginUIUtility.Stretch(placeholder.rectTransform);

            inputField.textViewport = backgroundRect;
            inputField.textComponent = text;
            inputField.placeholder = placeholder;
            inputField.text = m_Module.account;
            inputField.characterLimit = 32;
            inputField.onEndEdit.AddListener(OnAccountEndEdit);

            m_AccountInput = inputField;
            m_AccountBackground = background;
        }

        /// <summary>创建区服选择胶囊按钮。</summary>
        /// <param name="parent">父节点。</param>
        void BuildServerButton(Transform parent)
        {
            Sprite pillSprite = ResolvePillSprite();
            Image background = LoginUIUtility.CreateImage("ServerButton", parent, Color.white, pillSprite,
                Image.Type.Sliced);
            background.raycastTarget = true;
            RectTransform backgroundRect = background.rectTransform;
            backgroundRect.anchorMin = new Vector2(0.5f, 1f);
            backgroundRect.anchorMax = new Vector2(0.5f, 1f);
            backgroundRect.pivot = new Vector2(0.5f, 1f);
            backgroundRect.anchoredPosition = new Vector2(0f, -82f);
            backgroundRect.sizeDelta = new Vector2(465f, 64f);

            m_ServerButton = background.gameObject.AddComponent<Button>();
            m_ServerButton.targetGraphic = background;
            m_ServerButton.transition = Selectable.Transition.ColorTint;
            m_ServerButton.onClick.AddListener(OnClickServer);

            m_ServerStateIcon = LoginUIUtility.CreateImage("StateIcon", background.transform, Color.white,
                ResolveStatusSprite(LoginServerLoadState.Smooth), Image.Type.Simple);
            m_ServerStateIcon.preserveAspect = true;
            RectTransform iconRect = m_ServerStateIcon.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(-205f, 0f);
            iconRect.sizeDelta = new Vector2(22f, 22f);

            m_ServerNameText = LoginUIUtility.CreateText("ServerName", background.transform,
                "主干测试1服", LoginUITheme.NORMAL_FONT_SIZE, LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleCenter);
            m_ServerNameText.fontStyle = FontStyles.Bold;
            LoginUIUtility.AddOutline(m_ServerNameText, LoginUITheme.TEXT_OUTLINE, 2f);
            RectTransform nameRect = m_ServerNameText.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.offsetMin = new Vector2(58f, 0f);
            nameRect.offsetMax = new Vector2(-70f, 0f);

            m_ServerStateText = LoginUIUtility.CreateText("ServerState", background.transform,
                string.Empty, 20, LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleRight);
            RectTransform stateRect = m_ServerStateText.rectTransform;
            stateRect.anchorMin = new Vector2(0.7f, 0f);
            stateRect.anchorMax = new Vector2(1f, 1f);
            stateRect.offsetMin = Vector2.zero;
            stateRect.offsetMax = new Vector2(-70f, 0f);
            m_ServerStateText.gameObject.SetActive(false);

            Sprite swapSprite = m_SwapIcon;
            bool hasSwapSprite = swapSprite != null;
            if (hasSwapSprite)
            {
                Image swapImage = LoginUIUtility.CreateImage("Swap", background.transform, Color.white,
                    swapSprite, Image.Type.Simple);
                swapImage.preserveAspect = true;
                RectTransform swapRect = swapImage.rectTransform;
                swapRect.anchorMin = new Vector2(1f, 0.5f);
                swapRect.anchorMax = new Vector2(1f, 0.5f);
                swapRect.pivot = new Vector2(1f, 0.5f);
                swapRect.anchoredPosition = new Vector2(-22f, 0f);
                swapRect.sizeDelta = new Vector2(40f, 40f);
            }
            else
            {
                TextMeshProUGUI swapText = LoginUIUtility.CreateText("Swap", background.transform, "↑↓", 26,
                    LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleCenter);
                LoginUIUtility.AddOutline(swapText, LoginUITheme.TEXT_OUTLINE, 2f);
                RectTransform swapRect = swapText.rectTransform;
                swapRect.anchorMin = new Vector2(1f, 0.5f);
                swapRect.anchorMax = new Vector2(1f, 0.5f);
                swapRect.pivot = new Vector2(1f, 0.5f);
                swapRect.anchoredPosition = new Vector2(-22f, 0f);
                swapRect.sizeDelta = new Vector2(40f, 40f);
            }

            LoginButtonFeedback feedback = background.gameObject.AddComponent<LoginButtonFeedback>();
            feedback.Initialize(backgroundRect);
        }

        /// <summary>创建开始游戏文字按钮。</summary>
        /// <param name="parent">父节点。</param>
        void BuildEnterButton(Transform parent)
        {
            Image hitArea = LoginUIUtility.CreateImage("EnterButton", parent, new Color(1f, 1f, 1f, 0f),
                null, Image.Type.Simple);
            hitArea.raycastTarget = true;
            RectTransform enterRect = hitArea.rectTransform;
            enterRect.anchorMin = new Vector2(0.5f, 1f);
            enterRect.anchorMax = new Vector2(0.5f, 1f);
            enterRect.pivot = new Vector2(0.5f, 1f);
            enterRect.anchoredPosition = new Vector2(0f, -196f);
            enterRect.sizeDelta = new Vector2(460f, 110f);

            m_EnterButton = hitArea.gameObject.AddComponent<Button>();
            m_EnterButton.targetGraphic = hitArea;
            m_EnterButton.transition = Selectable.Transition.None;
            m_EnterButton.onClick.AddListener(OnClickEnter);

            m_EnterButtonText = LoginUIUtility.CreateText("Label", hitArea.transform, "开 始 游 戏",
                LoginUITheme.BUTTON_FONT_SIZE, LoginUITheme.START_TEXT_COLOR, TextAnchor.MiddleCenter);
            m_EnterButtonText.fontStyle = FontStyles.Bold;
            LoginUIUtility.Stretch(m_EnterButtonText.rectTransform);
            LoginUIUtility.AddOutline(m_EnterButtonText, LoginUITheme.START_OUTLINE_COLOR, 4f);

            Shadow shadow = m_EnterButtonText.gameObject.GetComponent<Shadow>();
            bool hasShadow = shadow != null;
            if (hasShadow)
            {
                shadow.effectColor = new Color(0.25f, 0.10f, 0.02f, 0.85f);
                shadow.effectDistance = new Vector2(3f, -3f);
            }

            m_EnterCanvasGroup = hitArea.gameObject.AddComponent<CanvasGroup>();
        }

        /// <summary>创建协议勾选与两个协议链接。</summary>
        /// <param name="parent">父节点。</param>
        void BuildAgreement(Transform parent)
        {
            RectTransform agreement = LoginUIUtility.CreateRect("Agreement", parent);
            agreement.anchorMin = new Vector2(0.5f, 1f);
            agreement.anchorMax = new Vector2(0.5f, 1f);
            agreement.pivot = new Vector2(0.5f, 1f);
            agreement.anchoredPosition = new Vector2(0f, -315f);
            agreement.sizeDelta = new Vector2(800f, 56f);

            Sprite checkboxSprite = m_CheckboxBackground;
            bool hasCheckboxSprite = checkboxSprite != null;
            if (!hasCheckboxSprite)
            {
                checkboxSprite = LoginUIUtility.GetCircleSprite();
            }

            Image checkbox = LoginUIUtility.CreateImage("Toggle", agreement, Color.white, checkboxSprite,
                Image.Type.Simple);
            checkbox.raycastTarget = true;
            RectTransform toggleRect = checkbox.rectTransform;
            toggleRect.anchorMin = new Vector2(0.5f, 0.5f);
            toggleRect.anchorMax = new Vector2(0.5f, 0.5f);
            toggleRect.pivot = new Vector2(0.5f, 0.5f);
            toggleRect.anchoredPosition = new Vector2(-368f, 0f);
            toggleRect.sizeDelta = new Vector2(42f, 42f);

            Toggle toggle = checkbox.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = checkbox;
            toggle.transition = Selectable.Transition.None;
            toggle.isOn = m_Module.isAgreeProtocol;
            toggle.onValueChanged.AddListener(OnAgreementChanged);

            Sprite checkSprite = m_Checkmark;
            Image checkImage = LoginUIUtility.CreateImage("Check", checkbox.transform, Color.white, checkSprite,
                Image.Type.Simple);
            checkImage.preserveAspect = true;
            RectTransform checkRect = checkImage.rectTransform;
            checkRect.anchorMin = Vector2.zero;
            checkRect.anchorMax = Vector2.one;
            checkRect.offsetMin = new Vector2(7f, 7f);
            checkRect.offsetMax = new Vector2(-7f, -7f);
            toggle.graphic = checkImage;
            m_AgreementToggle = toggle;

            TextMeshProUGUI prefix = LoginUIUtility.CreateText("Prefix", agreement, "我已阅读并同意", 26,
                LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleLeft);
            prefix.fontStyle = FontStyles.Bold;
            LoginUIUtility.AddOutline(prefix, LoginUITheme.TEXT_OUTLINE, 2f);
            RectTransform prefixRect = prefix.rectTransform;
            prefixRect.anchorMin = new Vector2(0.5f, 0.5f);
            prefixRect.anchorMax = new Vector2(0.5f, 0.5f);
            prefixRect.pivot = new Vector2(0.5f, 0.5f);
            prefixRect.anchoredPosition = new Vector2(-232f, 0f);
            prefixRect.sizeDelta = new Vector2(220f, 48f);

            m_ProtocolButton = LoginUIUtility.CreateLinkButton("Protocol", agreement, "《游戏用户协议》",
                OnClickProtocol);
            StyleAgreementLink(m_ProtocolButton, -8f, 228f);

            TextMeshProUGUI conjunction = LoginUIUtility.CreateText("Conjunction", agreement, "和", 26,
                LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleCenter);
            LoginUIUtility.AddOutline(conjunction, LoginUITheme.TEXT_OUTLINE, 2f);
            RectTransform conjunctionRect = conjunction.rectTransform;
            conjunctionRect.anchorMin = new Vector2(0.5f, 0.5f);
            conjunctionRect.anchorMax = new Vector2(0.5f, 0.5f);
            conjunctionRect.pivot = new Vector2(0.5f, 0.5f);
            conjunctionRect.anchoredPosition = new Vector2(120f, 0f);
            conjunctionRect.sizeDelta = new Vector2(28f, 48f);

            m_PrivacyButton = LoginUIUtility.CreateLinkButton("Privacy", agreement, "《隐私保护指引》",
                OnClickPrivacy);
            StyleAgreementLink(m_PrivacyButton, 250f, 228f);
        }

        /// <summary>统一协议链接尺寸与文字描边。</summary>
        /// <param name="button">协议按钮。</param>
        /// <param name="x">横坐标。</param>
        /// <param name="width">宽度。</param>
        void StyleAgreementLink(Button button, float x, float width)
        {
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(width, 48f);

            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            bool hasLabel = label != null;
            if (hasLabel)
            {
                label.fontSize = 26;
                label.fontStyle = FontStyles.Bold;
                label.color = LoginUITheme.LINK_COLOR;
                LoginUIUtility.AddOutline(label, LoginUITheme.TEXT_OUTLINE, 2f);
            }
        }

        /// <summary>创建底部提示、版本号、出版物号与适龄按钮。</summary>
        void BuildBottomText()
        {
            m_LegalText = LoginUIUtility.CreateText("LegalText", transform, m_Module.legalText,
                LoginUITheme.LEGAL_FONT_SIZE, LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleCenter);
            m_LegalText.lineSpacing = 1.25f;
            LoginUIUtility.AddOutline(m_LegalText, LoginUITheme.TEXT_OUTLINE, 2.2f);
            RectTransform legalRect = m_LegalText.rectTransform;
            legalRect.anchorMin = new Vector2(0.5f, 0f);
            legalRect.anchorMax = new Vector2(0.5f, 0f);
            legalRect.pivot = new Vector2(0.5f, 0f);
            legalRect.anchoredPosition = new Vector2(0f, 58f);
            legalRect.sizeDelta = new Vector2(1600f, 58f);

            m_VersionText = LoginUIUtility.CreateText("VersionText", transform, m_Module.versionText,
                26, LoginUITheme.TEXT_PRIMARY, TextAnchor.LowerLeft);
            m_VersionText.fontStyle = FontStyles.Bold;
            LoginUIUtility.AddOutline(m_VersionText, LoginUITheme.TEXT_OUTLINE, 2f);
            RectTransform versionRect = m_VersionText.rectTransform;
            versionRect.anchorMin = new Vector2(0f, 0f);
            versionRect.anchorMax = new Vector2(0f, 0f);
            versionRect.pivot = new Vector2(0f, 0f);
            versionRect.anchoredPosition = new Vector2(44f, 22f);
            versionRect.sizeDelta = new Vector2(360f, 38f);

            m_IsbnText = LoginUIUtility.CreateText("IsbnText", transform, string.Empty,
                20, LoginUITheme.TEXT_PRIMARY, TextAnchor.LowerRight);
            LoginUIUtility.AddOutline(m_IsbnText, LoginUITheme.TEXT_OUTLINE, 1.8f);
            RectTransform isbnRect = m_IsbnText.rectTransform;
            isbnRect.anchorMin = new Vector2(1f, 0f);
            isbnRect.anchorMax = new Vector2(1f, 0f);
            isbnRect.pivot = new Vector2(1f, 0f);
            isbnRect.anchoredPosition = new Vector2(-44f, 22f);
            isbnRect.sizeDelta = new Vector2(900f, 38f);

            m_AdultButton = LoginUIUtility.CreateButton("AdultButton", transform, "适龄提示", 18,
                LoginUITheme.SECONDARY_BUTTON_COLOR, LoginUITheme.TEXT_PRIMARY, OnClickAdult);
            RectTransform adultRect = m_AdultButton.GetComponent<RectTransform>();
            adultRect.anchorMin = new Vector2(1f, 0f);
            adultRect.anchorMax = new Vector2(1f, 0f);
            adultRect.pivot = new Vector2(1f, 0f);
            adultRect.anchoredPosition = new Vector2(-44f, 66f);
            adultRect.sizeDelta = new Vector2(132f, 36f);
            m_AdultButton.gameObject.SetActive(false);
        }

        /// <summary>创建顶部浮动提示。</summary>
        void BuildToast()
        {
            Sprite pillSprite = ResolvePillSprite();
            Image toast = LoginUIUtility.CreateImage("Toast", transform, new Color(0.08f, 0.08f, 0.08f, 0.92f),
                pillSprite, Image.Type.Sliced);
            m_ToastRoot = toast.rectTransform;
            m_ToastRoot.anchorMin = new Vector2(0.5f, 1f);
            m_ToastRoot.anchorMax = new Vector2(0.5f, 1f);
            m_ToastRoot.pivot = new Vector2(0.5f, 1f);
            m_ToastRoot.anchoredPosition = new Vector2(0f, -78f);
            m_ToastRoot.sizeDelta = new Vector2(660f, 62f);

            m_ToastCanvasGroup = toast.gameObject.AddComponent<CanvasGroup>();
            m_ToastText = LoginUIUtility.CreateText("Text", toast.transform, string.Empty,
                26, LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleCenter);
            m_ToastText.fontStyle = FontStyles.Bold;
            LoginUIUtility.AddOutline(m_ToastText, LoginUITheme.TEXT_OUTLINE, 2f);
            LoginUIUtility.Stretch(m_ToastText.rectTransform);
            m_ToastRoot.gameObject.SetActive(false);
        }

        /// <summary>创建通用弹窗。</summary>
        void BuildModal()
        {
            RectTransform modalRect = LoginUIUtility.CreateRect("Modal", transform);
            LoginUIUtility.Stretch(modalRect);
            m_Modal = modalRect.gameObject.AddComponent<LoginModalView>();
            m_Modal.Initialize(m_Module, m_StatusGreen, m_StatusYellow, m_StatusGrey, m_StatusRed);
        }

        /// <summary>读取胶囊 Sprite，缺失时回退到代码生成的圆角图。</summary>
        /// <returns>可用的胶囊 Sprite。</returns>
        Sprite ResolvePillSprite()
        {
            Sprite sprite = m_PillSprite;
            bool hasSprite = sprite != null;
            if (!hasSprite)
            {
                sprite = LoginUIUtility.GetRoundedSprite(16);
            }

            return sprite;
        }

        /// <summary>按区服状态读取状态图标。</summary>
        /// <param name="loadState">负载状态。</param>
        /// <returns>状态图标 Sprite。</returns>
        Sprite ResolveStatusSprite(LoginServerLoadState loadState)
        {
            Sprite sprite = m_StatusGreen;
            if (loadState == LoginServerLoadState.Busy)
            {
                sprite = m_StatusYellow;
            }
            else if (loadState == LoginServerLoadState.Maintenance)
            {
                sprite = m_StatusGrey;
            }

            return sprite;
        }
    }
}
