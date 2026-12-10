#pragma warning disable 618 // ScreenOrientation.Unknown 用作所有朝向的哨兵值。
using UnityEngine;

namespace ST.Core.UI
{
    /// <summary>
    /// 允许指定的 UI 子节点扩展进刘海或挖孔区域，常用于全屏背景和通栏底图。
    /// <para>
    /// 该组件会接管自身 RectTransform 的左右偏移；需要保留上下偏移时勾选 m_PreserveVerticalOffsets。
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class UIBreakSafeArea : MonoBehaviour
    {
        /// <summary>是否允许向左扩展进刘海区域。</summary>
        [SerializeField]
        bool m_ApplyLeft = true;
        /// <summary>是否允许向右扩展进刘海区域。</summary>
        [SerializeField]
        bool m_ApplyRight = true;
        /// <summary>左侧扩展生效的朝向，Unknown 表示所有朝向。</summary>
        [SerializeField]
        ScreenOrientation m_ApplyLeftOrientation;
        /// <summary>右侧扩展生效的朝向，Unknown 表示所有朝向。</summary>
        [SerializeField]
        ScreenOrientation m_ApplyRightOrientation;
        /// <summary>刷新时是否保留原有上下偏移。</summary>
        [SerializeField]
        bool m_PreserveVerticalOffsets;

        /// <summary>当前节点所属的 Canvas，用于把像素内缩换算成本地坐标。</summary>
        Canvas m_Canvas;

        /// <summary>左右偏移刷新后触发的回调，供依赖自身尺寸的界面重新布局。</summary>
        public Run OnRectSizeChanged { get; set; }

        /// <summary>
        /// 根据当前刘海内缩刷新自身左右偏移。
        /// </summary>
        public void Refresh()
        {
            RectTransform rectTransform = transform as RectTransform;
            if (rectTransform == null)
                return;

            int offset = GetOffsetX();
            bool applyLeft = m_ApplyLeft && IsOrientationMatched(m_ApplyLeftOrientation);
            bool applyRight = m_ApplyRight && IsOrientationMatched(m_ApplyRightOrientation);
            float maxY = m_PreserveVerticalOffsets ? rectTransform.offsetMax.y : 0f;
            float minY = m_PreserveVerticalOffsets ? rectTransform.offsetMin.y : 0f;
            float maxX = applyRight ? offset : 0f;
            float minX = applyLeft ? -offset : 0f;

            rectTransform.offsetMax = new Vector2(maxX, maxY);
            rectTransform.offsetMin = new Vector2(minX, minY);

            Run callback = OnRectSizeChanged;
            if (callback != null)
            {
                ERunner.Run(callback);
            }
        }

        /// <summary>初始化 Canvas 缓存并应用一次偏移。</summary>
        void Awake()
        {
            m_Canvas = GetComponentInParent<Canvas>();
            Refresh();
        }

        /// <summary>启用时按当前屏幕状态重新应用偏移。</summary>
        void OnEnable()
        {
            Refresh();
        }

        /// <summary>
        /// 获取当前节点所在 Canvas 的水平内缩值。
        /// </summary>
        /// <returns>Canvas 本地坐标下的水平内缩值。</returns>
        int GetOffsetX()
        {
            Canvas canvas = m_Canvas;
            if (canvas == null)
            {
                canvas = GetComponentInParent<Canvas>();
                m_Canvas = canvas;
            }

            int result = UIScreenAdapter.GetOffsetX(canvas);
            return result;
        }

        /// <summary>
        /// 判断配置的朝向是否与当前屏幕朝向匹配。
        /// </summary>
        /// <param name="targetOrientation">配置的目标朝向，Unknown 表示所有朝向。</param>
        /// <returns>需要应用该侧偏移时返回 true。</returns>
        bool IsOrientationMatched(ScreenOrientation targetOrientation)
        {
            bool isUnknown = targetOrientation == ScreenOrientation.Unknown;
            bool isMatched = targetOrientation == UIScreenAdapter.orientation;
            bool result = isUnknown || isMatched;
            return result;
        }
    }
}
