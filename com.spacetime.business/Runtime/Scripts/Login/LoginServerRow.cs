using ST.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Business.Login
{
    /// <summary>区服选择弹窗中的单行区服按钮。</summary>
    public class LoginServerRow : MonoBehaviour
    {
        LoginModule m_Module; // 登录模块
        LoginServerInfo m_ServerInfo; // 当前区服数据
        Run m_OnSelected; // 选择完成回调
        Image m_Background; // 行底色

        /// <summary>创建区服行并绑定点击事件。</summary>
        /// <param name="module">登录模块。</param>
        /// <param name="serverInfo">区服数据。</param>
        /// <param name="isSelected">是否为当前选中区服。</param>
        /// <param name="onSelected">选择完成回调。</param>
        public void Initialize(LoginModule module, LoginServerInfo serverInfo, bool isSelected, Run onSelected)
        {
            m_Module = module;
            m_ServerInfo = serverInfo;
            m_OnSelected = onSelected;
            BuildUI(isSelected);
        }

        /// <summary>构建行内文本、状态点与按钮。</summary>
        /// <param name="isSelected">是否为当前选中区服。</param>
        void BuildUI(bool isSelected)
        {
            Color backgroundColor = isSelected
                ? new Color(0.24f, 0.32f, 0.44f, 0.95f)
                : new Color(0.13f, 0.17f, 0.24f, 0.95f);
            Sprite sprite = LoginUIUtility.GetRoundedSprite(12);
            m_Background = LoginUIUtility.CreateImage("Background", transform, backgroundColor, sprite,
                Image.Type.Sliced);
            m_Background.raycastTarget = true;
            LoginUIUtility.Stretch(m_Background.rectTransform);

            Button button = m_Background.gameObject.AddComponent<Button>();
            button.targetGraphic = m_Background;
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(OnClick);

            Image dot = LoginUIUtility.CreateImage("StateDot", transform, GetStateColor(),
                LoginUIUtility.GetCircleSprite(), Image.Type.Simple);
            RectTransform dotRect = dot.rectTransform;
            dotRect.anchorMin = new Vector2(0f, 0.5f);
            dotRect.anchorMax = new Vector2(0f, 0.5f);
            dotRect.pivot = new Vector2(0.5f, 0.5f);
            dotRect.anchoredPosition = new Vector2(34f, 0f);
            dotRect.sizeDelta = new Vector2(16f, 16f);

            string serverName = m_ServerInfo.name;
            Text nameText = LoginUIUtility.CreateText("Name", transform, serverName, 24,
                LoginUITheme.TEXT_PRIMARY, TextAnchor.MiddleLeft);
            RectTransform nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(0.68f, 1f);
            nameRect.offsetMin = new Vector2(56f, 0f);
            nameRect.offsetMax = new Vector2(0f, 0f);

            string stateText = GetStateText();
            Text stateLabel = LoginUIUtility.CreateText("State", transform, stateText, 19,
                GetStateColor(), TextAnchor.MiddleRight);
            RectTransform stateRect = stateLabel.rectTransform;
            stateRect.anchorMin = new Vector2(0.68f, 0f);
            stateRect.anchorMax = new Vector2(1f, 1f);
            stateRect.offsetMin = new Vector2(0f, 0f);
            stateRect.offsetMax = new Vector2(-26f, 0f);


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

        /// <summary>读取区服状态颜色。</summary>
        /// <returns>状态点颜色。</returns>
        Color GetStateColor()
        {
            int loadStateValue = m_ServerInfo.loadState;
            Color color = LoginUITheme.STATUS_SMOOTH;
            if (loadStateValue == (int)LoginServerLoadState.Busy)
            {
                color = LoginUITheme.STATUS_BUSY;
            }
            else if (loadStateValue == (int)LoginServerLoadState.Maintenance)
            {
                color = LoginUITheme.STATUS_MAINTENANCE;
            }

            return color;
        }

        /// <summary>读取区服状态文本。</summary>
        /// <returns>状态文本。</returns>
        string GetStateText()
        {
            int loadStateValue = m_ServerInfo.loadState;
            string text = "流畅";
            if (loadStateValue == (int)LoginServerLoadState.Busy)
            {
                text = "繁忙";
            }
            else if (loadStateValue == (int)LoginServerLoadState.Maintenance)
            {
                text = "维护中";
            }

            return text;
        }
    }
}