using ST.Core;

namespace ST.Business.GM
{
    /// <summary>
    /// 单条 GM 命令的注册数据，保存命令名、显示标题、描述、菜单归属与执行回调。
    /// </summary>
    public class GMCommandInfo
    {
        /// <summary>命令名，注册时保留原始大小写，比较时忽略大小写。</summary>
        public string command;

        /// <summary>界面上显示的命令标题，为空时使用命令名。</summary>
        public string buttonName;

        /// <summary>命令用途说明，显示在面板描述区域。</summary>
        public string description;

        /// <summary>命令所属菜单 ID，客户端注册命令使用 <see cref="GMDefine.MENU_CLIENT"/>。</summary>
        public int menuID;

        /// <summary>命令是否来自配表预设。</summary>
        public bool isPreset;

        /// <summary>命令执行回调，参数为按空格拆分后的完整命令参数；预设命令可为 null。</summary>
        public Run<string[]> handler;
    }
}