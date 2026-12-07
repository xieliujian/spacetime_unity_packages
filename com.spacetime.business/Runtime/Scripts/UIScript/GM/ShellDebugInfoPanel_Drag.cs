using UnityEngine;
using UnityEngine.EventSystems;

namespace ST.Business.GM
{
    /// <summary>调试信息面板拖动部分，按画布缩放换算拖拽位移。</summary>
    public partial class ShellDebugInfoPanel : IDragHandler
    {
        /// <summary>拖动面板根节点。</summary>
        /// <param name="eventData">拖拽事件数据。</param>
        public void OnDrag(PointerEventData eventData)
        {
            bool hasPanelRoot = m_PanelRoot != null;
            bool hasCanvas = m_Canvas != null;
            if (!hasPanelRoot || !hasCanvas)
            {
                return;
            }

            float scaleFactor = m_Canvas.scaleFactor;
            bool isScaleFactorInvalid = scaleFactor <= 0f;
            if (isScaleFactorInvalid)
            {
                return;
            }

            Vector2 deltaPosition = eventData.delta / scaleFactor;
            m_PanelRoot.anchoredPosition += deltaPosition;
        }
    }
}
