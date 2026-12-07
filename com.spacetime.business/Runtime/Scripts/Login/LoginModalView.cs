using System.Collections.Generic;
using ST.Core;
using ST.Core.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Business.Login
{
    /// <summary>
    /// 登录界面通用弹窗，按参考工程使用米色面板、深棕文字和双列区服列表。
    /// </summary>
    public class LoginModalView : MonoBehaviour
    {
        LoginModule m_Module; // 登录模块
        [SerializeField]
        RectTransform m_PanelRect; // 弹窗主体
        [SerializeField]
        TextMeshProUGUI m_TitleText; // 标题
        [SerializeField]
        TextMeshProUGUI m_MessageText; // 消息内容
        [SerializeField]
        RectTransform m_ServerListRoot; // 区服列表容器
        [SerializeField]
        LoginServerRow m_ServerRowTemplate; // 区服行静态模板
        [SerializeField]
        ScrollRect m_ScrollRect; // 内容滚动区
        [SerializeField]
        RectTransform m_ActionRoot; // 底部按钮容器
        [SerializeField]
        Button m_LinkButton; // 打开网页按钮
        [SerializeField]
        Button m_CancelButton; // 取消按钮
        [SerializeField]
        Button m_ConfirmButton; // 确定按钮

        [SerializeField]
        Button m_OverlayButton; // 遮罩按钮

        [SerializeField]
        Button m_CloseButton; // 关闭按钮
        Run m_ConfirmAction; // 确认回调
        string m_LinkUrl; // 当前链接
        [SerializeField]
        Sprite m_StatusGreen; // 流畅状态图标
        [SerializeField]
        Sprite m_StatusYellow; // 繁忙状态图标
        [SerializeField]
        Sprite m_StatusGrey; // 维护状态图标
        [SerializeField]
        Sprite m_StatusRed; // 爆满状态图标
        readonly List<LoginServerInfo> m_TempServers = new List<LoginServerInfo>(8); // 区服列表临时容器

        /// <summary>绑定登录模块与状态图标并创建弹窗结构。</summary>
        /// <param name="module">登录模块。</param>
        /// <param name="statusGreen">流畅图标。</param>
        /// <param name="statusYellow">繁忙图标。</param>
        /// <param name="statusGrey">维护图标。</param>
        /// <param name="statusRed">爆满图标。</param>
        public void Initialize(LoginModule module, Sprite statusGreen, Sprite statusYellow, Sprite statusGrey,
            Sprite statusRed)
        {
            m_Module = module;
            m_StatusGreen = statusGreen;
            m_StatusYellow = statusYellow;
            m_StatusGrey = statusGrey;
            m_StatusRed = statusRed;
            BuildUI();
            Hide();
        }

        /// <summary>显示纯文本消息。</summary>
        /// <param name="title">标题。</param>
        /// <param name="content">内容。</param>
        public void ShowMessage(string title, string content)
        {
            PrepareMessage(title, content);
            SetLink(string.Empty);
            SetConfirm(false, null);
            ShowRoot();
        }

        /// <summary>显示带可选外部链接的协议内容。</summary>
        /// <param name="title">标题。</param>
        /// <param name="content">内容。</param>
        /// <param name="url">外部链接，允许为空。</param>
        public void ShowProtocol(string title, string content, string url)
        {
            PrepareMessage(title, content);
            SetLink(url);
            SetConfirm(false, null);
            ShowRoot();
        }

        /// <summary>显示二次确认弹窗。</summary>
        /// <param name="title">标题。</param>
        /// <param name="content">内容。</param>
        /// <param name="onConfirm">确认回调。</param>
        public void ShowConfirm(string title, string content, Run onConfirm)
        {
            PrepareMessage(title, content);
            SetLink(string.Empty);
            SetConfirm(true, onConfirm);
            ShowRoot();
        }

        /// <summary>显示区服列表。</summary>
        /// <param name="title">标题。</param>
        public void ShowServerList(string title)
        {
            m_TitleText.text = title;
            m_MessageText.gameObject.SetActive(false);
            m_ServerListRoot.gameObject.SetActive(true);
            m_ScrollRect.content = m_ServerListRoot;
            SetLink(string.Empty);
            SetConfirm(false, null);
            RefreshServerRows();
            ShowRoot();
        }

        /// <summary>关闭弹窗。</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>创建遮罩、米色主体、滚动区与按钮。</summary>
        void BuildUI()
        {
            bool hasStaticLayout = m_PanelRect != null;
            if (hasStaticLayout)
            {
                WireCallbacks();
                return;
            }

            RectTransform rect = transform as RectTransform;
            LoginUIUtility.Stretch(rect);

            Image overlay = LoginUIUtility.CreateImage("Overlay", transform, LoginUITheme.OVERLAY_COLOR,
                LoginUIUtility.GetWhiteSprite(), Image.Type.Simple);
            overlay.raycastTarget = true;
            LoginUIUtility.Stretch(overlay.rectTransform);
            Button overlayButton = overlay.gameObject.AddComponent<Button>();
            overlayButton.targetGraphic = overlay;
            overlayButton.transition = Selectable.Transition.None;
            overlayButton.onClick.AddListener(Hide);
            m_OverlayButton = overlayButton;

            Sprite panelSprite = LoginUIUtility.GetRoundedSprite(24);
            Image panel = LoginUIUtility.CreateImage("Panel", transform, LoginUITheme.MODAL_BG_COLOR, panelSprite,
                Image.Type.Sliced);
            panel.raycastTarget = true;
            Outline panelOutline = panel.gameObject.AddComponent<Outline>();
            panelOutline.effectColor = LoginUITheme.MODAL_OUTLINE_COLOR;
            panelOutline.effectDistance = new Vector2(3f, -3f);
            m_PanelRect = panel.rectTransform;
            m_PanelRect.anchorMin = new Vector2(0.5f, 0.5f);
            m_PanelRect.anchorMax = new Vector2(0.5f, 0.5f);
            m_PanelRect.pivot = new Vector2(0.5f, 0.5f);
            m_PanelRect.anchoredPosition = Vector2.zero;
            m_PanelRect.sizeDelta = new Vector2(1000f, 760f);
            Button panelButton = panel.gameObject.AddComponent<Button>();
            panelButton.targetGraphic = panel;
            panelButton.transition = Selectable.Transition.None;

            m_TitleText = LoginUIUtility.CreateText("Title", panel.transform, string.Empty, 36,
                LoginUITheme.MODAL_TEXT_COLOR, TextAnchor.MiddleCenter);
            m_TitleText.fontStyle = FontStyles.Bold;
            RectTransform titleRect = m_TitleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -22f);
            titleRect.sizeDelta = new Vector2(-120f, 56f);

            Button closeButton = LoginUIUtility.CreateButton("Close", panel.transform, "×", 38,
                new Color(1f, 0.62f, 0.20f, 1f), Color.white, Hide);
            RectTransform closeRect = closeButton.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-18f, -14f);
            closeRect.sizeDelta = new Vector2(54f, 54f);
            m_CloseButton = closeButton;

            RectTransform viewport = LoginUIUtility.CreateRect("Viewport", panel.transform);
            RectMask2D mask = viewport.gameObject.AddComponent<RectMask2D>();
            mask.padding = Vector4.zero;
            viewport.anchorMin = new Vector2(0f, 0f);
            viewport.anchorMax = new Vector2(1f, 1f);
            viewport.offsetMin = new Vector2(46f, 96f);
            viewport.offsetMax = new Vector2(-46f, -88f);

            m_ScrollRect = viewport.gameObject.AddComponent<ScrollRect>();
            m_ScrollRect.horizontal = false;
            m_ScrollRect.vertical = true;
            m_ScrollRect.movementType = ScrollRect.MovementType.Clamped;
            m_ScrollRect.scrollSensitivity = 36f;
            m_ScrollRect.viewport = viewport;

            m_MessageText = LoginUIUtility.CreateText("Message", viewport, string.Empty, 25,
                LoginUITheme.MODAL_TEXT_COLOR, TextAnchor.UpperLeft);
            m_MessageText.lineSpacing = 1.3f;
            RectTransform messageRect = m_MessageText.rectTransform;
            messageRect.anchorMin = new Vector2(0f, 1f);
            messageRect.anchorMax = new Vector2(1f, 1f);
            messageRect.pivot = new Vector2(0.5f, 1f);
            messageRect.anchoredPosition = Vector2.zero;
            messageRect.sizeDelta = new Vector2(0f, 300f);
            messageRect.localScale = Vector3.one;
            ContentSizeFitter messageFitter = m_MessageText.gameObject.AddComponent<ContentSizeFitter>();
            messageFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            messageFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            m_ServerListRoot = LoginUIUtility.CreateRect("ServerList", viewport);
            m_ServerListRoot.anchorMin = new Vector2(0f, 1f);
            m_ServerListRoot.anchorMax = new Vector2(1f, 1f);
            m_ServerListRoot.pivot = new Vector2(0.5f, 1f);
            m_ServerListRoot.anchoredPosition = Vector2.zero;
            m_ServerListRoot.sizeDelta = Vector2.zero;

            GridLayoutGroup grid = m_ServerListRoot.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(430f, 96f);
            grid.spacing = new Vector2(18f, 18f);
            grid.padding = new RectOffset(12, 12, 12, 12);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            ContentSizeFitter listFitter = m_ServerListRoot.gameObject.AddComponent<ContentSizeFitter>();
            listFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            listFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            m_ActionRoot = LoginUIUtility.CreateHorizontalLayout("Actions", panel.transform, 18f,
                TextAnchor.MiddleCenter);
            m_ActionRoot.anchorMin = new Vector2(0.5f, 0f);
            m_ActionRoot.anchorMax = new Vector2(0.5f, 0f);
            m_ActionRoot.pivot = new Vector2(0.5f, 0f);
            m_ActionRoot.anchoredPosition = new Vector2(0f, 22f);
            m_ActionRoot.sizeDelta = new Vector2(680f, 58f);

            m_LinkButton = LoginUIUtility.CreateButton("Link", m_ActionRoot, "打开网页", 24,
                new Color(1f, 0.99f, 0.93f, 1f), LoginUITheme.MODAL_TEXT_COLOR, OnClickLink);
            LoginUIUtility.SetLayoutSize(m_LinkButton.GetComponent<RectTransform>(), 190f, 54f);

            m_CancelButton = LoginUIUtility.CreateButton("Cancel", m_ActionRoot, "取消", 24,
                new Color(1f, 0.99f, 0.93f, 1f), LoginUITheme.MODAL_TEXT_COLOR, Hide);
            LoginUIUtility.SetLayoutSize(m_CancelButton.GetComponent<RectTransform>(), 170f, 54f);

            m_ConfirmButton = LoginUIUtility.CreateButton("Confirm", m_ActionRoot, "确定", 24,
                LoginUITheme.MODAL_ROW_SELECTED_COLOR, LoginUITheme.MODAL_TEXT_COLOR, OnClickConfirm);
            LoginUIUtility.SetLayoutSize(m_ConfirmButton.GetComponent<RectTransform>(), 170f, 54f);

            StyleModalButton(m_LinkButton);
            StyleModalButton(m_CancelButton);
            StyleModalButton(m_ConfirmButton);
            m_ScrollRect.content = m_MessageText.rectTransform;
        }

        /// <summary>静态预制体已摆好结构时，只补遮罩、关闭与底部按钮的回调。</summary>
        void WireCallbacks()
        {
            bool hasOverlay = m_OverlayButton != null;
            if (hasOverlay)
            {
                m_OverlayButton.onClick.AddListener(Hide);
            }

            bool hasClose = m_CloseButton != null;
            if (hasClose)
            {
                m_CloseButton.onClick.AddListener(Hide);
            }

            bool hasLink = m_LinkButton != null;
            if (hasLink)
            {
                m_LinkButton.onClick.AddListener(OnClickLink);
            }

            bool hasCancel = m_CancelButton != null;
            if (hasCancel)
            {
                m_CancelButton.onClick.AddListener(Hide);
            }

            bool hasConfirm = m_ConfirmButton != null;
            if (hasConfirm)
            {
                m_ConfirmButton.onClick.AddListener(OnClickConfirm);
            }
        }

        /// <summary>给弹窗按钮文字加粗并加描边。</summary>
        /// <param name="button">目标按钮。</param>
        void StyleModalButton(Button button)
        {
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            bool hasLabel = label != null;
            if (hasLabel)
            {
                label.fontStyle = FontStyles.Bold;
                LoginUIUtility.AddOutline(label, new Color(1f, 0.96f, 0.84f, 0.75f), 1.5f);
            }
        }

        /// <summary>准备文本内容并切换视图。</summary>
        /// <param name="title">标题。</param>
        /// <param name="content">内容。</param>
        void PrepareMessage(string title, string content)
        {
            m_TitleText.text = title;
            m_MessageText.text = content;
            m_MessageText.gameObject.SetActive(true);
            m_ServerListRoot.gameObject.SetActive(false);
            m_ScrollRect.content = m_MessageText.rectTransform;

            Canvas.ForceUpdateCanvases();
            RectTransform messageRect = m_MessageText.rectTransform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(messageRect);
        }

        /// <summary>刷新区服行。</summary>
        void RefreshServerRows()
        {
            ClearServerRows();

            bool hasModule = m_Module != null;
            bool hasTemplate = m_ServerRowTemplate != null;
            if (!hasModule)
            {
                return;
            }

            if (!hasTemplate)
            {
                STLogger.LogError("[Login] LoginModalView 缺少 ServerRowTemplate，无法生成区服列表。");
                return;
            }

            List<LoginServerInfo> servers = m_TempServers;
            m_Module.GetServers(servers);
            int selectedServerID = m_Module.selectedServerId;
            for (int i = 0; i < servers.Count; ++i)
            {
                LoginServerInfo server = servers[i];
                bool isSelected = (server.id == selectedServerID);

                GameObject rowObject = Object.Instantiate(m_ServerRowTemplate.gameObject, m_ServerListRoot);
                rowObject.name = "ServerRow";
                rowObject.SetActive(true);
                LoginServerRow row = rowObject.GetComponent<LoginServerRow>();
                row.Initialize(m_Module, server, isSelected, OnServerSelected, m_StatusGreen, m_StatusYellow,
                    m_StatusGrey, m_StatusRed);
            }

            Canvas.ForceUpdateCanvases();
            RectTransform listRect = m_ServerListRoot;
            LayoutRebuilder.ForceRebuildLayoutImmediate(listRect);
            m_ScrollRect.verticalNormalizedPosition = 1f;
        }

        /// <summary>清空已生成的区服行，保留静态模板。</summary>
        void ClearServerRows()
        {
            int childCount = m_ServerListRoot.childCount;
            for (int i = childCount - 1; i >= 0; --i)
            {
                Transform child = m_ServerListRoot.GetChild(i);
                bool isTemplate = (m_ServerRowTemplate != null && child == m_ServerRowTemplate.transform);
                if (isTemplate)
                {
                    continue;
                }

                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
        }

        /// <summary>区服选择完成。</summary>
        void OnServerSelected()
        {
            Hide();
        }

        /// <summary>设置外部链接按钮。</summary>
        /// <param name="url">外部链接。</param>
        void SetLink(string url)
        {
            string safeUrl = url;
            bool isUrlNull = safeUrl == null;
            if (isUrlNull)
            {
                safeUrl = string.Empty;
            }

            m_LinkUrl = safeUrl;
            bool hasUrl = !string.IsNullOrEmpty(m_LinkUrl);
            m_LinkButton.gameObject.SetActive(hasUrl);
        }

        /// <summary>设置确认按钮与回调。</summary>
        /// <param name="isConfirm">是否显示确认按钮。</param>
        /// <param name="onConfirm">确认回调。</param>
        void SetConfirm(bool isConfirm, Run onConfirm)
        {
            m_ConfirmAction = onConfirm;
            m_CancelButton.gameObject.SetActive(isConfirm);
            m_ConfirmButton.gameObject.SetActive(isConfirm);

            bool hasAction = onConfirm != null;
            if (isConfirm && !hasAction)
            {
                m_ConfirmButton.gameObject.SetActive(false);
            }
        }

        /// <summary>显示根节点并置顶。</summary>
        void ShowRoot()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        /// <summary>点击外部链接。</summary>
        void OnClickLink()
        {
            bool isUrlEmpty = string.IsNullOrEmpty(m_LinkUrl);
            if (isUrlEmpty)
            {
                return;
            }

            Application.OpenURL(m_LinkUrl);
        }

        /// <summary>点击确定。</summary>
        void OnClickConfirm()
        {
            Run action = m_ConfirmAction;
            Hide();
            bool hasAction = action != null;
            if (hasAction)
            {
                action();
            }
        }
    }
}
