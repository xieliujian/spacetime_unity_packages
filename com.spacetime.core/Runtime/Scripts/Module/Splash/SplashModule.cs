using ST.Core.Logging;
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

        /// <summary>独立热更进度面板实例，仅在资源热更启用时创建。</summary>
        GameObject m_ResourceUpdatePanel;

        /// <summary>闪屏是否已经成功打开。</summary>
        bool m_IsOpen;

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
                bool hasPanel = m_IsOpen && m_Panel != null;
                if (!hasPanel)
                {
                    return true;
                }

                return m_Panel.isPlayFinished;
            }
        }

        /// <summary>是否已经整体淡出完成；未打开时视为已完成。</summary>
        public bool isClosed
        {
            get
            {
                bool hasPanel = m_IsOpen && m_Panel != null;
                if (!hasPanel)
                {
                    return true;
                }

                return m_Panel.isClosed;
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

        /// <summary>加载预制体并开始播放闪屏；预制体缺失时记录警告并保持未打开状态。</summary>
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

            GameObject prefab = Resources.Load<GameObject>(SplashDefine.k_PrefabPath);
            bool isPrefabNull = prefab == null;
            if (isPrefabNull)
            {
                STLogger.LogWarningF("[Splash] 闪屏预制体缺失：Resources/{0}", SplashDefine.k_PrefabPath);
                return;
            }

            Transform parent = ResolveParent();
            GameObject instance = Object.Instantiate(prefab, parent);
            SplashPanel panel = instance.GetComponent<SplashPanel>();
            bool isPanelNull = panel == null;
            if (isPanelNull)
            {
                STLogger.LogError("[Splash] 闪屏预制体缺少 SplashPanel 组件");
                Object.Destroy(instance);
                return;
            }

            m_Panel = panel;
            m_IsOpen = true;
            m_Panel.StartShow();
            OpenResourceUpdatePanel(parent);
            STLogger.LogInfo("[Splash] 开始播放闪屏");
        }

        /// <summary>请求闪屏整体淡出。</summary>
        public void Close()
        {
            bool hasPanel = m_IsOpen && m_Panel != null;
            if (!hasPanel)
            {
                return;
            }

            bool hasResourceUpdatePanel = m_ResourceUpdatePanel != null;
            if (hasResourceUpdatePanel)
            {
                m_ResourceUpdatePanel.SetActive(false);
            }

            m_Panel.StartClose();
        }

        /// <summary>销毁面板并复位状态。</summary>
        public void DestroyPanel()
        {
            SplashPanel panel = m_Panel;
            GameObject resourceUpdatePanel = m_ResourceUpdatePanel;
            m_Panel = null;
            m_ResourceUpdatePanel = null;
            m_IsOpen = false;

            bool hasResourceUpdatePanel = resourceUpdatePanel != null;
            if (hasResourceUpdatePanel)
            {
                Object.Destroy(resourceUpdatePanel);
            }

            bool isPanelNull = panel == null;
            if (isPanelNull)
            {
                return;
            }

            GameObject panelObject = panel.gameObject;
            Object.Destroy(panelObject);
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
