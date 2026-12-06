using UnityEngine;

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
            CreateMobileEntry();
        }

        /// <summary>逐帧统计帧率并检测面板快捷键与移动端三指点击。</summary>
        public override void DoUpdate()
        {
            UpdateFps();

            bool isHotkeyEnabled = m_EnableHotkey;
            if (!isHotkeyEnabled)
            {
                return;
            }

            bool isTogglePressed = Input.GetKeyDown(m_ToggleKey);
            if (isTogglePressed)
            {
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
            DestroyMobileEntry();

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

        /// <summary>创建移动端常驻入口，仅在启用快捷键时生效。</summary>
        void CreateMobileEntry()
        {
            bool isEntryExists = m_EntryObject != null;
            if (isEntryExists)
            {
                return;
            }

            bool isEntryEnabled = m_EnableHotkey;
            if (!isEntryEnabled)
            {
                return;
            }

            GameObject entryObject = new GameObject("GMDebugEntry");
            entryObject.AddComponent<GMDebugEntry>();
            Object.DontDestroyOnLoad(entryObject);
            m_EntryObject = entryObject;
        }

        /// <summary>销毁移动端常驻入口。</summary>
        void DestroyMobileEntry()
        {
            bool isEntryExists = m_EntryObject != null;
            if (!isEntryExists)
            {
                return;
            }

            Object.Destroy(m_EntryObject);
            m_EntryObject = null;
        }
    }
}
