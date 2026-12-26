using UnityEngine;

using ST.Core.Logging;
using ST.Core.UI;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 模块生命周期部分，集中实现 <see cref="ST.Core.ILogicModule"/> 的初始化、逐帧更新与关闭回调。
    /// </summary>
    public partial class GMModule
    {
        /// <summary>初始化历史、收藏、内置命令与面板 UIData。</summary>
        public override void DoInit()
        {
            LoadHistory();
            LoadFavorites();

            bool shouldRegisterBuiltin = m_RegisterBuiltinCommands;
            if (shouldRegisterBuiltin)
            {
                RegisterBuiltinCommands();
            }

            RegisterPanelUIData();
            #region LR Modify xlj GM 调试信息面板仅调试构建启用
#if UNITY_EDITOR || DEBUG_MODE
            RegisterDebugInfoUIData();
            TryOpenDebugInfo();
#endif
            #endregion
        }

        /// <summary>逐帧统计帧率并检测面板快捷键与移动端三指点击。</summary>
        public override void DoUpdate()
        {
            #region LR Modify xlj GM 调试信息面板仅调试构建启用
#if UNITY_EDITOR || DEBUG_MODE
            TryOpenDebugInfo();
#endif
            #endregion
            UpdateFps();

            bool isHotkeyEnabled = m_EnableHotkey;
            if (!isHotkeyEnabled)
            {
                return;
            }

            bool isTogglePressed = Input.GetKeyDown(m_ToggleKey);
            if (isTogglePressed)
            {
                bool isPanelOpen = m_IsPanelOpen;
                STLogger.LogInfoF("[GM] 检测到快捷键 {0}，面板当前状态={1}", m_ToggleKey, isPanelOpen);
                ToggleGMBox();
                return;
            }

            DetectMobileTripleTap();
        }

        /// <summary>移动端三指同时按下打开 GM 面板，与参考工程 SRDebugger 的默认触发一致。</summary>
        void DetectMobileTripleTap()
        {
            int touchCount = Input.touchCount;
            bool hasEnoughTouches = touchCount >= 3;
            if (!hasEnoughTouches)
            {
                return;
            }

            Touch thirdTouch = Input.GetTouch(2);
            bool isThirdTouchBegan = thirdTouch.phase == TouchPhase.Began;
            if (!isThirdTouchBegan)
            {
                return;
            }

            ToggleGMBox();
        }

        /// <summary>关闭面板并清空运行数据。</summary>
        public override void DoClose()
        {
            CloseGMBox();
            #region LR Modify xlj GM 调试信息面板仅调试构建启用
#if UNITY_EDITOR || DEBUG_MODE
            CloseDebugInfo();
#endif
            #endregion

            m_CommandMap.Clear();
            m_CommandOrder.Clear();
            m_Presets.Clear();
            m_OutputLines.Clear();
            m_OutputBuilder.Clear();
            m_OutputText = string.Empty;
            m_OutputCharCount = 0;
            m_History.Clear();
            m_Favorites.Clear();
            m_IsPanelOpen = false;

            bool isCurrentInstance = s_Instance == this;
            if (isCurrentInstance)
            {
                s_Instance = null;
            }
        }

        #region LR Modify xlj GM 调试信息面板仅调试构建启用
#if UNITY_EDITOR || DEBUG_MODE
        /// <summary>注册调试信息面板的 UIData。</summary>
        void RegisterDebugInfoUIData()
        {
            UIData data = new UIData();
            data.uiID = GMDefine.DEBUG_INFO_UI_ID;
            data.name = GMDefine.DEBUG_INFO_FILENAME;
            data.path = GMDefine.PANEL_PATH;
            data.filename = GMDefine.DEBUG_INFO_FILENAME;
            data.suffix = GMDefine.PANEL_SUFFIX;
            data.type = typeof(ShellDebugInfoPanel);
            data.sortLayer = PanelSortLayer.Top;
            data.cacheCount = 1;
            data.isSingleton = true;
            UIDataTable.Register(data);
        }

        /// <summary>在 UIModule 就绪后打开调试信息面板。</summary>
        void TryOpenDebugInfo()
        {
            bool isEnabled = m_EnableHotkey;
            bool isOpened = m_IsDebugInfoOpened;
            if (!isEnabled || isOpened)
            {
                return;
            }

            // 微信 Pkg 首次启动在资源热更完成后才初始化 ResourceModule。
            // 未就绪时 UIPanelActive 的异步加载请求会被直接忽略，因此不能提前登记为已打开。
            ST.Core.ResourceModule resourceModule = ST.Core.ResourceModule.instance;
            bool isResourceReady = resourceModule != null && resourceModule.isInitialized;
            if (!isResourceReady)
            {
                return;
            }

            UIModule uiModule = UIModule.S;
            bool hasUIModule = uiModule != null;
            if (!hasUIModule)
            {
                return;
            }

            int panelID = uiModule.OpenTopPanel(GMDefine.DEBUG_INFO_UI_ID);
            bool isOpenSucceeded = panelID >= 0;
            if (isOpenSucceeded)
            {
                m_IsDebugInfoOpened = true;
                return;
            }

            STLogger.LogErrorF("GMModule 打开调试信息面板失败：uiID={0}，路径 {1}{2}。",
                GMDefine.DEBUG_INFO_UI_ID, GMDefine.PANEL_PATH, GMDefine.DEBUG_INFO_FILENAME);
        }

        /// <summary>关闭调试信息面板。</summary>
        void CloseDebugInfo()
        {
            bool isOpened = m_IsDebugInfoOpened;
            if (!isOpened)
            {
                return;
            }

            UIModule uiModule = UIModule.S;
            bool hasUIModule = uiModule != null;
            if (hasUIModule)
            {
                uiModule.ClosePanel(GMDefine.DEBUG_INFO_UI_ID);
            }

            m_IsDebugInfoOpened = false;
        }
#endif
        #endregion
    }
}
