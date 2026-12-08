using System;
using System.Collections.Generic;
using ST.Core;
using ST.Core.Logging;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 面板使用的简化列表滚动组件。
    /// <para>
    /// 兼容参考工程 GMBoxPanel 预制体的序列化字段。当前实现按固定行高直接摆放列表项，
    /// 不包含参考工程的缓存回收、补间和分帧创建逻辑，后续可以在保持接口不变的前提下替换实现。
    /// </para>
    /// </summary>
    [AddComponentMenu("UI/Scroll View", 38)]
    [SelectionBase]
    [ExecuteInEditMode]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class ScrollView : ScrollRect
    {
        /// <summary>列表项刷新回调，参数为列表项根节点与索引。</summary>
        public delegate void CellUpdateDelegate(Transform root, int index);

        /// <summary>列表项内边距。</summary>
        [SerializeField] protected RectOffset m_Padding = new RectOffset();

        /// <summary>列表项模板。</summary>
        [SerializeField] protected GameObject m_CellTemplate;

        /// <summary>列表最大宽度。</summary>
        [SerializeField] protected int m_MaxWidth;

        /// <summary>列表项宽度。</summary>
        [SerializeField] protected int m_CellWidth = 50;

        /// <summary>列表项高度。</summary>
        [SerializeField] protected int m_CellHeight = 50;

        /// <summary>每行列表项数量，1 表示单列。</summary>
        [SerializeField] protected int m_ColumnCount = 1;

        /// <summary>列表项之间的横向与纵向间距。</summary>
        [SerializeField] protected Vector2 m_Spacing = new Vector2(0f, 0f);

        /// <summary>每帧最大创建数量，当前实现未使用。</summary>
        [SerializeField] protected int m_MaxCreateCountPerFrame = 1;

        /// <summary>内容不足一屏时是否禁止拖动，当前实现未使用。</summary>
        [SerializeField] protected bool m_DisableDragIfFits;

        /// <summary>是否重新设置列表项大小。</summary>
        [SerializeField] protected bool m_IsResizeCell = true;

        /// <summary>无数据时显示的节点。</summary>
        [SerializeField] protected GameObject m_NotDataObject;

        /// <summary>列表项是否需要移入补间，当前实现未使用。</summary>
        [SerializeField] protected bool m_NeedMoveTween;

        /// <summary>列表项是否需要淡入补间，当前实现未使用。</summary>
        [SerializeField] protected bool m_NeedFadeInTween;

        /// <summary>每次刷新是否都播放补间，当前实现未使用。</summary>
        [SerializeField] protected bool m_AlwaysDoTweenWhenFresh;

        /// <summary>补间时长，当前实现未使用。</summary>
        [SerializeField] protected float m_Duration = 0.5f;

        /// <summary>是否按顺序移入，当前实现未使用。</summary>
        [SerializeField] protected bool m_NeedMoveInOrder;

        /// <summary>顺序移入偏移，当前实现未使用。</summary>
        [SerializeField] protected Vector2 m_MoveInOrderOffset;

        /// <summary>单项补间间隔，当前实现未使用。</summary>
        [SerializeField] protected float m_SingleInterval = 0.1f;

        /// <summary>是否忽略缓存创建，当前实现未使用。</summary>
        [SerializeField] protected bool m_CreateCountIgnoreCache;

        /// <summary>子列表项模板，当前实现未使用。</summary>
        [SerializeField] protected GameObject m_SubCellTemplate;

        /// <summary>子列表项每帧最大创建数量，当前实现未使用。</summary>
        [SerializeField] protected int m_SubCellMaxCreateCountPerFrame = 1;

        /// <summary>刷新时是否保留未变更列表项，当前实现未使用。</summary>
        [SerializeField] protected bool m_RefreshNotReleaseAll;

        /// <summary>刷新时是否保留选中索引，字段名与参考预制体保持一致。</summary>
        [SerializeField]
        [FormerlySerializedAs("keepSelectIndexOnRefresh")]
        protected bool m_KeepSelectIndexOnRefresh;

        /// <summary>列表项刷新回调。</summary>
        public CellUpdateDelegate onCellUpdate;

        /// <summary>开始拖动时触发，供 UI 音效模块统一播放滑动音。</summary>
        public static event Action onDragForSound;

        /// <summary>已创建的列表项。</summary>
        readonly List<GameObject> m_Cells = new List<GameObject>(CommonDefine.s_ListConst_32);

        /// <summary>当前选中索引。</summary>
        int m_SelectIndex = -1;

        /// <summary>列表项内边距。</summary>
        public RectOffset padding
        {
            get
            {
                return m_Padding;
            }
        }

        /// <summary>列表项高度。</summary>
        public int cellHeight
        {
            get
            {
                return m_CellHeight;
            }
            set
            {
                m_CellHeight = value;
            }
        }

        /// <summary>列表项宽度。</summary>
        public int cellWidth
        {
            get
            {
                return m_CellWidth;
            }
            set
            {
                m_CellWidth = value;
            }
        }

        /// <summary>列表项模板。</summary>
        public GameObject cellTemplate
        {
            get
            {
                return m_CellTemplate;
            }
            set
            {
                m_CellTemplate = value;
                bool hasTemplate = m_CellTemplate != null;
                if (hasTemplate)
                {
                    m_CellTemplate.SetActive(false);
                }
            }
        }

        /// <summary>已创建的列表项数量。</summary>
        public int totalCount
        {
            get
            {
                return m_Cells.Count;
            }
        }

        /// <summary>当前选中索引，赋值后刷新已有列表项的选中状态。</summary>
        public int selectIndex
        {
            get
            {
                return m_SelectIndex;
            }
            set
            {
                bool isSameIndex = m_SelectIndex == value;
                if (isSameIndex)
                {
                    return;
                }

                m_SelectIndex = value;
                RefreshSelectState();
            }
        }

        /// <summary>
        /// 刷新列表，创建或复用列表项并回调外部刷新内容。
        /// </summary>
        /// <param name="count">列表项数量。</param>
        /// <param name="resetPosition">是否把滚动位置重置到顶部。</param>
        public void Refresh(int count, bool resetPosition = true)
        {
            int safeCount = count;
            bool isCountNegative = safeCount < 0;
            if (isCountNegative)
            {
                safeCount = 0;
            }

            HideExtraCells(safeCount);
            EnsureCellCount(safeCount);
            ApplyCellLayout(safeCount);
            ApplyCellData(safeCount);

            bool hasData = safeCount > 0;
            if (m_NotDataObject != null)
            {
                m_NotDataObject.SetActive(!hasData);
            }

            if (resetPosition)
            {
                verticalNormalizedPosition = 1f;
            }
        }

        /// <summary>
        /// 把滚动位置定位到指定列表项附近。
        /// </summary>
        /// <param name="index">目标列表项索引。</param>
        public void JumpToStart(int index)
        {
            bool hasContent = content != null;
            if (!hasContent)
            {
                return;
            }

            float contentHeight = content.rect.height;
            RectTransform selfRect = transform as RectTransform;
            float viewportHeight = selfRect != null ? selfRect.rect.height : 0f;
            bool hasViewport = viewport != null;
            if (hasViewport)
            {
                viewportHeight = viewport.rect.height;
            }

            float maxOffset = Mathf.Max(0f, contentHeight - viewportHeight);
            bool hasScrollRange = maxOffset > 0f;
            if (!hasScrollRange)
            {
                return;
            }

            int columnCount = m_ColumnCount > 0 ? m_ColumnCount : 1;
            int rowIndex = index / columnCount;
            float targetOffset = rowIndex * (m_CellHeight + m_Spacing.y);
            float safeOffset = Mathf.Clamp(targetOffset, 0f, maxOffset);
            verticalNormalizedPosition = 1f - (safeOffset / maxOffset);
        }

        /// <summary>
        /// 获取全部已创建的列表项。
        /// </summary>
        /// <returns>列表项对象列表。</returns>
        public List<GameObject> GetAllCell()
        {
            return m_Cells;
        }

        /// <summary>开始拖动时通知全局滑动音效事件。</summary>
        /// <param name="eventData">拖动事件参数。</param>
        public override void OnBeginDrag(PointerEventData eventData)
        {
            base.OnBeginDrag(eventData);

            bool isActive = IsActive();
            bool isEnabled = enabled;
            bool canDrag = horizontal || vertical;
            bool needPlaySound = isActive && isEnabled && canDrag;
            if (needPlaySound)
            {
                onDragForSound?.Invoke();
            }
        }

        /// <summary>隐藏超出数量的列表项。</summary>
        /// <param name="count">需要保留的列表项数量。</param>
        void HideExtraCells(int count)
        {
            for (int i = count; i < m_Cells.Count; i++)
            {
                GameObject cell = m_Cells[i];
                bool hasCell = cell != null;
                if (hasCell)
                {
                    cell.SetActive(false);
                }
            }
        }

        /// <summary>按数量不足时创建新的列表项。</summary>
        /// <param name="count">需要显示的列表项数量。</param>
        void EnsureCellCount(int count)
        {
            bool hasTemplate = m_CellTemplate != null;
            bool hasContent = content != null;
            if (!hasTemplate || !hasContent)
            {
                return;
            }

            while (m_Cells.Count < count)
            {
                GameObject cell = Instantiate(m_CellTemplate, content);
                cell.SetActive(true);
                m_Cells.Add(cell);
            }
        }

        /// <summary>设置列表项大小与位置，并更新内容高度。</summary>
        /// <param name="count">需要显示的列表项数量。</param>
        void ApplyCellLayout(int count)
        {
            bool hasContent = content != null;
            if (!hasContent)
            {
                return;
            }

            int columnCount = m_ColumnCount > 0 ? m_ColumnCount : 1;
            int rowCount = (count + columnCount - 1) / columnCount;
            bool useSingleColumn = columnCount == 1;
            int paddingTop = m_Padding.top;
            int paddingBottom = m_Padding.bottom;
            int paddingLeft = m_Padding.left;
            float spacingX = m_Spacing.x;
            float spacingY = m_Spacing.y;
            float contentWidth = content.rect.width;
            float usableWidth = contentWidth - m_Padding.horizontal - spacingX * (columnCount - 1);
            float cellWidth = Mathf.Floor(usableWidth / columnCount);
            bool isCellTooNarrow = cellWidth < 1f;
            if (isCellTooNarrow)
            {
                cellWidth = usableWidth / columnCount;
            }
            float rowSpacing = rowCount > 0 ? Mathf.Max(0, rowCount - 1) * spacingY : 0f;
            float contentHeight = paddingTop + paddingBottom + (rowCount * m_CellHeight) + rowSpacing;
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);

            for (int i = 0; i < count; i++)
            {
                GameObject cell = m_Cells[i];
                bool hasCell = cell != null;
                if (!hasCell)
                {
                    continue;
                }

                cell.SetActive(true);
                RectTransform cellRect = cell.GetComponent<RectTransform>();
                bool hasCellRect = cellRect != null;
                if (!hasCellRect)
                {
                    continue;
                }

                int row = i / columnCount;
                int column = i % columnCount;
                float offsetX = paddingLeft + column * (cellWidth + spacingX);
                float offsetY = -(paddingTop + row * (m_CellHeight + spacingY));

                cellRect.anchorMin = new Vector2(0f, 1f);
                cellRect.anchorMax = useSingleColumn ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
                cellRect.pivot = new Vector2(0f, 1f);
                cellRect.anchoredPosition = new Vector2(offsetX, offsetY);

                bool shouldResize = m_IsResizeCell;
                if (shouldResize)
                {
                    float cellSizeX = useSingleColumn ? -m_Padding.horizontal : cellWidth;
                    cellRect.sizeDelta = new Vector2(cellSizeX, m_CellHeight);
                }
            }
        }

        /// <summary>回调外部刷新每个列表项的内容。</summary>
        /// <param name="count">需要显示的列表项数量。</param>
        void ApplyCellData(int count)
        {
            CellUpdateDelegate handler = onCellUpdate;
            bool hasHandler = handler != null;
            if (!hasHandler)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                GameObject cell = m_Cells[i];
                bool hasCell = cell != null;
                if (hasCell)
                {
                    handler(cell.transform, i);
                }
            }
        }

        /// <summary>重新回调已有列表项，用于刷新选中状态。</summary>
        void RefreshSelectState()
        {
            for (int i = 0; i < m_Cells.Count; i++)
            {
                GameObject cell = m_Cells[i];
                bool isCellActive = cell != null && cell.activeSelf;
                if (!isCellActive)
                {
                    continue;
                }

                CellUpdateDelegate handler = onCellUpdate;
                bool hasHandler = handler != null;
                if (hasHandler)
                {
                    handler(cell.transform, i);
                }
            }
        }
    }
}
