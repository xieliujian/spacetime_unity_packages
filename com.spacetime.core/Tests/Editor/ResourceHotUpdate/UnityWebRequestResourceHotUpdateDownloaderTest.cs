using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 使用本机临时 TCP HTTP 服务验证 UnityWebRequest 流式下载、大小限制和失败清理。
    /// </summary>
    public sealed class UnityWebRequestResourceHotUpdateDownloaderTest
    {
        /// <summary>本次测试的临时根目录。</summary>
        string m_TestRoot;

        /// <summary>下载目标临时文件。</summary>
        string m_DestinationPath;

        /// <summary>本机随机端口监听器。</summary>
        TcpListener m_Listener;

        /// <summary>本次测试请求的完整地址。</summary>
        string m_Url;

        /// <summary>服务端后台任务。</summary>
        Task m_ServerTask;

        /// <summary>服务端非预期异常文本。</summary>
        string m_ServerError;

        /// <summary>创建隔离临时目录和本机随机端口监听器。</summary>
        [SetUp]
        public void SetUp()
        {
            m_TestRoot = Path.Combine(
                Path.GetTempPath(),
                "spacetime_resource_hotupdate_http_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_TestRoot);
            m_DestinationPath = Path.Combine(m_TestRoot, "download", "asset.bin");
            m_Listener = new TcpListener(IPAddress.Loopback, 0);
            m_Listener.Start();
            IPEndPoint endpoint = (IPEndPoint)m_Listener.LocalEndpoint;
            m_Url = string.Format(
                CultureInfo.InvariantCulture,
                "http://127.0.0.1:{0}/asset.bin",
                endpoint.Port);
            m_ServerError = string.Empty;
        }

        /// <summary>停止监听并清理临时文件，确保失败测试不会留下后台服务。</summary>
        [TearDown]
        public void TearDown()
        {
            if (m_Listener != null)
            {
                m_Listener.Stop();
                m_Listener = null;
            }

            if (Directory.Exists(m_TestRoot))
            {
                Directory.Delete(m_TestRoot, true);
            }
        }

        /// <summary>本地 HTTP 成功响应应流式落盘并报告真实文件长度。</summary>
        [Test]
        public void DownloadStreamsSuccessResponseToDestination()
        {
            byte[] payload = Encoding.UTF8.GetBytes("local-http-resource-payload");
            StartServer("200 OK", payload);
            UnityWebRequestResourceHotUpdateDownloader downloader =
                new UnityWebRequestResourceHotUpdateDownloader(15);
            IResourceHotUpdateDownloadOperation operation = downloader.Download(
                m_Url,
                m_DestinationPath,
                payload.Length);
            bool success;
            long downloadedBytes;
            string errorMessage;
            try
            {
                ResourceHotUpdateTestData.RunCoroutine(operation);
                success = operation.isSuccess;
                downloadedBytes = operation.downloadedBytes;
                errorMessage = operation.errorMessage;
            }
            finally
            {
                operation.Dispose();
            }

            WaitForServer();
            Assert.IsTrue(success, errorMessage);
            Assert.AreEqual(payload.Length, downloadedBytes);
            CollectionAssert.AreEqual(payload, File.ReadAllBytes(m_DestinationPath));
            Assert.IsEmpty(m_ServerError);
        }

        /// <summary>下载器必须实现独立入口探测能力，并拒绝非正探测超时。</summary>
        [Test]
        public void DownloaderSupportsSeparateEntryProbeTimeout()
        {
            UnityWebRequestResourceHotUpdateDownloader downloader =
                new UnityWebRequestResourceHotUpdateDownloader(15, 2);

            Assert.IsInstanceOf<IResourceHotUpdateEntryProbeDownloader>(downloader);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new UnityWebRequestResourceHotUpdateDownloader(15, 0));
        }

        /// <summary>响应实际字节数超过上限时操作必须失败并删除半截临时文件。</summary>
        [Test]
        public void DownloadRejectsResponseExceedingMaximum()
        {
            byte[] payload = Encoding.UTF8.GetBytes("oversized-local-http-payload");
            StartServer("200 OK", payload);
            UnityWebRequestResourceHotUpdateDownloader downloader =
                new UnityWebRequestResourceHotUpdateDownloader(15);
            IResourceHotUpdateDownloadOperation operation = downloader.Download(
                m_Url,
                m_DestinationPath,
                payload.Length - 1);
            bool success;
            string errorMessage;
            try
            {
                ResourceHotUpdateTestData.RunCoroutine(operation);
                success = operation.isSuccess;
                errorMessage = operation.errorMessage;
            }
            finally
            {
                operation.Dispose();
            }

            WaitForServer();
            Assert.IsFalse(success);
            StringAssert.Contains("超过", errorMessage);
            Assert.IsFalse(File.Exists(m_DestinationPath));
        }

        /// <summary>HTTP 非成功状态必须使操作失败并清除可能存在的临时文件。</summary>
        [Test]
        public void DownloadReportsHttpErrorAndCleansDestination()
        {
            byte[] payload = Encoding.UTF8.GetBytes("not-found");
            StartServer("404 Not Found", payload);
            UnityWebRequestResourceHotUpdateDownloader downloader =
                new UnityWebRequestResourceHotUpdateDownloader(15);
            IResourceHotUpdateDownloadOperation operation = downloader.Download(
                m_Url,
                m_DestinationPath,
                1024);
            bool success;
            string errorMessage;
            try
            {
                ResourceHotUpdateTestData.RunCoroutine(operation);
                success = operation.isSuccess;
                errorMessage = operation.errorMessage;
            }
            finally
            {
                operation.Dispose();
            }

            WaitForServer();
            Assert.IsFalse(success);
            Assert.IsNotEmpty(errorMessage);
            Assert.IsFalse(File.Exists(m_DestinationPath));
        }

        /// <summary>启动一次本机响应服务。</summary>
        /// <param name="statusCode">HTTP 状态行。</param>
        /// <param name="payload">响应正文。</param>
        void StartServer(string statusCode, byte[] payload)
        {
            m_ServerTask = Task.Run(() => ServeSingleResponse(statusCode, payload));
        }

        /// <summary>接受一个连接、读取请求并写回指定响应。</summary>
        /// <param name="statusCode">HTTP 状态行。</param>
        /// <param name="payload">响应正文。</param>
        void ServeSingleResponse(string statusCode, byte[] payload)
        {
            try
            {
                using (TcpClient client = m_Listener.AcceptTcpClient())
                using (NetworkStream stream = client.GetStream())
                {
                    byte[] requestBuffer = new byte[4096];
                    stream.Read(requestBuffer, 0, requestBuffer.Length);
                    StringBuilder headerBuilder = new StringBuilder();
                    headerBuilder.Append("HTTP/1.1 ");
                    headerBuilder.Append(statusCode);
                    headerBuilder.Append("\r\nContent-Length: ");
                    headerBuilder.Append(payload.Length.ToString(CultureInfo.InvariantCulture));
                    headerBuilder.Append("\r\nContent-Type: application/octet-stream\r\n");
                    headerBuilder.Append("Connection: close\r\n\r\n");
                    byte[] headerBytes = Encoding.ASCII.GetBytes(headerBuilder.ToString());
                    stream.Write(headerBytes, 0, headerBytes.Length);
                    stream.Write(payload, 0, payload.Length);
                    stream.Flush();
                }
            }
            catch (IOException)
            {
                // 超过大小限制时客户端会主动断开，属于失败测试的预期行为。
            }
            catch (SocketException)
            {
                // 清理阶段停止监听也会中断连接，不覆盖测试断言。
            }
            catch (ObjectDisposedException)
            {
                // Teardown 停止监听后允许后台任务以对象释放结束。
            }
            catch (Exception exception)
            {
                m_ServerError = exception.ToString();
            }
        }

        /// <summary>等待本机服务任务结束并报告非预期后台异常。</summary>
        void WaitForServer()
        {
            bool completed = m_ServerTask.Wait(5000);
            if (!completed)
            {
                m_Listener.Stop();
            }

            Assert.IsTrue(completed, "本机 HTTP 服务响应超时");
            Assert.IsEmpty(m_ServerError);
        }
    }
}
