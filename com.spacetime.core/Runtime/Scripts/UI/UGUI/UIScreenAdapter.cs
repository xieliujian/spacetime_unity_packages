using System.Collections.Generic;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core.UI
{
    /// <summary>
    /// 控制 UI 面板根节点避开刘海和挖孔，并向 <see cref="UIBreakSafeArea"/> 提供当前内缩值。
    /// <para>
    /// 组件通常挂在 UIRoot 节点上，m_PanelRoots 绑定普通层和顶层面板根节点。
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public class UIScreenAdapter : MonoBehaviour
    {
        const float REFRESH_INTERVAL = 0.5f;

        /// <summary>需要避让刘海的 UI 面板根节点。</summary>
        [SerializeField]
        RectTransform[] m_PanelRoots;
        /// <summary>手动附加的最小水平内缩，单位为 Canvas 本地坐标。</summary>
        [SerializeField, Range(0, 200)]
        int m_OffsetX;

        /// <summary>当前场景中的适配器实例。</summary>
        static UIScreenAdapter s_Instance;
        /// <summary>主画布当前水平内缩值。</summary>
        static int s_CurrentOffsetX;
        /// <summary>最近一次刷新时的屏幕朝向。</summary>
        static ScreenOrientation s_CurrentOrientation;
        /// <summary>刘海避让比例，0 到 1。</summary>
        static float s_NotchPercent = 1f;
        /// <summary>当前刘海侧边像素宽度。</summary>
        static float s_CutoutSidePixels;
        /// <summary>当前屏幕是否存在刘海。</summary>
        static bool s_HasNotch;

        /// <summary>最近一次写入面板根节点的手动水平内缩。</summary>
        int m_AppliedOffsetX;
        /// <summary>最近一次刷新时的屏幕宽度。</summary>
        int m_ScreenWidth;
        /// <summary>最近一次刷新时的屏幕高度。</summary>
        int m_ScreenHeight;
        /// <summary>最近一次刷新时的屏幕朝向。</summary>
        ScreenOrientation m_LastOrientation;
        /// <summary>最近一次读取的刘海内缩。</summary>
        ScreenCutoutInsets m_LastCutoutInsets;
        /// <summary>下次轮询刘海变化的时间。</summary>
        float m_NextRefreshTime;
        /// <summary>刷新打破安全区组件时复用的列表。</summary>
        readonly List<UIBreakSafeArea> m_BreakBuffer = new List<UIBreakSafeArea>(16);

        /// <summary>主画布当前使用的水平内缩值，单位为 Canvas 本地坐标。</summary>
        public static int offsetX
        {
            get { return s_CurrentOffsetX; }
        }

        /// <summary>最近一次刷新时的屏幕朝向。</summary>
        public static ScreenOrientation orientation
        {
            get { return s_CurrentOrientation; }
        }

        /// <summary>当前屏幕是否存在刘海或安全区。</summary>
        public static bool hasNotch
        {
            get { return s_HasNotch; }
        }

        /// <summary>
        /// 设置刘海避让比例，0 表示完全避让，1 表示保留全部刘海内缩。
        /// </summary>
        /// <param name="percent">避让比例，会被截断到 0 到 1。</param>
        public static void RefreshNotch(float percent)
        {
            float clampedPercent = Mathf.Clamp01(percent);
            s_NotchPercent = clampedPercent;

            UIScreenAdapter instance = s_Instance;
            if (instance == null)
                return;

            instance.UpdateScreen(true);
        }

        /// <summary>
        /// 把像素内缩换算成指定 Canvas 的本地坐标，并合入手动设置的最小内缩。
        /// </summary>
        /// <param name="canvas">目标 Canvas，可为空。</param>
        /// <returns>Canvas 本地坐标下的有效水平内缩值。</returns>
        public static int GetOffsetX(Canvas canvas)
        {
            UIScreenAdapter instance = s_Instance;
            int manualOffset = 0;
            bool hasInstance = instance != null;
            if (hasInstance)
            {
                manualOffset = instance.m_OffsetX;
            }

            bool hasCutout = s_CutoutSidePixels > 0f && s_NotchPercent > 0f;
            if (!hasCutout || canvas == null)
                return manualOffset;

            // 嵌套 Canvas 的 scaleFactor 可能取到设备缩放值，统一使用根 Canvas 的缩放系数。
            Canvas rootCanvas = canvas.rootCanvas;
            bool hasRootCanvas = rootCanvas != null;
            Canvas scaleCanvas = canvas;
            if (hasRootCanvas)
            {
                scaleCanvas = rootCanvas;
            }

            float scaleFactor = scaleCanvas.scaleFactor;
            bool hasValidScale = scaleFactor > 0f;
            if (!hasValidScale)
                return manualOffset;

            float scaledOffset = (s_CutoutSidePixels * s_NotchPercent) / scaleFactor;
            int cutoutOffset = Mathf.RoundToInt(scaledOffset);
            int result = Mathf.Max(cutoutOffset, manualOffset);
            return result;
        }

        /// <summary>初始化单例并解析面板根节点。</summary>
        void Awake()
        {
            s_Instance = this;
            EnsurePanelRoots();
            UpdateScreen(true);
        }

        /// <summary>首帧再应用一次，确保 CanvasScaler 已完成缩放计算。</summary>
        void Start()
        {
            UpdateScreen(true);
        }

        /// <summary>重新启用时安排下一次刷新。</summary>
        void OnEnable()
        {
            m_NextRefreshTime = 0f;
        }

        /// <summary>按固定间隔检查分辨率、朝向和刘海变化，并立即响应手动内缩修改。</summary>
        void Update()
        {
            float currentTime = Time.unscaledTime;
            bool isRefreshDue = currentTime >= m_NextRefreshTime;
            bool isOffsetChanged = m_AppliedOffsetX != m_OffsetX;
            bool needsUpdate = isRefreshDue || isOffsetChanged;
            if (!needsUpdate)
                return;

            if (isRefreshDue)
            {
                m_NextRefreshTime = currentTime + REFRESH_INTERVAL;
            }

            UpdateScreen(false);
        }

        /// <summary>销毁时清理静态实例引用。</summary>
        void OnDestroy()
        {
            bool isCurrentInstance = s_Instance == this;
            if (isCurrentInstance)
            {
                s_Instance = null;
            }
        }

        /// <summary>
        /// 刷新当前刘海数据并把内缩应用到所有面板根节点。
        /// </summary>
        /// <param name="force">为 true 时忽略缓存，强制重新应用。</param>
        void UpdateScreen(bool force)
        {
            int screenWidth = Screen.width;
            int screenHeight = Screen.height;
            ScreenOrientation currentOrientation = Screen.orientation;
            ScreenCutoutInsets cutoutInsets = ScreenCutout.Refresh();

            bool isOffsetUnchanged = m_AppliedOffsetX == m_OffsetX;
            bool isUnchanged = !force
                && isOffsetUnchanged
                && screenWidth == m_ScreenWidth
                && screenHeight == m_ScreenHeight
                && currentOrientation == m_LastOrientation
                && IsSameInsets(cutoutInsets, m_LastCutoutInsets);

            if (isUnchanged)
                return;

            m_ScreenWidth = screenWidth;
            m_ScreenHeight = screenHeight;
            m_LastOrientation = currentOrientation;
            m_LastCutoutInsets = cutoutInsets;
            m_AppliedOffsetX = m_OffsetX;
            s_CurrentOrientation = currentOrientation;
            s_CutoutSidePixels = cutoutInsets.horizontal;
            s_HasNotch = s_CutoutSidePixels > 0f;

            Canvas.ForceUpdateCanvases();
            ApplyPanelRoots();
        }

        /// <summary>
        /// 把当前水平内缩写入每个面板根节点，并刷新其下的打破安全区组件。
        /// </summary>
        void ApplyPanelRoots()
        {
            bool hasPanelRoot = m_PanelRoots != null && m_PanelRoots.Length > 0;
            if (!hasPanelRoot)
            {
                s_CurrentOffsetX = 0;
                return;
            }

            int firstOffset = 0;
            bool hasFirstOffset = false;

            for (int i = 0; i < m_PanelRoots.Length; i++)
            {
                RectTransform panelRoot = m_PanelRoots[i];
                if (panelRoot == null)
                    continue;

                Canvas canvas = panelRoot.GetComponentInParent<Canvas>();
                int autoOffset = GetOffsetX(canvas);
                int offset = Mathf.Max(autoOffset, m_OffsetX);
                if (!hasFirstOffset)
                {
                    firstOffset = offset;
                    hasFirstOffset = true;
#if (UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR
                    STLogger.LogInfoF(
                        "[ScreenAdapter] screen={0}x{1} safeArea={2} cutout=L{3:0.#} R{4:0.#} T{5:0.#} B{6:0.#} scale={7:0.###} autoOffset={8} applied={9}",
                        m_ScreenWidth, m_ScreenHeight, Screen.safeArea,
                        m_LastCutoutInsets.left, m_LastCutoutInsets.right,
                        m_LastCutoutInsets.top, m_LastCutoutInsets.bottom,
                        canvas != null ? canvas.scaleFactor : 0f, autoOffset, offset);
#endif
                }

                ApplyOffset(panelRoot, offset);
                RefreshBreakSafeAreas(panelRoot);
            }

            s_CurrentOffsetX = firstOffset;
        }

        /// <summary>
        /// 修改单个面板根节点的左右偏移，保留上下偏移。
        /// </summary>
        /// <param name="panelRoot">目标面板根节点。</param>
        /// <param name="offset">左右水平内缩值。</param>
        void ApplyOffset(RectTransform panelRoot, int offset)
        {
            Vector2 offsetMax = panelRoot.offsetMax;
            Vector2 offsetMin = panelRoot.offsetMin;
            offsetMax.x = -offset;
            offsetMin.x = offset;
            panelRoot.offsetMax = offsetMax;
            panelRoot.offsetMin = offsetMin;
        }

        /// <summary>
        /// 刷新面板根节点下所有打破安全区组件，使用缓存列表避免每次分配数组。
        /// </summary>
        /// <param name="panelRoot">目标面板根节点。</param>
        void RefreshBreakSafeAreas(RectTransform panelRoot)
        {
            m_BreakBuffer.Clear();
            panelRoot.GetComponentsInChildren(true, m_BreakBuffer);

            for (int i = 0; i < m_BreakBuffer.Count; i++)
            {
                m_BreakBuffer[i].Refresh();
            }
        }

        /// <summary>
        /// 未手动绑定面板根节点时，从同节点的 UIRoot 自动补齐。
        /// </summary>
        void EnsurePanelRoots()
        {
            bool hasPanelRoots = m_PanelRoots != null && m_PanelRoots.Length > 0;
            if (hasPanelRoots)
                return;

            UIRoot uiRoot = GetComponent<UIRoot>();
            if (uiRoot == null)
                return;

            bool hasTopPanelRoot = uiRoot.m_TopPanelRoot != null;
            if (hasTopPanelRoot)
            {
                m_PanelRoots = new RectTransform[] { uiRoot.m_PanelRoot, uiRoot.m_TopPanelRoot };
            }
            else
            {
                m_PanelRoots = new RectTransform[] { uiRoot.m_PanelRoot };
            }
        }

        /// <summary>
        /// 比较两组内缩尺寸是否完全一致。
        /// </summary>
        /// <param name="first">第一组内缩尺寸。</param>
        /// <param name="second">第二组内缩尺寸。</param>
        /// <returns>四边数值都相同时返回 true。</returns>
        static bool IsSameInsets(ScreenCutoutInsets first, ScreenCutoutInsets second)
        {
            bool isSame = first.left == second.left
                && first.right == second.right
                && first.top == second.top
                && first.bottom == second.bottom;
            return isSame;
        }
    }
}
