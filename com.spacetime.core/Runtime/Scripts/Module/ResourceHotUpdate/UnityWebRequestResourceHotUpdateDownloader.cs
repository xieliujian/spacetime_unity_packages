using System;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// UnityWebRequest 实现的资源热更下载器，只负责 HTTP 流式落盘与大小上限。
    /// </summary>
    public sealed class UnityWebRequestResourceHotUpdateDownloader :
        IResourceHotUpdateDownloader,
        IResourceHotUpdateEntryProbeDownloader
    {
        /// <summary>单次请求超时秒数。</summary>
        readonly int m_TimeoutSeconds;

        /// <summary>单个入口候选的探测超时秒数。</summary>
        readonly int m_EntryProbeTimeoutSeconds;

        /// <summary>
        /// 创建下载器。
        /// </summary>
        /// <param name="timeoutSeconds">清单和资源请求超时秒数。</param>
        /// <param name="entryProbeTimeoutSeconds">单个入口候选探测超时秒数。</param>
        public UnityWebRequestResourceHotUpdateDownloader(
            int timeoutSeconds,
            int entryProbeTimeoutSeconds = 2)
        {
            if (timeoutSeconds <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(timeoutSeconds), "请求超时必须大于 0");
            }

            if (entryProbeTimeoutSeconds <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(entryProbeTimeoutSeconds),
                    "入口探测超时必须大于 0");
            }

            m_TimeoutSeconds = timeoutSeconds;
            m_EntryProbeTimeoutSeconds = entryProbeTimeoutSeconds;
        }

        /// <summary>
        /// 创建单文件流式下载操作。
        /// </summary>
        /// <param name="url">完整 HTTP 或 HTTPS 地址。</param>
        /// <param name="destinationPath">目标临时文件绝对路径。</param>
        /// <param name="maxBytes">最大允许字节数。</param>
        /// <returns>可交给 Unity 协程驱动的下载操作。</returns>
        public IResourceHotUpdateDownloadOperation Download(
            string url,
            string destinationPath,
            long maxBytes)
        {
            UnityWebRequestDownloadOperation operation = new UnityWebRequestDownloadOperation(
                url,
                destinationPath,
                maxBytes,
                m_TimeoutSeconds);
            return operation;
        }

        /// <summary>创建使用短超时的单个入口候选探测操作。</summary>
        /// <param name="url">入口完整地址。</param>
        /// <param name="destinationPath">入口临时文件绝对路径。</param>
        /// <param name="maxBytes">入口最大允许字节数。</param>
        /// <returns>可驱动并自动取消的入口探测操作。</returns>
        public IResourceHotUpdateDownloadOperation DownloadEntry(
            string url,
            string destinationPath,
            long maxBytes)
        {
            UnityWebRequestDownloadOperation operation = new UnityWebRequestDownloadOperation(
                url,
                destinationPath,
                maxBytes,
                m_EntryProbeTimeoutSeconds);
            return operation;
        }
    }
}
