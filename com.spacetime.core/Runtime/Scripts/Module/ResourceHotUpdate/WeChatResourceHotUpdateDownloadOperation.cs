#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using ST.Core.Native;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 把微信小游戏 wx.downloadFile 任务包装为热更编排器可逐帧驱动的单文件操作。
    /// </summary>
    public sealed class WeChatResourceHotUpdateDownloadOperation : IResourceHotUpdateDownloadOperation
    {
        /// <summary>微信原生下载任务句柄；零表示启动失败。</summary>
        int m_Handle;

        /// <summary>下载是否已经结束。</summary>
        bool m_IsDone;

        /// <summary>下载是否成功并在微信用户目录生成完整文件。</summary>
        bool m_IsSuccess;

        /// <summary>当前已写入字节数。</summary>
        long m_DownloadedBytes;

        /// <summary>失败说明。</summary>
        string m_ErrorMessage = string.Empty;

        /// <summary>是否已经释放原生任务。</summary>
        bool m_IsDisposed;

        /// <summary>下载是否已经结束。</summary>
        public bool isDone
        {
            get { return m_IsDone; }
        }

        /// <summary>下载结束后是否成功。</summary>
        public bool isSuccess
        {
            get { return m_IsSuccess; }
        }

        /// <summary>当前已下载字节数。</summary>
        public long downloadedBytes
        {
            get { return m_DownloadedBytes; }
        }

        /// <summary>失败说明。</summary>
        public string errorMessage
        {
            get { return m_ErrorMessage; }
        }

        /// <summary>当前协程产出值。</summary>
        public object Current
        {
            get { return null; }
        }

        /// <summary>创建并立即发起一个微信下载任务。</summary>
        /// <param name="url">完整下载地址。</param>
        /// <param name="destinationPath">微信虚拟根下的目标临时文件路径。</param>
        /// <param name="maxBytes">最大允许字节数。</param>
        /// <param name="timeoutSeconds">请求超时秒数。</param>
        internal WeChatResourceHotUpdateDownloadOperation(
            string url,
            string destinationPath,
            long maxBytes,
            int timeoutSeconds)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                m_ErrorMessage = "微信下载地址为空";
                m_IsDone = true;
                return;
            }

            if (string.IsNullOrWhiteSpace(destinationPath))
            {
                m_ErrorMessage = "微信下载目标路径为空";
                m_IsDone = true;
                return;
            }

            long timeoutMilliseconds = (long)timeoutSeconds * 1000L;
            int nativeTimeout = timeoutMilliseconds > int.MaxValue
                ? int.MaxValue
                : (int)timeoutMilliseconds;
            try
            {
                m_Handle = WeChatNative.StartDownload(
                    url,
                    destinationPath,
                    (double)maxBytes,
                    nativeTimeout);
            }
            catch (Exception exception) when (exception is System.IO.IOException ||
                exception is ArgumentException || exception is NotSupportedException)
            {
                m_ErrorMessage = exception.Message;
                m_IsDone = true;
                m_IsSuccess = false;
            }
        }

        /// <summary>轮询微信下载任务并更新进度与终态。</summary>
        /// <returns>任务仍在运行且需要下一帧继续时返回 true。</returns>
        public bool MoveNext()
        {
            if (m_IsDone)
            {
                return false;
            }

            if (m_Handle <= 0)
            {
                m_ErrorMessage = string.IsNullOrEmpty(m_ErrorMessage) ? "微信下载任务句柄无效" : m_ErrorMessage;
                m_IsDone = true;
                m_IsSuccess = false;
                return false;
            }

            long downloadedBytes = WeChatNative.GetDownloadedBytes(m_Handle);
            if (downloadedBytes > m_DownloadedBytes)
            {
                m_DownloadedBytes = downloadedBytes;
            }

            int state = WeChatNative.PollDownloadState(m_Handle);
            if (state == 0)
            {
                return true;
            }

            m_IsDone = true;
            if (state == 1)
            {
                m_IsSuccess = true;
                m_ErrorMessage = string.Empty;
                return false;
            }

            m_IsSuccess = false;
            string detail = WeChatNative.TakeLastError();
            m_ErrorMessage = string.IsNullOrEmpty(detail) ? "微信小游戏资源下载失败" : detail;
            return false;
        }

        /// <summary>微信下载操作不支持重置。</summary>
        public void Reset()
        {
            throw new NotSupportedException("WeChatResourceHotUpdateDownloadOperation 不支持 Reset");
        }

        /// <summary>取消或释放原生下载任务，失败时清理未完成的残留文件。</summary>
        public void Dispose()
        {
            if (m_IsDisposed)
            {
                return;
            }

            m_IsDisposed = true;
            int handle = m_Handle;
            m_Handle = 0;
            if (handle > 0)
            {
                bool deletePartial = !m_IsSuccess;
                try
                {
                    WeChatNative.DisposeDownload(handle, deletePartial);
                }
                catch (Exception)
                {
                    // 释放阶段不能覆盖已经确定的下载或校验结果。
                }
            }
        }
    }
}
#endif
