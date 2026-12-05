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
        }

        /// <summary>逐帧统计帧率并检测面板快捷键。</summary>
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
            }
        }

        /// <summary>关闭面板并清空运行数据。</summary>
        public override void DoClose()
        {
            CloseGMBox();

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
    }
}
