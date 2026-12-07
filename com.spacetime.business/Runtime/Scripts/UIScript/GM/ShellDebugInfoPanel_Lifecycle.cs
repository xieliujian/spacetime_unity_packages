using UnityEngine;

namespace ST.Business.GM
{
    /// <summary>调试信息面板生命周期部分，处理按钮监听与性能采样。</summary>
    public partial class ShellDebugInfoPanel
    {
        /// <summary>初始化隐藏按钮监听。</summary>
        void Awake()
        {
            m_Canvas = GetComponent<Canvas>();

            bool hasOpenButton = m_OpenButton != null;
            if (hasOpenButton)
            {
                m_OpenButton.onClick.AddListener(OnClickGm);
            }
        }

        /// <summary>面板启用时立即刷新一次内容。</summary>
        void OnEnable()
        {
            RefreshContent();
        }

        /// <summary>销毁时移除隐藏按钮监听。</summary>
        void OnDestroy()
        {
            bool hasOpenButton = m_OpenButton != null;
            if (hasOpenButton)
            {
                m_OpenButton.onClick.RemoveListener(OnClickGm);
            }
        }

        /// <summary>采样帧率并按固定间隔刷新调试信息。</summary>
        void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            bool isDeltaTimeInvalid = deltaTime <= 0f;
            if (isDeltaTimeInvalid)
            {
                return;
            }

            m_FpsFrameCount++;
            m_FpsTimer += deltaTime;

            bool isTimeToRefresh = m_FpsTimer >= REFRESH_INTERVAL;
            if (!isTimeToRefresh)
            {
                return;
            }

            m_Fps = m_FpsFrameCount / m_FpsTimer;
            m_FpsTimer = 0f;
            m_FpsFrameCount = 0;
            RefreshContent();
        }
    }
}
