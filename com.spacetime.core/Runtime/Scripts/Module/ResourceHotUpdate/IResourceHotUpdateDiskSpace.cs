namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 为下载前容量检查提供平台磁盘剩余空间。
    /// </summary>
    public interface IResourceHotUpdateDiskSpace
    {
        /// <summary>
        /// 获取目标根目录所在存储的可用字节数。
        /// </summary>
        /// <param name="rootDirectory">目标资源或临时根目录。</param>
        /// <param name="availableBytes">成功时返回可用字节数。</param>
        /// <param name="error">失败时返回明确错误。</param>
        /// <returns>成功获取容量时返回 <c>true</c>。</returns>
        bool TryGetAvailableBytes(
            string rootDirectory,
            out long availableBytes,
            out ResourceHotUpdateError error);
    }
}
