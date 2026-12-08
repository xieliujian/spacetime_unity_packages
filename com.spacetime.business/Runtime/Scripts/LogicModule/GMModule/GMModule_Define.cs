using System;
using System.Collections.Generic;
using System.Text;
using ST.Core;
using UnityEngine;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 模块成员定义部分，集中存放全局实例、命令数据、输出、历史与收藏状态。
    /// </summary>
    public partial class GMModule
    {
        /// <summary>当前实例的全局引用，由构造函数赋值。</summary>
        static GMModule s_Instance;

        /// <summary>按命令名索引的注册命令，命令名比较忽略大小写。</summary>
        readonly Dictionary<string, GMCommandInfo> m_CommandMap =
            new Dictionary<string, GMCommandInfo>(CommonDefine.s_ListConst_64, StringComparer.OrdinalIgnoreCase);

        /// <summary>按注册顺序排列的命令名，保证列表顺序稳定。</summary>
        readonly List<string> m_CommandOrder = new List<string>(CommonDefine.s_ListConst_64);

        /// <summary>工程推送的配表预设命令。</summary>
        readonly List<GMCommandPreset> m_Presets = new List<GMCommandPreset>(CommonDefine.s_ListConst_64);

        /// <summary>输出区的行数据，超出上限时从头部移除。</summary>
        readonly List<string> m_OutputLines = new List<string>(CommonDefine.s_ListConst_64);

        /// <summary>拼接输出文本的复用缓冲。</summary>
        readonly StringBuilder m_OutputBuilder = new StringBuilder(GMDefine.OUTPUT_MAX_CHARS);

        /// <summary>拼接命令帮助文本的复用缓冲。</summary>
        readonly StringBuilder m_CommandBuilder = new StringBuilder(GMDefine.OUTPUT_MAX_CHARS / 2);

        /// <summary>命令历史，最新条目在末尾。</summary>
        readonly List<string> m_History = new List<string>(GMDefine.HISTORY_LIMIT);

        /// <summary>收藏命令，最新收藏在开头。</summary>
        readonly List<string> m_Favorites = new List<string>(CommonDefine.s_ListConst_16);

        /// <summary>输出文本变化事件。</summary>
        readonly RunEvent m_OutputChangedEvent = new RunEvent();

        /// <summary>命令注册变化事件。</summary>
        readonly RunEvent m_CommandsChangedEvent = new RunEvent();

        /// <summary>配表预设变化事件。</summary>
        readonly RunEvent m_PresetsChangedEvent = new RunEvent();

        /// <summary>命令历史变化事件。</summary>
        readonly RunEvent m_HistoryChangedEvent = new RunEvent();

        /// <summary>收藏变化事件。</summary>
        readonly RunEvent m_FavoritesChangedEvent = new RunEvent();

        /// <summary>输出区缓存文本。</summary>
        string m_OutputText = string.Empty;

        /// <summary>输出区当前字符数，用于裁剪。</summary>
        int m_OutputCharCount;

        /// <summary>GM 面板是否已经打开。</summary>
        bool m_IsPanelOpen;

        /// <summary>GM 面板 UIData 整型 ID。</summary>
        int m_PanelUIID = GMDefine.PANEL_UI_ID;

        /// <summary>GM 面板 Prefab 目录。</summary>
        string m_PanelPath = GMDefine.PANEL_PATH;

        /// <summary>GM 面板 Prefab 文件名。</summary>
        string m_PanelFilename = GMDefine.PANEL_FILENAME;

        /// <summary>开关 GM 面板的快捷键。</summary>
        KeyCode m_ToggleKey = KeyCode.F1;

        /// <summary>是否启用快捷键开关面板。</summary>
        bool m_EnableHotkey = true;

        /// <summary>调试信息面板是否已打开。</summary>
        bool m_IsDebugInfoOpened;

        /// <summary>是否在初始化时注册内置通用命令。</summary>
        bool m_RegisterBuiltinCommands = true;

        /// <summary>未注册命令的兜底处理，业务可转发给服务器。</summary>
        Run<string[]> m_UnhandledCommandHandler;

        /// <summary>平滑后的每秒帧数。</summary>
        float m_Fps;

        /// <summary>帧率统计计时器。</summary>
        float m_FpsTimer;

        /// <summary>帧率统计累计帧数。</summary>
        int m_FpsFrameCount;

        /// <summary>GM 模块的全局实例。</summary>
        public static GMModule S
        {
            get
            {
                return s_Instance;
            }
        }

        /// <summary>输出区缓存文本。</summary>
        public string outputText
        {
            get
            {
                return m_OutputText;
            }
        }

        /// <summary>GM 面板是否已经打开。</summary>
        public bool isPanelOpen
        {
            get
            {
                return m_IsPanelOpen;
            }
        }

        /// <summary>已注册命令数量。</summary>
        public int commandCount
        {
            get
            {
                return m_CommandOrder.Count;
            }
        }

        /// <summary>配表预设命令数量。</summary>
        public int presetCount
        {
            get
            {
                return m_Presets.Count;
            }
        }

        /// <summary>命令历史数量。</summary>
        public int historyCount
        {
            get
            {
                return m_History.Count;
            }
        }

        /// <summary>收藏命令数量。</summary>
        public int favoriteCount
        {
            get
            {
                return m_Favorites.Count;
            }
        }

        /// <summary>GM 面板 UIData 整型 ID。</summary>
        public int panelUIID
        {
            get
            {
                return m_PanelUIID;
            }
        }

        /// <summary>开关面板的快捷键。</summary>
        public KeyCode toggleKey
        {
            get
            {
                return m_ToggleKey;
            }
            set
            {
                m_ToggleKey = value;
            }
        }

        /// <summary>是否启用快捷键开关面板。</summary>
        public bool enableHotkey
        {
            get
            {
                return m_EnableHotkey;
            }
            set
            {
                m_EnableHotkey = value;
            }
        }

        /// <summary>是否在初始化时注册内置通用命令。</summary>
        public bool registerBuiltinCommands
        {
            get
            {
                return m_RegisterBuiltinCommands;
            }
            set
            {
                m_RegisterBuiltinCommands = value;
            }
        }

        /// <summary>未注册命令的兜底处理，业务可转发给服务器。</summary>
        public Run<string[]> unhandledCommandHandler
        {
            get
            {
                return m_UnhandledCommandHandler;
            }
            set
            {
                m_UnhandledCommandHandler = value;
            }
        }

        /// <summary>输出文本变化事件。</summary>
        public RunEvent outputChangedEvent
        {
            get
            {
                return m_OutputChangedEvent;
            }
        }

        /// <summary>命令注册变化事件。</summary>
        public RunEvent commandsChangedEvent
        {
            get
            {
                return m_CommandsChangedEvent;
            }
        }

        /// <summary>配表预设变化事件。</summary>
        public RunEvent presetsChangedEvent
        {
            get
            {
                return m_PresetsChangedEvent;
            }
        }

        /// <summary>命令历史变化事件。</summary>
        public RunEvent historyChangedEvent
        {
            get
            {
                return m_HistoryChangedEvent;
            }
        }

        /// <summary>收藏变化事件。</summary>
        public RunEvent favoritesChangedEvent
        {
            get
            {
                return m_FavoritesChangedEvent;
            }
        }
    }
}
