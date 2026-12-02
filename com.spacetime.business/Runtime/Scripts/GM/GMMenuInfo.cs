namespace ST.Business.GM
{
    /// <summary>
    /// GM 面板左侧菜单数据，保存菜单 ID、显示名与命令数量。
    /// </summary>
    public class GMMenuInfo
    {
        /// <summary>菜单 ID。</summary>
        public int menuID;

        /// <summary>菜单显示名。</summary>
        public string menuName;

        /// <summary>菜单内的命令数量。</summary>
        public int commandCount;

        /// <summary>菜单是否为收藏视图。</summary>
        public bool isFavorites;
    }
}