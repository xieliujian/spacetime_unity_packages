namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 服务端 VersionEntry 的强类型快照，描述完整清单位置和当前版本号。
    /// </summary>
    public sealed class ResourceVersionEntry
    {
        /// <summary>清单文本编码，当前固定为 utf-8。</summary>
        public string encoding { get; }

        /// <summary>客户端可直接访问的当前清单基础地址。</summary>
        public string fileListBaseUrl { get; }

        /// <summary>入口指定的当前正 Int32 清单版本。</summary>
        public int fileListNo { get; }

        /// <summary>入口协议版本，当前固定为 1。</summary>
        public int schemaVersion { get; }

        /// <summary>
        /// 创建由严格入口解析器生成的不可变入口快照。
        /// </summary>
        /// <param name="encoding">已校验的清单编码。</param>
        /// <param name="fileListBaseUrl">已校验的清单基础地址。</param>
        /// <param name="fileListNo">当前清单版本号。</param>
        /// <param name="schemaVersion">当前入口协议版本。</param>
        internal ResourceVersionEntry(string encoding, string fileListBaseUrl, int fileListNo, int schemaVersion)
        {
            this.encoding = encoding;
            this.fileListBaseUrl = fileListBaseUrl;
            this.fileListNo = fileListNo;
            this.schemaVersion = schemaVersion;
        }
    }
}
