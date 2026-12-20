using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 资源下载测试使用的内存响应下载器，同时记录实际请求地址。
    /// </summary>
    public sealed class FakeResourceHotUpdateDownloader : IResourceHotUpdateDownloader
    {
        /// <summary>按 URL 保存的下载响应。</summary>
        readonly Dictionary<string, byte[]> m_Responses = new Dictionary<string, byte[]>();

        /// <summary>按 URL 保存的失败说明。</summary>
        readonly Dictionary<string, string> m_Failures = new Dictionary<string, string>();

        /// <summary>按 URL 保存的一次性失败队列，用于编排重试测试。</summary>
        readonly Dictionary<string, Queue<string>> m_ScriptedFailures =
            new Dictionary<string, Queue<string>>();

        /// <summary>按 URL 保存的分步下载推进次数。</summary>
        readonly Dictionary<string, int> m_ProgressiveSteps = new Dictionary<string, int>();

        /// <summary>按 URL 保存的一次性 MoveNext 异常队列。</summary>
        readonly Dictionary<string, Queue<string>> m_ScriptedThrows =
            new Dictionary<string, Queue<string>>();

        /// <summary>已请求过的 URL 列表。</summary>
        readonly List<string> m_RequestedUrls = new List<string>();

        /// <summary>已释放异常操作的数量。</summary>
        int m_DisposedOperationCount;

        /// <summary>按时间顺序记录的全部请求地址。</summary>
        public IReadOnlyList<string> requestedUrls
        {
            get { return m_RequestedUrls; }
        }

        /// <summary>已释放异常操作的数量。</summary>
        public int disposedOperationCount
        {
            get { return m_DisposedOperationCount; }
        }

        /// <summary>
        /// 为指定 URL 注册成功响应字节。
        /// </summary>
        /// <param name="url">完整下载地址。</param>
        /// <param name="data">响应字节。</param>
        public void AddResponse(string url, byte[] data)
        {
            m_Responses[url] = data;
        }

        /// <summary>
        /// 为指定 URL 注册需要多帧推进的响应，用于验证并发下载交错。
        /// </summary>
        /// <param name="url">完整下载地址。</param>
        /// <param name="data">响应字节。</param>
        /// <param name="stepCount">完成下载所需的 MoveNext 次数。</param>
        public void AddProgressiveResponse(string url, byte[] data, int stepCount)
        {
            if (stepCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(stepCount));
            }

            m_Responses[url] = data;
            m_ProgressiveSteps[url] = stepCount;
        }

        /// <summary>
        /// 为指定 URL 追加一次在 MoveNext 中抛异常的下载操作。
        /// </summary>
        /// <param name="url">完整下载地址。</param>
        /// <param name="message">异常说明。</param>
        public void AddThrowOnce(string url, string message)
        {
            bool hasQueue = m_ScriptedThrows.TryGetValue(url, out Queue<string> throws);
            if (!hasQueue)
            {
                throws = new Queue<string>();
                m_ScriptedThrows.Add(url, throws);
            }

            throws.Enqueue(message);
        }

        /// <summary>
        /// 为指定 URL 注册下载失败。
        /// </summary>
        /// <param name="url">完整下载地址。</param>
        /// <param name="errorMessage">失败说明。</param>
        public void AddFailure(string url, string errorMessage)
        {
            m_Failures[url] = errorMessage;
        }

        /// <summary>
        /// 为指定 URL 追加一次失败响应，耗尽后继续使用固定响应。
        /// </summary>
        /// <param name="url">完整下载地址。</param>
        /// <param name="errorMessage">失败说明。</param>
        public void AddFailureOnce(string url, string errorMessage)
        {
            bool hasQueue = m_ScriptedFailures.TryGetValue(url, out Queue<string> failures);
            if (!hasQueue)
            {
                failures = new Queue<string>();
                m_ScriptedFailures.Add(url, failures);
            }

            failures.Enqueue(errorMessage);
        }

        /// <summary>
        /// 创建立即完成的下载操作。
        /// </summary>
        /// <param name="url">完整下载地址。</param>
        /// <param name="destinationPath">目标绝对路径。</param>
        /// <param name="maxBytes">最大允许字节数。</param>
        /// <returns>测试下载操作。</returns>
        public IResourceHotUpdateDownloadOperation Download(
            string url,
            string destinationPath,
            long maxBytes)
        {
            m_RequestedUrls.Add(url);
            string failure = string.Empty;
            bool hasScriptedFailure = m_ScriptedFailures.TryGetValue(url, out Queue<string> failures) &&
                failures.Count > 0;
            if (hasScriptedFailure)
            {
                failure = failures.Dequeue();
            }

            Queue<string> throws = null;
            bool hasThrow = !hasScriptedFailure && m_ScriptedThrows.TryGetValue(url, out throws) &&
                throws.Count > 0;
            if (hasThrow)
            {
                string throwMessage = throws.Dequeue();
                return new ThrowingResourceHotUpdateDownloadOperation(throwMessage, OnOperationDisposed);
            }

            if (!hasScriptedFailure)
            {
                m_Failures.TryGetValue(url, out failure);
            }

            m_Responses.TryGetValue(url, out byte[] response);
            int stepCount = 1;
            bool hasSteps = m_ProgressiveSteps.TryGetValue(url, out int configuredSteps);
            if (hasSteps)
            {
                stepCount = configuredSteps;
            }

            return new FakeResourceHotUpdateDownloadOperation(
                destinationPath,
                maxBytes,
                response,
                failure,
                stepCount);
        }

        /// <summary>记录异常下载操作已被释放。</summary>
        void OnOperationDisposed()
        {
            ++m_DisposedOperationCount;
        }
    }

    /// <summary>
    /// 首次 MoveNext 时把内存响应写入磁盘的测试下载操作。
    /// </summary>
    sealed class FakeResourceHotUpdateDownloadOperation : IResourceHotUpdateDownloadOperation
    {
        /// <summary>目标绝对路径。</summary>
        readonly string m_DestinationPath;

        /// <summary>最大允许字节数。</summary>
        readonly long m_MaxBytes;

        /// <summary>预置响应字节。</summary>
        readonly byte[] m_Response;

        /// <summary>预置失败说明。</summary>
        readonly string m_Failure;

        /// <summary>完成模拟传输需要的总推进次数。</summary>
        readonly int m_TotalSteps;

        /// <summary>是否已开始并完成模拟传输。</summary>
        bool m_Started;

        /// <summary>已完成的模拟推进次数。</summary>
        int m_CompletedSteps;

        /// <summary>是否完成。</summary>
        bool m_IsDone;

        /// <summary>是否成功。</summary>
        bool m_IsSuccess;

        /// <summary>下载字节数。</summary>
        long m_DownloadedBytes;

        /// <summary>错误说明。</summary>
        string m_ErrorMessage = string.Empty;

        /// <summary>测试操作是否完成。</summary>
        public bool isDone
        {
            get { return m_IsDone; }
        }

        /// <summary>测试操作是否成功。</summary>
        public bool isSuccess
        {
            get { return m_IsSuccess; }
        }

        /// <summary>模拟下载字节数。</summary>
        public long downloadedBytes
        {
            get { return m_DownloadedBytes; }
        }

        /// <summary>模拟失败说明。</summary>
        public string errorMessage
        {
            get { return m_ErrorMessage; }
        }

        /// <summary>协程当前值。</summary>
        public object Current
        {
            get { return null; }
        }

        /// <summary>
        /// 创建内存响应操作。
        /// </summary>
        /// <param name="destinationPath">目标绝对路径。</param>
        /// <param name="maxBytes">最大允许字节数。</param>
        /// <param name="response">预置响应。</param>
        /// <param name="failure">预置失败说明。</param>
        /// <param name="totalSteps">完成下载需要的总推进次数。</param>
        internal FakeResourceHotUpdateDownloadOperation(
            string destinationPath,
            long maxBytes,
            byte[] response,
            string failure,
            int totalSteps)
        {
            m_DestinationPath = destinationPath;
            m_MaxBytes = maxBytes;
            m_Response = response;
            m_Failure = failure;
            m_TotalSteps = totalSteps;
        }

        /// <summary>按配置步数写入响应前缀，最后一步完成模拟下载。</summary>
        /// <returns>仍有后续步骤时返回 <c>true</c>，完成或失败时返回 <c>false</c>。</returns>
        public bool MoveNext()
        {
            if (!m_Started)
            {
                m_Started = true;
                if (!string.IsNullOrEmpty(m_Failure))
                {
                    m_ErrorMessage = m_Failure;
                    m_IsDone = true;
                    return false;
                }

                if (m_Response == null)
                {
                    m_ErrorMessage = "fake response missing";
                    m_IsDone = true;
                    return false;
                }

                if (m_MaxBytes >= 0 && m_Response.LongLength > m_MaxBytes)
                {
                    m_ErrorMessage = "fake response exceeds max bytes";
                    m_IsDone = true;
                    return false;
                }

                string parent = Path.GetDirectoryName(m_DestinationPath);
                if (!string.IsNullOrEmpty(parent))
                {
                    Directory.CreateDirectory(parent);
                }
            }

            ++m_CompletedSteps;
            int stepBytes = m_Response.Length * m_CompletedSteps / m_TotalSteps;
            using (FileStream stream = new FileStream(
                m_DestinationPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.Read))
            {
                stream.Write(m_Response, 0, stepBytes);
            }

            m_DownloadedBytes = stepBytes;
            bool completed = m_CompletedSteps >= m_TotalSteps;
            if (!completed)
            {
                return true;
            }

            m_IsDone = true;
            m_IsSuccess = true;
            return false;
        }

        /// <summary>测试操作不支持重置。</summary>
        public void Reset()
        {
            throw new NotSupportedException();
        }

        /// <summary>未成功时删除可能残留的半截目标文件。</summary>
        public void Dispose()
        {
            bool shouldDelete = !m_IsSuccess && File.Exists(m_DestinationPath);
            if (shouldDelete)
            {
                File.Delete(m_DestinationPath);
            }
        }
    }
}
