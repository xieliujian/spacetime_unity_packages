using ST.Core.Logging;
using ST.Core.ResourceHotUpdate;
using ST.Core.UI;
using UnityEngine;

namespace ST.Core.Launch
{
    /// <summary>
    /// 闪屏模块，负责闪屏面板的加载、播放状态查询与销毁。
    /// <para>
    /// 面板预制体放在 <c>Resources/Internal/Splash</c> 下，用 <see cref="Resources.Load{T}"/>
    /// 直接取，启动早期不依赖 UI AssetBundle 与着色器包。
    /// </para>
    /// </summary>
    public sealed class SplashModule : ILogicModule
    {
        /// <summary>模块的全局实例，未初始化时为 null。</summary>
        static SplashModule s_Instance;

        /// <summary>UI 根节点，用于解析面板的挂载父节点。</summary>
        UIRoot m_UIRoot;

        /// <summary>当前闪屏面板实例，未打开时为 null。</summary>
        SplashPanel m_Panel;

        /// <summary>Android 热更启动使用的静态全屏背景面板实例。</summary>
        GameObject m_BackgroundPanel;

        /// <summary>独立热更进度面板实例，仅在资源热更启用时创建。</summary>
        GameObject m_ResourceUpdatePanel;

        /// <summary>闪屏播放完成后是否已经切换到资源更新背景。</summary>
        bool m_IsSplashFinishedHandled;

        /// <summary>闪屏是否已经成功打开。</summary>
        bool m_IsOpen;

        /// <summary>静态背景模式是否已经完成关闭。</summary>
        bool m_IsClosed;

        /// <summary>闪屏模块的全局实例，未初始化时为 null。</summary>
        public static SplashModule S
        {
            get
            {
                return s_Instance;
            }
        }

        /// <summary>最后一张是否已经播放完毕；未打开时视为已完成。</summary>
        public bool isPlayFinished
        {
            get
            {
                bool isPanelOpen = m_IsOpen;
                if (!isPanelOpen)
                {
                    return true;
                }

                SplashPanel panel = m_Panel;
                bool hasPanel = panel != null;
                if (!hasPanel)
                {
                    return true;
                }

                bool isPlayFinished = panel.isPlayFinished;
                return isPlayFinished;
            }
        }

        /// <summary>是否已经整体淡出完成；未打开时视为已完成。</summary>
        public bool isClosed
        {
            get
            {
                bool isAlreadyClosed = m_IsClosed;
                if (isAlreadyClosed)
                {
                    return true;
                }

                bool isPanelOpen = m_IsOpen;
                if (!isPanelOpen)
                {
                    return true;
                }

                SplashPanel panel = m_Panel;
                bool hasPanel = panel != null;
                if (!hasPanel)
                {
                    return true;
                }

                bool panelClosed = panel.isClosed;
                return panelClosed;
            }
        }

        /// <summary>初始化前注入 UI 根节点，必须在 <see cref="DoInit"/> 之前调用。</summary>
        /// <param name="uiRoot">场景中的 <see cref="UIRoot"/> 组件，允许为空。</param>
        public void Setup(UIRoot uiRoot)
        {
            m_UIRoot = uiRoot;
        }

        /// <summary>登记全局实例，供启动节点直接查询。</summary>
        public override void DoInit()
        {
            s_Instance = this;
        }

        /// <summary>闪屏播放完成后关闭闪屏层，显示启动加载背景与默认隐藏的进度面板。</summary>
        public void OpenLoadingShell()
        {
            bool isHandled = m_IsSplashFinishedHandled;
            if (isHandled)
            {
                return;
            }

            m_IsSplashFinishedHandled = true;
            SplashPanel splashPanel = m_Panel;
            bool hasSplashPanel = splashPanel != null;
            GameObject backgroundPanel = m_BackgroundPanel;
            bool hasBackgroundPanel = backgroundPanel != null;
            if (hasBackgroundPanel)
            {
                if (hasSplashPanel)
                {
                    splashPanel.gameObject.SetActive(false);
                }

                backgroundPanel.SetActive(true);
            }

            GameObject resourceUpdatePanel = m_ResourceUpdatePanel;
            bool hasResourceUpdatePanel = resourceUpdatePanel != null;
            if (hasResourceUpdatePanel)
            {
                LaunchModule launchModule = LaunchModule.S;
                bool hasLaunchModule = launchModule != null;
                if (hasLaunchModule && launchModule.isResourceHotUpdateEnabled)
                {
                    // 在激活面板前先发布首帧启动状态，避免配置表加载前出现无文字、无进度的空窗。
                    launchModule.PublishResourceStartupProgress(
                        ResourceHotUpdatePhase.LoadingTables,
                        0,
                        0,
                        0f,
                        string.Empty);
                }

                resourceUpdatePanel.SetActive(true);
            }

            bool hasLoadingShell = hasBackgroundPanel || hasResourceUpdatePanel;
            if (hasLoadingShell)
            {
                STLogger.LogInfoF(
                    "[Splash] 两段闪屏播放完成，切换到启动加载背景，Unity运行={0:F0}ms",
                    Time.realtimeSinceStartupAsDouble * 1000d);
            }
        }

