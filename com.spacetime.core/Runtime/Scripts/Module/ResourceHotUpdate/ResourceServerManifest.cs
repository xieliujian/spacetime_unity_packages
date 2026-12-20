namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 当前 FileListNo 对应的服务端完整资源清单。
    /// </summary>
    public sealed class ResourceServerManifest
    {
        /// <summary>清单顶层记录的当前版本号。</summary>
        public int fileListNo { get; }

        /// <summary>完整资源记录集合，可混合引用多个历史版本目录。</summary>
        public ResourceFileList files { get; }

        /// <summary>
        /// 创建经过协议校验的服务端完整清单。
        /// </summary>
        /// <param name="fileListNo">入口指定的当前清单版本。</param>
        /// <param name="files">完整资源记录集合。</param>
        internal ResourceServerManifest(int fileListNo, ResourceFileList files)
        {
            this.fileListNo = fileListNo;
            this.files = files;
        }
    }
}
