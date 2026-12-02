namespace ST.Business.GM
{
    /// <summary>
    /// 配表预设命令数据，由工程把生成的 GM 表行转换后交给 GM 模块。
    /// </summary>
    public class GMCommandPreset
    {
        /// <summary>菜单 ID，相同 ID 的命令归入同一菜单。</summary>
        public int menuID;

        /// <summary>菜单显示名。</summary>
        public string menuName;

        /// <summary>命令按钮显示名。</summary>
        public string buttonName;

        /// <summary>实际填充或执行的命令文本，可以带参数。</summary>
        public string command;

        /// <summary>命令说明。</summary>
        public string description;

        /// <summary>同一菜单内的排序值，越小越靠前。</summary>
        public int sort;
    }
}