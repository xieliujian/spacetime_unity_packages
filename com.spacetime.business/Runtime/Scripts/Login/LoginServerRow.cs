using ST.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Business.Login
{
    /// <summary>区服选择弹窗中的单行区服按钮，使用米色底、棕色文字和状态图标。</summary>
    public class LoginServerRow : MonoBehaviour
    {
        LoginModule m_Module; // 登录模块
        LoginServerInfo m_ServerInfo; // 当前区服数据
        Run m_OnSelected; // 选择完成回调
        [SerializeField]
        Sprite m_StatusGreen; // 流畅图标
        [SerializeField]
        Sprite m_StatusYellow; // 繁忙图标
        [SerializeField]
        Sprite m_StatusGrey; // 维护图标
        [SerializeField]
        Sprite m_StatusRed; // 爆满图标
        [SerializeField]
        Image m_Background; // 行底色

        [SerializeField]
        Button m_RowButton; // 行按钮

        [SerializeField]
        Image m_StateIcon; // 状态图标

        [SerializeField]
        TextMeshProUGUI m_NameText; // 区服名称

        /// <summary>创建区服行并绑定点击事件。</summary>
        /// <param name="module">登录模块。</param>
        /// <param name="serverInfo">区服数据。</param>
        /// <param name="isSelected">是否为当前选中区服。</param>
        /// <param name="onSelected">选择完成回调。</param>
        /// <param name="statusGreen">流畅图标。</param>
        /// <param name="statusYellow">繁忙图标。</param>
        /// <param name="statusGrey">维护图标。</param>
        /// <param name="statusRed">爆满图标。</param>
        public void Initialize(LoginModule module, LoginServerInfo serverInfo, bool isSelected, Run onSelected,
            Sprite statusGreen, Sprite statusYellow, Sprite statusGrey, Sprite statusRed)
        {
            m_Module = module;
            m_ServerInfo = serverInfo;
            m_OnSelected = onSelected;
            m_StatusGreen = statusGreen;
            m_StatusYellow = statusYellow;
            m_StatusGrey = statusGrey;
            m_StatusRed = statusRed;
            BuildUI(isSelected);
        }

        /// <summary>构建行内文本、状态图标与按钮。</summary>
        /// <param name="isSelected">是否为当前选中区服。</param>
        void BuildUI(bool isSelected)
        {
            bool hasStaticLayout = m_Background != null;
            if (hasStaticLayout)
            {
                ApplyLayout(isSelected);
                return;
            }

            Color backgroundColor = isSelected
                ? LoginUITheme.MODAL_ROW_SELECTED_COLOR
                : LoginUITheme.MODAL_ROW_COLOR;
            Sprite sprite = LoginUIUtility.GetRoundedSprite(18);
            m_Background = LoginUIUtility.CreateImage("Background", transform, backgroundColor, sprite,
                Image.Type.Sliced);
            m_Background.raycastTarget = true;
            LoginUIUtility.Stretch(m_Background.rectTransform);

            Outline outline = m_Background.gameObject.AddComponent<Outline>();
            outline.effectColor = LoginUITheme.MODAL_OUTLINE_COLOR;
            outline.effectDistance = new Vector2(2f, -2f);

            Button button = m_Background.gameObject.AddComponent<Button>();
            button.targetGraphic = m_Background;
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(OnClick);
            m_RowButton = button;

            Sprite statusSprite = GetStatusSprite();
            bool hasStatusSprite = statusSprite != null;
            if (hasStatusSprite)
            {
                Image dot = LoginUIUtility.CreateImage("StateDot", transform, Color.white, statusSprite,
                    Image.Type.Simple);
                dot.preserveAspect = true;
                RectTransform dotRect = dot.rectTransform;
                dotRect.anchorMin = new Vector2(0f, 0.5f);
                dotRect.anchorMax = new Vector2(0f, 0.5f);
                dotRect.pivot = new Vector2(0.5f, 0.5f);
                dotRect.anchoredPosition = new Vector2(36f, 0f);
                dotRect.sizeDelta = new Vector2(26f, 26f);
                m_StateIcon = dot;
            }

            string serverName = m_ServerInfo.name;
            TextMeshProUGUI nameText = LoginUIUtility.CreateText("Name", transform, serverName, 27,
                LoginUITheme.MODAL_TEXT_COLOR, TextAnchor.MiddleLeft);
            nameText.fontStyle = FontStyles.Bold;
            RectTransform nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.offsetMin = new Vector2(64f, 0f);
            nameRect.offsetMax = new Vector2(-24f, 0f);
            m_NameText = nameText;
        }

        /// <summary>静态预制体已摆好行结构时，只刷新底色、状态图标、名称与点击回调。</summary>
        /// <param name="isSelected">是否为当前选中区服。</param>
        void ApplyLayout(bool isSelected)
        {
            Color backgroundColor = isSelected
                ? LoginUITheme.MODAL_ROW_SELECTED_COLOR
                : LoginUITheme.MODAL_ROW_COLOR;
            m_Background.color = backgroundColor;

            Sprite statusSprite = GetStatusSprite();
            bool hasStateIcon = m_StateIcon != null;
            if (hasStateIcon)
            {
                m_StateIcon.sprite = statusSprite;
                bool hasStatusSprite = statusSprite != null;
                m_StateIcon.enabled = hasStatusSprite;
            }

            bool hasNameText = m_NameText != null;
            if (hasNameText)
            {
                m_NameText.text = m_ServerInfo.name;
            }

            bool hasButton = m_RowButton != null;
            if (hasButton)
            {
                m_RowButton.onClick.AddListener(OnClick);
            }
        }

        /// <summary>点击后写入选中区服并关闭弹窗。</summary>
        void OnClick()
        {
            bool hasModule = m_Module != null;
            bool hasServer = m_ServerInfo != null;
            if (!hasModule || !hasServer)
            {
                return;
            }

            int serverID = m_ServerInfo.id;
            m_Module.SelectServer(serverID);

            Run callback = m_OnSelected;
            bool hasCallback = callback != null;
            if (hasCallback)
            {
                callback();
            }
        }

        /// <summary>按区服状态读取图标。</summary>
        /// <returns>状态图标。</returns>
        Sprite GetStatusSprite()
        {
            int loadStateValue = m_ServerInfo.loadState;
            Sprite sprite = m_StatusGreen;
            if (loadStateValue == (int)LoginServerLoadState.Busy)
            {
                sprite = m_StatusYellow;
            }
            else if (loadStateValue == (int)LoginServerLoadState.Maintenance)
            {
                sprite = m_StatusGrey;
            }
            else if (loadStateValue == 3)
            {
                sprite = m_StatusRed;
            }

            return sprite;
        }
    }
}