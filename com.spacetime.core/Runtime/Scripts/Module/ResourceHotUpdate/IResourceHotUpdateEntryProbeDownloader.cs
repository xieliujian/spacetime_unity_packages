namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 为入口探测提供独立短超时的可选下载能力；普通清单与资源仍使用常规下载超时。
    /// </summary>
    public interface IResourceHotUpdateEntryProbeDownloader
    {
        /// <summary>
        /// 以入口探测专用超时创建下载操作。
        /// </summary>
        /// <param name="url">待探测的完整入口地址。</param>
        /// <param name="destinationPath">入口临时文件绝对路径。</param>
        /// <param name="maxBytes">入口允许的最大字节数。</param>
        /// <returns>可交给 Unity 协程驱动的下载操作。</returns>
        IResourceHotUpdateDownloadOperation DownloadEntry(
            string url,
            string destinationPath,
            long maxBytes);
    }
}