        /// <summary>游戏世界关闭时销毁面板并清理全局实例。</summary>
        public override void DoClose()
        {
            DestroyPanel();

            bool isSelf = ReferenceEquals(s_Instance, this);
            if (isSelf)
            {
                s_Instance = null;
            }
        }

        /// <summary>先播放两段闪屏；热更启用时同时在下方准备启动背景与进度面板。</summary>
        public void Open()
        {
            bool isOpen = m_IsOpen;
            if (isOpen)
            {
                return;
            }

            // 编辑器下不播放闪屏，避免每次进入 Play 模式都多等几秒
            bool isEditor = Application.isEditor;
            if (isEditor)
            {
                STLogger.LogInfo("[Splash] 编辑器环境跳过闪屏");
                return;
            }

            Transform parent = ResolveParent();
            TryOpenBackgroundPanel(parent);
            OpenSplashPanel(parent);
            OpenResourceUpdatePanel(parent);
            bool hasVisibleShell = m_Panel != null || m_BackgroundPanel != null;
            if (hasVisibleShell)
            {
                m_IsOpen = true;
                m_IsClosed = false;
                STLogger.LogInfo("[Splash] 先播放两段闪屏，完成后显示启动加载背景");
            }
        }

        /// <summary>加载并开始播放默认闪屏面板，保持 Editor 之外的非热更启动行为。</summary>
        /// <param name="parent">启动面板父节点。</param>
        void OpenSplashPanel(Transform parent)
        {
            GameObject prefab = Resources.Load<GameObject>(SplashDefine.k_PrefabPath);
            bool isPrefabNull = prefab == null;
            if (isPrefabNull)
            {
                STLogger.LogWarningF("[Splash] 闪屏预制体缺失：Resources/{0}", SplashDefine.k_PrefabPath);
                return;
            }

            GameObject instance = Object.Instantiate(prefab, parent);
            SplashPanel panel = instance.GetComponent<SplashPanel>();
            bool isPanelNull = panel == null;
            if (isPanelNull)
            {
                STLogger.LogError("[Splash] 闪屏预制体缺少 SplashPanel 组件");
                Object.Destroy(instance);
                return;
            }

            StretchPanelToParent(instance);
            Canvas canvas = instance.GetComponent<Canvas>();
            bool hasCanvas = canvas != null;
            if (hasCanvas)
            {
                canvas.sortingOrder = SplashDefine.k_SortingOrder;
            }

            m_Panel = panel;
            m_IsOpen = true;
            m_IsClosed = false;
            m_Panel.StartShow();
            STLogger.LogInfoF("[Splash] 开始播放两段闪屏，Unity运行={0:F0}ms",
                Time.realtimeSinceStartupAsDouble * 1000d);
        }

        /// <summary>关闭启动壳层；热更背景立即关闭，普通闪屏继续执行整体淡出。</summary>
        public void Close()
        {
            bool isShellOpen = m_IsOpen;
            if (!isShellOpen)
            {
                return;
            }

            bool hasResourceUpdatePanel = m_ResourceUpdatePanel != null;
            if (hasResourceUpdatePanel)
            {
                m_ResourceUpdatePanel.SetActive(false);
            }

            bool hasBackgroundPanel = m_BackgroundPanel != null;
            bool hasSplashPanel = m_Panel != null;
            if (hasBackgroundPanel)
            {
                if (hasSplashPanel)
                {
                    m_Panel.gameObject.SetActive(false);
                }

                m_BackgroundPanel.SetActive(false);
                m_IsClosed = true;
                return;
            }

            if (hasSplashPanel)
            {
                m_Panel.StartClose();
                return;
            }

            m_IsClosed = true;
        }

