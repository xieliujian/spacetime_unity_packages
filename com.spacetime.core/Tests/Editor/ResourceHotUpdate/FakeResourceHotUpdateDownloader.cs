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

        /// <summary>已请求过的 URL 列表。</summary>
        readonly List<string> m_RequestedUrls = new List<string>();

        /// <summary>按时间顺序记录的全部请求地址。</summary>
        public IReadOnlyList<string> requestedUrls
        {
            get { return m_RequestedUrls; }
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
            else
            {
                m_Failures.TryGetValue(url, out failure);
            }

            m_Responses.TryGetValue(url, out byte[] response);
            return new FakeResourceHotUpdateDownloadOperation(
                destinationPath,
                maxBytes,
                response,
                failure);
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

        /// <summary>是否已开始并完成模拟传输。</summary>
        bool m_Started;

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
        internal FakeResourceHotUpdateDownloadOperation(
            string destinationPath,
            long maxBytes,
            byte[] response,
            string failure)
        {
            m_DestinationPath = destinationPath;
            m_MaxBytes = maxBytes;
            m_Response = response;
            m_Failure = failure;
        }

        /// <summary>首次推进时一次性完成模拟响应。</summary>
        /// <returns>始终返回 <c>false</c>，表示当次推进即完成。</returns>
        public bool MoveNext()
        {
            if (m_Started)
            {
                m_IsDone = true;
                return false;
            }

            m_Started = true;
            m_IsDone = true;
            if (!string.IsNullOrEmpty(m_Failure))
            {
                m_ErrorMessage = m_Failure;
                return false;
            }

            if (m_Response == null)
            {
                m_ErrorMessage = "fake response missing";
                return false;
            }

            if (m_MaxBytes >= 0 && m_Response.LongLength > m_MaxBytes)
            {
                m_ErrorMessage = "fake response exceeds max bytes";
                return false;
            }

            string parent = Path.GetDirectoryName(m_DestinationPath);
            if (!string.IsNullOrEmpty(parent))
            {
                Directory.CreateDirectory(parent);
            }

            File.WriteAllBytes(m_DestinationPath, m_Response);
            m_DownloadedBytes = m_Response.LongLength;
            m_IsSuccess = true;
            return false;
        }

        /// <summary>测试操作不支持重置。</summary>
        public void Reset()
        {
            throw new NotSupportedException();
        }

        /// <summary>测试操作无需释放网络资源。</summary>
        public void Dispose()
        {
        }
    }
}
