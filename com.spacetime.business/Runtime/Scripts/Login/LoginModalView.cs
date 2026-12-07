using System.Collections.Generic;
using ST.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Business.Login
{
    /// <summary>
    /// 登录界面通用弹窗，支持文本消息、区服列表与二次确认。
    /// </summary>
    public class LoginModalView : MonoBehaviour
    {
        LoginModule m_Module; // 登录模块
        RectTransform m_PanelRect; // 弹窗主体
        Text m_TitleText; // 标题
        Text m_MessageText; // 消息内容
        RectTransform m_ServerListRoot; // 区服列表容器
        ScrollRect m_ScrollRect; // 内容滚动区
        RectTransform m_ActionRoot; // 底部按钮容器
        Button m_LinkButton; // 打开网页按钮
        Button m_CancelButton; // 取消按钮
        Button m_ConfirmButton; // 确定按钮
        Run m_ConfirmAction; // 确认回调
        string m_LinkUrl; // 当前链接
        readonly List<LoginServerInfo> m_TempServers = new List<LoginServerInfo>(8); // 区服列表临时容器

        /// <summary>绑定登录模块并创建弹窗结构。</summary>
        /// <param name="module">登录模块。</param>
        public void Initialize(LoginModule module)
        {
            m_Module = module;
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

        /// <summary>创建遮罩、主体、滚动区与按钮。</summary>
        void BuildUI()
        {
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

            Sprite panelSprite = LoginUIUtility.GetRoundedSprite(22);
            Image panel = LoginUIUtility.CreateImage("Panel", transform, LoginUITheme.PANEL_COLOR, panelSprite,
                Image.Type.Sliced);
            panel.raycastTarget = true;
            m_PanelRect = panel.rectTransform;
            m_PanelRect.anchorMin = new Vector2(0.5f, 0.5f);
            m_PanelRect.anchorMax = new Vector2(0.5f, 0.5f);
            m_PanelRect.pivot = new Vector2(0.5f, 0.5f);
            m_PanelRect.anchoredPosition = Vector2.zero;
            m_PanelRect.sizeDelta = new Vector2(800f, 660f);
            Button panelButton = panel.gameObject.AddComponent<Button>();
            panelButton.targetGraphic = panel;
            panelButton.transition = Selectable.Transition.None;

            m_TitleText = LoginUIUtility.CreateText("Title", panel.transform, string.Empty,
                LoginUITheme.MODAL_TITLE_FONT_SIZE, LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleCenter);
            RectTransform titleRect = m_TitleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -26f);
            titleRect.sizeDelta = new Vector2(-100f, 54f);

            Button closeButton = LoginUIUtility.CreateButton("Close", panel.transform, "×",
                LoginUITheme.MODAL_TITLE_FONT_SIZE, new Color(1f, 1f, 1f, 0.08f),
                LoginUITheme.TEXT_SECONDARY, Hide);
            RectTransform closeRect = closeButton.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-20f, -18f);
            closeRect.sizeDelta = new Vector2(48f, 48f);

            RectTransform viewport = LoginUIUtility.CreateRect("Viewport", panel.transform);
            RectMask2D mask = viewport.gameObject.AddComponent<RectMask2D>();
            mask.padding = Vector4.zero;
            viewport.anchorMin = new Vector2(0f, 0f);
            viewport.anchorMax = new Vector2(1f, 1f);
            viewport.offsetMin = new Vector2(42f, 112f);
            viewport.offsetMax = new Vector2(-42f, -96f);

            m_ScrollRect = viewport.gameObject.AddComponent<ScrollRect>();
            m_ScrollRect.horizontal = false;
            m_ScrollRect.vertical = true;
            m_ScrollRect.movementType = ScrollRect.MovementType.Clamped;
            m_ScrollRect.scrollSensitivity = 36f;
            m_ScrollRect.viewport = viewport;

            m_MessageText = LoginUIUtility.CreateText("Message", viewport, string.Empty,
                LoginUITheme.MODAL_CONTENT_FONT_SIZE, LoginUITheme.TEXT_SECONDARY, TextAnchor.UpperLeft);
            m_MessageText.lineSpacing = 1.25f;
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
            VerticalLayoutGroup listLayout = m_ServerListRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 12f;
            listLayout.padding = new RectOffset(0, 0, 0, 12);
            listLayout.childAlignment = TextAnchor.UpperCenter;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;
            ContentSizeFitter listFitter = m_ServerListRoot.gameObject.AddComponent<ContentSizeFitter>();
            listFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            listFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            m_ActionRoot = LoginUIUtility.CreateHorizontalLayout("Actions", panel.transform, 18f,
                TextAnchor.MiddleCenter);
            m_ActionRoot.anchorMin = new Vector2(0.5f, 0f);
            m_ActionRoot.anchorMax = new Vector2(0.5f, 0f);
            m_ActionRoot.pivot = new Vector2(0.5f, 0f);
            m_ActionRoot.anchoredPosition = new Vector2(0f, 28f);
            m_ActionRoot.sizeDelta = new Vector2(620f, 58f);

            m_LinkButton = LoginUIUtility.CreateButton("Link", m_ActionRoot, "打开网页", 22,
                LoginUITheme.SECONDARY_BUTTON_COLOR, LoginUITheme.TEXT_PRIMARY, OnClickLink);
            LoginUIUtility.SetLayoutSize(m_LinkButton.GetComponent<RectTransform>(), 180f, 54f);

            m_CancelButton = LoginUIUtility.CreateButton("Cancel", m_ActionRoot, "取消", 22,
                LoginUITheme.SECONDARY_BUTTON_COLOR, LoginUITheme.TEXT_PRIMARY, Hide);
            LoginUIUtility.SetLayoutSize(m_CancelButton.GetComponent<RectTransform>(), 160f, 54f);

            m_ConfirmButton = LoginUIUtility.CreateButton("Confirm", m_ActionRoot, "确定", 22,
                LoginUITheme.BUTTON_COLOR, new Color(0.18f, 0.12f, 0.04f, 1f), OnClickConfirm);
            LoginUIUtility.SetLayoutSize(m_ConfirmButton.GetComponent<RectTransform>(), 160f, 54f);

            m_ScrollRect.content = m_MessageText.rectTransform;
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
            int childCount = m_ServerListRoot.childCount;
            for (int i = childCount - 1; i >= 0; --i)
            {
                Transform child = m_ServerListRoot.GetChild(i);
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }

            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            List<LoginServerInfo> servers = m_TempServers;
            m_Module.GetServers(servers);
            int selectedServerID = m_Module.selectedServerId;
            for (int i = 0; i < servers.Count; ++i)
            {
                LoginServerInfo server = servers[i];
                bool isSelected = (server.id == selectedServerID);

                GameObject rowObject = new GameObject("ServerRow", typeof(RectTransform), typeof(LoginServerRow));
                int layer = m_ServerListRoot.gameObject.layer;
                rowObject.layer = layer;
                rowObject.transform.SetParent(m_ServerListRoot, false);
                LoginServerRow row = rowObject.GetComponent<LoginServerRow>();
                row.Initialize(m_Module, server, isSelected, OnServerSelected);

                LayoutElement layoutElement = rowObject.AddComponent<LayoutElement>();
                layoutElement.preferredHeight = LoginDefine.SERVER_ROW_HEIGHT;
                layoutElement.minHeight = LoginDefine.SERVER_ROW_HEIGHT;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(m_ServerListRoot);
            m_ScrollRect.verticalNormalizedPosition = 1f;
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