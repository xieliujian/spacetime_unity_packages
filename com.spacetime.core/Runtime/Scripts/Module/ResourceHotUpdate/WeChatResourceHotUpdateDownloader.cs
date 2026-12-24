#if UNITY_WEBGL && !UNITY_EDITOR
using System;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 基于微信小游戏 wx.downloadFile 的资源热更下载器，负责下载到微信用户临时目录。
    /// </summary>
    public sealed class WeChatResourceHotUpdateDownloader :
        IResourceHotUpdateDownloader,
        IResourceHotUpdateEntryProbeDownloader
    {
        /// <summary>清单和资源请求超时秒数。</summary>
        readonly int m_TimeoutSeconds;

        /// <summary>单个入口候选探测超时秒数。</summary>
        readonly int m_EntryProbeTimeoutSeconds;

        /// <summary>创建使用微信下载接口的下载器。</summary>
        /// <param name="timeoutSeconds">清单和资源请求超时秒数。</param>
        /// <param name="entryProbeTimeoutSeconds">单个入口候选探测超时秒数。</param>
        public WeChatResourceHotUpdateDownloader(
            int timeoutSeconds = 15,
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

        /// <summary>创建微信用户目录下的单文件下载操作。</summary>
        /// <param name="url">完整 HTTP 或 HTTPS 地址。</param>
        /// <param name="destinationPath">微信虚拟根下的目标临时文件路径。</param>
        /// <param name="maxBytes">最大允许字节数。</param>
        /// <returns>可逐帧驱动的下载操作。</returns>
        public IResourceHotUpdateDownloadOperation Download(
            string url,
            string destinationPath,
            long maxBytes)
        {
            WeChatResourceHotUpdateDownloadOperation operation =
                new WeChatResourceHotUpdateDownloadOperation(
                    url,
                    destinationPath,
                    maxBytes,
                    m_TimeoutSeconds);
            return operation;
        }

        /// <summary>创建使用短超时的单个入口候选下载操作。</summary>
        /// <param name="url">入口完整地址。</param>
        /// <param name="destinationPath">微信虚拟根下的入口临时文件路径。</param>
        /// <param name="maxBytes">入口最大允许字节数。</param>
        /// <returns>可逐帧驱动的入口探测下载操作。</returns>
        public IResourceHotUpdateDownloadOperation DownloadEntry(
            string url,
            string destinationPath,
            long maxBytes)
        {
            WeChatResourceHotUpdateDownloadOperation operation =
                new WeChatResourceHotUpdateDownloadOperation(
                    url,
                    destinationPath,
                    maxBytes,
                    m_EntryProbeTimeoutSeconds);
            return operation;
        }
    }
}
#endif
