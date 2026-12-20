namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 将 HTTP 下载抽象为 Unity 协程操作的细接口，便于 Editor 测试替换和 Android 适配。
    /// </summary>
    public interface IResourceHotUpdateDownloader
    {
        /// <summary>
        /// 创建把指定 URL 下载到绝对目标路径的操作。
        /// </summary>
        /// <param name="url">完整 HTTP 或 HTTPS 下载地址。</param>
        /// <param name="destinationPath">允许写入的文件绝对路径。</param>
        /// <param name="maxBytes">允许的最大字节数；超过时终止并清理临时文件。</param>
        /// <returns>可交给 Unity 协程驱动的下载操作。</returns>
        IResourceHotUpdateDownloadOperation Download(string url, string destinationPath, long maxBytes);
    }
}
