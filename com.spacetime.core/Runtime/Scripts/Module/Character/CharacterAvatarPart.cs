namespace ST.Core
{
    /// <summary>avatar 串中单个部件的外观描述，由 <see cref="AvatarStringParser"/> 填充。</summary>
    public struct CharacterAvatarPart
    {
        /// <summary>部件槽位名，例如 bodyp、hair、eye。</summary>
        public string partName;

        /// <summary>由首个材质名推导出的网格资源名，例如 bodyp00003。</summary>
        public string meshName;

        /// <summary>逗号分隔的材质资源名原文；为空表示该部件被屏蔽。</summary>
        public string materialListText;
    }
}
