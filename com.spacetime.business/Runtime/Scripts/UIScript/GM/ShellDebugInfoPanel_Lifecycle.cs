using ST.Core.Logging;
using UnityEngine;

namespace ST.Business.GM
{
    /// <summary>调试信息面板生命周期部分，处理按钮监听与性能采样。</summary>
    public partial class ShellDebugInfoPanel
    {
        /// <summary>面板创建时缓存画布并绑定隐藏按钮。</summary>
        protected override void OnCreate()
        {
            m_Canvas = canvas;

            bool hasOpenButton = m_OpenButton != null;
            if (hasOpenButton)
            {
                m_OpenButton.onClick.AddListener(OnClickGm);
            }
        }

        /// <summary>面板打开时立即刷新一次内容。</summary>
        /// <param name="args">打开参数。</param>
        protected override void OnOpen(object[] args)
        {
            RefreshContent();
            STLogger.LogInfo("[GM] 调试信息面板已打开");
        }

        /// <summary>面板销毁时移除隐藏按钮监听。</summary>
        protected override void OnDispose()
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
