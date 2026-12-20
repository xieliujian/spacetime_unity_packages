using System;
using System.Collections;
using System.IO;
using System.Security;
using UnityEngine.Networking;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 使用 UnityWebRequest 和 DownloadHandlerFile 流式落盘的单文件下载操作。
    /// </summary>
    public sealed class UnityWebRequestDownloadOperation : IResourceHotUpdateDownloadOperation
    {
        /// <summary>需求请求地址。</summary>
        readonly string m_Url;

        /// <summary>下载临时文件绝对路径。</summary>
        readonly string m_DestinationPath;

        /// <summary>请求超时秒数。</summary>
        readonly int m_TimeoutSeconds;

        /// <summary>允许的最大下载字节数。</summary>
        readonly long m_MaxBytes;

        /// <summary>底层状态协程。</summary>
        readonly IEnumerator m_Enumerator;

        /// <summary>当前 UnityWebRequest，供取消和释放使用。</summary>
        UnityWebRequest m_Request;

        /// <summary>下载是否已经结束。</summary>
        bool m_IsDone;

        /// <summary>下载是否成功。</summary>
        bool m_IsSuccess;

        /// <summary>当前下载字节数。</summary>
        long m_DownloadedBytes;

        /// <summary>失败说明。</summary>
        string m_ErrorMessage;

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

        /// <summary>
        /// 创建一个尚未开始的流式下载操作。
        /// </summary>
        /// <param name="url">完整下载地址。</param>
        /// <param name="destinationPath">目标临时文件路径。</param>
        /// <param name="maxBytes">最大允许字节数。</param>
        /// <param name="timeoutSeconds">请求超时秒数。</param>
        internal UnityWebRequestDownloadOperation(
            string url,
            string destinationPath,
            long maxBytes,
            int timeoutSeconds)
        {
            m_Url = url;
            m_DestinationPath = destinationPath;
            m_MaxBytes = maxBytes;
            m_TimeoutSeconds = timeoutSeconds;
            m_ErrorMessage = string.Empty;
            m_Enumerator = RunDownload();
        }

        /// <summary>
        /// 推进底层下载协程。
        /// </summary>
        /// <returns>仍有后续帧时返回 <c>true</c>。</returns>
        public bool MoveNext()
        {
            bool hasNext = false;
            try
            {
                hasNext = m_Enumerator.MoveNext();
            }
            catch (Exception exception)
            {
                m_ErrorMessage = "下载操作异常: " + exception.Message;
                m_IsSuccess = false;
                TryDeleteDestination();
                hasNext = false;
            }

            if (!hasNext)
            {
                m_IsDone = true;
            }

            return hasNext;
        }

        /// <summary>Unity IEnumerator 不支持重置该下载操作。</summary>
        public void Reset()
        {
            throw new NotSupportedException("UnityWebRequestDownloadOperation 不支持 Reset");
        }

        /// <summary>释放请求并清理未成功下载的残留文件。</summary>
        public void Dispose()
        {
            DisposeRequest();
            bool shouldDeletePartial = !m_IsSuccess;
            if (shouldDeletePartial)
            {
                TryDeleteDestination();
            }
        }

        /// <summary>
        /// 创建目录、发送请求、监控大小并在结束后校验落盘长度。
        /// </summary>
        /// <returns>Unity 协程枚举器。</returns>
        IEnumerator RunDownload()
        {
            bool initialized = TryStartDownload(
                out UnityWebRequestAsyncOperation asyncOperation,
                out string setupError);
            if (!initialized)
            {
                SetFailure(setupError);
                yield break;
            }

            bool exceededLimit = false;
            while (!asyncOperation.isDone)
            {
                m_DownloadedBytes = (long)m_Request.downloadedBytes;
                bool tooLarge = m_MaxBytes >= 0 && m_DownloadedBytes > m_MaxBytes;
                if (tooLarge)
                {
                    exceededLimit = true;
                    AbortRequest();
                    break;
                }

                yield return null;
            }

            bool requestSucceeded = false;
            if (!exceededLimit)
            {
                requestSucceeded = m_Request.result == UnityWebRequest.Result.Success;
            }

            if (!requestSucceeded)
            {
                string failureMessage = exceededLimit ? "下载文件超过协议规定大小" : m_Request.error;
                if (string.IsNullOrEmpty(failureMessage))
                {
                    failureMessage = "网络下载失败";
                }

                SetFailure(failureMessage);
                yield break;
            }

            bool destinationExists = File.Exists(m_DestinationPath);
            long fileLength = destinationExists ? new FileInfo(m_DestinationPath).Length : -1;
            bool lengthValid = fileLength >= 0 && (m_MaxBytes < 0 || fileLength <= m_MaxBytes);
            if (!lengthValid)
            {
                SetFailure("下载文件不存在或超过大小上限");
                yield break;
            }

            m_DownloadedBytes = fileLength;
            m_IsSuccess = true;
            m_ErrorMessage = string.Empty;
        }

        /// <summary>
        /// 创建临时目录、清理旧残留并启动 UnityWebRequest；预期异常转为稳定错误文本。
        /// </summary>
        /// <param name="asyncOperation">成功时返回底层异步操作。</param>
        /// <param name="errorMessage">失败时返回错误说明。</param>
        /// <returns>请求已启动时返回 <c>true</c>。</returns>
        bool TryStartDownload(
            out UnityWebRequestAsyncOperation asyncOperation,
            out string errorMessage)
        {
            asyncOperation = null;
            errorMessage = string.Empty;
            try
            {
                string parentDirectory = Path.GetDirectoryName(m_DestinationPath);
                if (!string.IsNullOrEmpty(parentDirectory))
                {
                    Directory.CreateDirectory(parentDirectory);
                }

                bool destinationExists = File.Exists(m_DestinationPath);
                if (destinationExists)
                {
                    File.Delete(m_DestinationPath);
                }

                m_Request = UnityWebRequest.Get(m_Url);
                m_Request.timeout = m_TimeoutSeconds;
                m_Request.downloadHandler = new DownloadHandlerFile(m_DestinationPath);
                asyncOperation = m_Request.SendWebRequest();
                return true;
            }
            catch (Exception exception)
            {
                errorMessage = "初始化下载失败: " + exception.Message;
                DisposeRequest();
                TryDeleteDestination();
                return false;
            }
        }

        /// <summary>把失败状态写入操作并清理未完成临时文件。</summary>
        /// <param name="errorMessage">失败说明。</param>
        void SetFailure(string errorMessage)
        {
            m_ErrorMessage = errorMessage;
            m_IsSuccess = false;
            TryDeleteDestination();
        }

        /// <summary>尽力中止尚未结束的 UnityWebRequest，保留调用方原始错误。</summary>
        void AbortRequest()
        {
            if (m_Request == null)
            {
                return;
            }

            try
            {
                m_Request.Abort();
            }
            catch (Exception)
            {
                // 中止失败时仍由最后的临时文件清理兜底。
            }
        }

        /// <summary>尽力释放底层请求，确保释放阶段不向协程调用方抛出清理异常。</summary>
        void DisposeRequest()
        {
            if (m_Request == null)
            {
                return;
            }

            try
            {
                m_Request.Abort();
            }
            catch (Exception)
            {
                // 已完成的请求可能不允许再次中止，继续执行 Dispose。
            }

            try
            {
                m_Request.Dispose();
            }
            catch (Exception)
            {
                // 释放是尽力操作，调用方已经获得成功或失败结果。
            }

            m_Request = null;
        }

        /// <summary>下载失败后尽力清理半截临时文件。</summary>
        void TryDeleteDestination()
        {
            try
            {
                if (File.Exists(m_DestinationPath))
                {
                    File.Delete(m_DestinationPath);
                }
            }
            catch (IOException)
            {
                // 保留原始下载错误，后续安装前会覆盖同名临时文件。
            }
            catch (UnauthorizedAccessException)
            {
                // 保留原始下载错误，后续安装前会覆盖同名临时文件。
            }
            catch (SecurityException)
            {
                // 保留原始下载错误，后续安装前会覆盖同名临时文件。
            }
        }
    }
}