        /// <summary>销毁面板并复位状态。</summary>
        public void DestroyPanel()
        {
            SplashPanel panel = m_Panel;
            GameObject backgroundPanel = m_BackgroundPanel;
            GameObject resourceUpdatePanel = m_ResourceUpdatePanel;
            m_Panel = null;
            m_BackgroundPanel = null;
            m_ResourceUpdatePanel = null;
            m_IsOpen = false;
            m_IsClosed = false;
            m_IsSplashFinishedHandled = false;

            bool hasResourceUpdatePanel = resourceUpdatePanel != null;
            if (hasResourceUpdatePanel)
            {
                Object.Destroy(resourceUpdatePanel);
            }

            bool hasBackgroundPanel = backgroundPanel != null;
            if (hasBackgroundPanel)
            {
                Object.Destroy(backgroundPanel);
            }

            bool isPanelNull = panel == null;
            if (isPanelNull)
            {
                return;
            }

            GameObject panelObject = panel.gameObject;
            Object.Destroy(panelObject);
        }

        /// <summary>资源热更启用时加载静态全屏背景；缺失时允许回退到默认闪屏。</summary>
        /// <param name="parent">启动面板父节点。</param>
        /// <returns>静态背景已成功创建时返回 true。</returns>
        bool TryOpenBackgroundPanel(Transform parent)
        {
            LaunchModule launchModule = LaunchModule.S;
            bool hasLaunchModule = launchModule != null;
            bool isEnabled = hasLaunchModule && launchModule.isResourceHotUpdateEnabled;
            if (!isEnabled)
            {
                return false;
            }

            GameObject prefab = Resources.Load<GameObject>(SplashDefine.k_BackgroundPanelPrefabPath);
            bool isPrefabNull = prefab == null;
            if (isPrefabNull)
            {
                STLogger.LogWarningF(
                    "[Splash] 启动背景预制体缺失：Resources/{0}",
                    SplashDefine.k_BackgroundPanelPrefabPath);
                return false;
            }

            m_BackgroundPanel = Object.Instantiate(prefab, parent);
            m_BackgroundPanel.name = "LaunchShellBackgroundPanel";
            StretchPanelToParent(m_BackgroundPanel);
            m_BackgroundPanel.SetActive(false);
            m_IsOpen = true;
            m_IsClosed = false;
            return true;
        }

        /// <summary>资源热更启用时实例化独立进度面板并挂到同一启动壳层。</summary>
        /// <param name="parent">启动面板父节点。</param>
        void OpenResourceUpdatePanel(Transform parent)
        {
            LaunchModule launchModule = LaunchModule.S;
            bool hasLaunchModule = launchModule != null;
            bool isEnabled = hasLaunchModule && launchModule.isResourceHotUpdateEnabled;
            if (!isEnabled)
            {
                return;
            }

            GameObject prefab = Resources.Load<GameObject>(SplashDefine.k_ResourceUpdatePanelPrefabPath);
            bool isPrefabNull = prefab == null;
            if (isPrefabNull)
            {
                STLogger.LogWarningF(
                    "[Splash] 热更面板预制体缺失：Resources/{0}",
                    SplashDefine.k_ResourceUpdatePanelPrefabPath);
                return;
            }

            m_ResourceUpdatePanel = Object.Instantiate(prefab, parent);
            m_ResourceUpdatePanel.name = "ResourceUpdatePanel";
            StretchPanelToParent(m_ResourceUpdatePanel);
            m_ResourceUpdatePanel.SetActive(false);
        }

        /// <summary>把独立启动画布铺满父级安全区，并允许根节点向刘海两侧扩展。</summary>
        /// <param name="panel">需要铺满屏幕的启动面板实例。</param>
        static void StretchPanelToParent(GameObject panel)
        {
            bool hasPanel = panel != null;
            if (!hasPanel)
            {
                return;
            }

            RectTransform rect = panel.GetComponent<RectTransform>();
            bool hasRect = rect != null;
            if (!hasRect)
            {
                return;
            }

            rect.localScale = Vector3.one;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;

            UIBreakSafeArea safeArea = panel.GetComponent<UIBreakSafeArea>();
            bool hasSafeArea = safeArea != null;
            if (hasSafeArea)
            {
                safeArea.Refresh();
            }
        }

        /// <summary>解析面板挂载父节点，优先使用顶层面板根，缺失时退到普通面板根。</summary>
        Transform ResolveParent()
        {
            bool hasUIRoot = m_UIRoot != null;
            if (!hasUIRoot)
            {
                return null;
            }

            RectTransform topPanelRoot = m_UIRoot.m_TopPanelRoot;
            bool hasTopPanelRoot = topPanelRoot != null;
            if (hasTopPanelRoot)
            {
                return topPanelRoot;
            }

            return m_UIRoot.m_PanelRoot;
        }
    }
}
