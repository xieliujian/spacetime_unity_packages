namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 资源热更协议、本地状态和更新计划使用的稳定错误分类。
    /// </summary>
    public enum ResourceHotUpdateErrorCode
    {
        /// <summary>没有错误。</summary>
        None = 0,

        /// <summary>调用参数为空或类型不符合接口约定。</summary>
        InvalidArgument = 1,

        /// <summary>UTF-8、BOM 或换行格式不符合协议。</summary>
        InvalidEncoding = 2,

        /// <summary>入口 JSON 语法或字段集合不符合严格协议。</summary>
        InvalidJson = 3,

        /// <summary>入口 schema_version 不受当前客户端支持。</summary>
        InvalidSchemaVersion = 4,

        /// <summary>入口 file_list_base_url 不是可用的 HTTP 或 HTTPS 基础地址。</summary>
        InvalidFileListBaseUrl = 5,

        /// <summary>六字段清单行的列数、整数、MD5 或字段内容非法。</summary>
        InvalidManifest = 6,

        /// <summary>逻辑路径或对象 URL 包含绝对路径、穿越或非法字符。</summary>
        InvalidPath = 7,

        /// <summary>清单中同一个逻辑文件名出现多次。</summary>
        DuplicateFile = 8,

        /// <summary>清单中不同记录映射到同一个版本对象位置。</summary>
        DuplicateObject = 9,

        /// <summary>当前范围不支持非零 FileSubpackID。</summary>
        UnsupportedSubpack = 10,

        /// <summary>清单 zip 无法读取、成员不唯一或超过大小限制。</summary>
        InvalidZip = 11,

        /// <summary>本地文件系统读写、替换或删除失败。</summary>
        IoError = 12,

        /// <summary>外存清单指向的文件不存在。</summary>
        FileMissing = 13,

        /// <summary>外存文件内容 MD5 与记录不一致。</summary>
        Md5Mismatch = 14,

        /// <summary>网络下载失败、超时或返回非成功状态。</summary>
        DownloadFailed = 15,

        /// <summary>下载文件实际长度与协议传输大小不一致。</summary>
        SizeMismatch = 16,

        /// <summary>临时文件解压、替换或安装事务执行失败。</summary>
        InstallFailed = 17,

        /// <summary>已有资源更新协程正在运行，拒绝重复启动。</summary>
        Busy = 18,

        /// <summary>目标存储可用空间小于本轮下载所需的传输大小。</summary>
        InsufficientSpace = 19,
    }
}
