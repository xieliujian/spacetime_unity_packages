namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 六字段资源清单中的一条经过协议校验的不可变记录。
    /// </summary>
    public sealed class ResourceFileInfo
    {
        /// <summary>客户端资源根目录下的逻辑相对路径。</summary>
        public string name { get; }

        /// <summary>该记录最后新增或变化时的版本号。</summary>
        public int fileVersion { get; }

        /// <summary>最终传输对象的大小；zip 对象记录压缩包大小。</summary>
        public int fileSize { get; }

        /// <summary>解压后原始文件内容的 32 位小写 MD5。</summary>
        public string fileMd5 { get; }

        /// <summary>相对于入口 file_list_base_url 的传输对象地址。</summary>
        public string fileUrl { get; }

        /// <summary>兼容协议保留字段，当前固定为 0。</summary>
        public int fileSubpackId { get; }

        /// <summary>当前 URL 是否表示单成员压缩传输对象。</summary>
        public bool isCompressed { get; }

        /// <summary>
        /// 创建由协议解析器生成且已完成字段校验的资源记录。
        /// </summary>
        /// <param name="name">逻辑相对路径。</param>
        /// <param name="fileVersion">行版本号。</param>
        /// <param name="fileSize">传输对象大小。</param>
        /// <param name="fileMd5">原始内容 MD5。</param>
        /// <param name="fileUrl">相对对象 URL。</param>
        /// <param name="fileSubpackId">分包字段，当前必须为 0。</param>
        /// <param name="isCompressed">是否为压缩传输对象。</param>
        internal ResourceFileInfo(
            string name,
            int fileVersion,
            int fileSize,
            string fileMd5,
            string fileUrl,
            int fileSubpackId,
            bool isCompressed)
        {
            this.name = name;
            this.fileVersion = fileVersion;
            this.fileSize = fileSize;
            this.fileMd5 = fileMd5;
            this.fileUrl = fileUrl;
            this.fileSubpackId = fileSubpackId;
            this.isCompressed = isCompressed;
        }
    }
}
