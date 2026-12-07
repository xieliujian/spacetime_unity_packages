using UnityEngine;
using UnityEngine.EventSystems;

namespace ST.Business.Login
{
    /// <summary>按钮按下与悬停时的轻量缩放反馈，不依赖 DOTween。</summary>
    public class LoginButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        RectTransform m_Target; // 需要缩放的节点
        Vector3 m_NormalScale = Vector3.one; // 初始缩放
        float m_HoverScale = 1.03f; // 悬停缩放
        float m_PressedScale = 0.97f; // 按下缩放
        bool m_IsHovered; // 是否处于悬停状态

        /// <summary>绑定缩放目标。</summary>
        /// <param name="target">目标节点。</param>
        public void Initialize(RectTransform target)
        {
            m_Target = target;
            bool hasTarget = m_Target != null;
            if (hasTarget)
            {
                m_NormalScale = m_Target.localScale;
            }
        }

        /// <summary>指针进入时放大。</summary>
        /// <param name="eventData">指针事件数据。</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            m_IsHovered = true;
            ApplyScale(m_HoverScale);
        }

        /// <summary>指针离开时恢复。</summary>
        /// <param name="eventData">指针事件数据。</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            m_IsHovered = false;
            ApplyScale(1f);
        }

        /// <summary>按下时缩小。</summary>
        /// <param name="eventData">指针事件数据。</param>
        public void OnPointerDown(PointerEventData eventData)
        {
            ApplyScale(m_PressedScale);
        }

        /// <summary>抬起时恢复到悬停或初始尺寸。</summary>
        /// <param name="eventData">指针事件数据。</param>
        public void OnPointerUp(PointerEventData eventData)
        {
            float scale = 1f;
            if (m_IsHovered)
            {
                scale = m_HoverScale;
            }

            ApplyScale(scale);
        }

        /// <summary>静态预制体未调用 Initialize 时，用自身矩形作为缩放目标。</summary>
        void Awake()
        {
            bool isTargetNull = m_Target == null;
            if (!isTargetNull)
            {
                return;
            }

            m_Target = transform as RectTransform;
            bool hasTarget = m_Target != null;
            if (hasTarget)
            {
                m_NormalScale = m_Target.localScale;
            }
        }

        /// <summary>禁用时恢复初始尺寸。</summary>
        void OnDisable()
        {
            m_IsHovered = false;
            ApplyScale(1f);
        }

        /// <summary>写入缩放比例。</summary>
        /// <param name="ratio">相对初始尺寸的比例。</param>
        void ApplyScale(float ratio)
        {
            bool isTargetNull = m_Target == null;
            if (isTargetNull)
            {
                return;
            }

            Vector3 scale = m_NormalScale * ratio;
            m_Target.localScale = scale;
        }
    }
}
