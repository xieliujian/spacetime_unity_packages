namespace ST.Business.GM
{
    /// <summary>
    /// GM 模块常量定义，集中放置面板路径、菜单 ID、持久化键名与运行上限。
    /// </summary>
    public static class GMDefine
    {
        // 面板定义
        public const int PANEL_UI_ID = 9001; // GM 面板的 UIData 整型 ID
        public const int DEBUG_INFO_UI_ID = 9002; // 调试信息面板的 UIData 整型 ID

#if UI_ASSETBUNDLE
        public const string PANEL_PATH = "ui/prefab/"; // GM 面板 Bundle 目录
        public const string PANEL_SUFFIX = ""; // Bundle 内资源不再拼 Prefab 后缀
#else
        public const string PANEL_PATH = "UI/prefab/"; // GM 面板 Prefab 目录，对应工程 Assets/UI/prefab/
        public const string PANEL_SUFFIX = ".prefab"; // GM 面板 Prefab 后缀
#endif

        public const string PANEL_FILENAME = "GMBoxPanel"; // GM 面板 Prefab 文件名
        public const string DEBUG_INFO_FILENAME = "ShellDebugInfo"; // 调试信息面板 Prefab 文件名
        public const int PANEL_SORT_INDEX = 1000; // 面板同层排序索引，保证位于普通面板之上

        // 菜单定义
        public const int MENU_ALL = 0; // 全部命令菜单 ID
        public const int MENU_FAVORITES = -1; // 收藏菜单 ID
        public const int MENU_CLIENT = -2; // 客户端代码注册命令菜单 ID
        public const int MENU_OTHER = -3; // 未分组预设命令菜单 ID

        // 表定义
        public const string GM_TABLE_NAME = "gm_list"; // GM 预设命令表名

        // 运行上限
        public const int HISTORY_LIMIT = 40; // 命令历史最大保存条数
        public const int OUTPUT_MAX_LINES = 300; // 输出区最大保留行数
        public const int OUTPUT_MAX_CHARS = 20000; // 输出区最大保留字符数

        // 持久化键名
        public const string PREF_HISTORY = "ST_GM_History"; // 命令历史持久化键
        public const string PREF_FAVORITES = "ST_GM_Favorites"; // 收藏命令持久化键
        public const string PREF_SEND_AND_CLOSE = "ST_GM_SendAndClose"; // 发送后关闭开关持久化键
        public const string PREF_CARRY_EXECUTE = "ST_GM_CarryExecute"; // 点击命令后立即执行开关持久化键
        public const string PREF_PANEL_ALPHA = "ST_GM_PanelAlpha"; // 面板背景透明度持久化键
    }
}
