using System;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 入口与清单下载、项目注入 URL 和失败清理测试。
    /// </summary>
    public sealed class ResourceHotUpdateBootstrapTest
    {
        /// <summary>测试使用的外部注入基础地址，不依赖真实内网 IP。</summary>
        const string k_BaseUrl = "http://10.11.12.13:9091/hotupdate/android";

        /// <summary>测试临时根目录。</summary>
        string m_TempRoot;

        /// <summary>系统文件适配器。</summary>
        SystemResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>内存响应下载器。</summary>
        FakeResourceHotUpdateDownloader m_Downloader;

        /// <summary>项目注入配置。</summary>
        ResourceHotUpdateOptions m_Options;

        /// <summary>每个测试使用独立临时目录和假下载器。</summary>
        [SetUp]
        public void SetUp()
        {
            string testRoot = Path.Combine(
                Path.GetTempPath(),
                "spacetime_resource_hotupdate_bootstrap_test_" + Guid.NewGuid().ToString("N"));
            m_TempRoot = Path.Combine(testRoot, "temp");
            Directory.CreateDirectory(m_TempRoot);
            m_FileSystem = new SystemResourceHotUpdateFileSystem();
            m_Downloader = new FakeResourceHotUpdateDownloader();
            m_Options = new ResourceHotUpdateOptions(
                k_BaseUrl + "/entry.json",
                Path.Combine(testRoot, "res"),
                m_TempRoot);
        }

        /// <summary>删除测试临时目录。</summary>
        [TearDown]
        public void TearDown()
        {
            string parent = Directory.GetParent(m_TempRoot).FullName;
            if (Directory.Exists(parent))
            {
                Directory.Delete(parent, true);
            }
        }

        /// <summary>空地址或非 HTTP 地址必须在构造配置时拒绝。</summary>
        [Test]
        public void OptionsRejectInvalidEntryUrls()
        {
            Assert.Throws<ArgumentException>(() => new ResourceHotUpdateOptions(string.Empty, "res", "temp"));
            Assert.Throws<ArgumentException>(() =>
                new ResourceHotUpdateOptions("ftp://host/entry.json", "res", "temp"));
            Assert.Throws<ArgumentException>(() =>
                new ResourceHotUpdateOptions("http://user:pass@host/entry.json", "res", "temp"));
            Assert.Throws<ArgumentException>(() =>
                new ResourceHotUpdateOptions(
                    "http://host/entry.json",
                    "res",
                    "temp",
                    fallbackEntryUrls: new[] { "ftp://backup/entry.json" }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ResourceHotUpdateOptions("http://host/entry.json", "res", "temp", packageVersion: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ResourceHotUpdateOptions("http://host/entry.json", "res", "temp", fileRetryCount: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ResourceHotUpdateOptions(
                    "http://host/entry.json",
                    "res",
                    "temp",
                    retryDelaySeconds: double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ResourceHotUpdateOptions(
                    "http://host/entry.json",
                    "res",
                    "temp",
                    maxConcurrentDownloads: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ResourceHotUpdateOptions(
                    "http://host/entry.json",
                    "res",
                    "temp",
                    entryProbeTimeoutSeconds: 0));
        }

        /// <summary>入口下载必须使用项目注入的 URL，并解析服务端返回的内网基础地址。</summary>
        [Test]
        public void DownloadEntryUsesInjectedUrlAndParsesBaseUrl()
        {
            string entryUrl = m_Options.entryUrl;
            m_Downloader.AddResponse(entryUrl, CreateEntryJson(k_BaseUrl, 2));
            ResourceHotUpdateBootstrap bootstrap = new ResourceHotUpdateBootstrap(
                m_Options,
                m_Downloader,
                m_FileSystem);
            bool callbackSuccess = false;
            ResourceVersionEntry callbackEntry = null;
            ResourceHotUpdateError callbackError = null;

            ResourceHotUpdateTestData.RunCoroutine(bootstrap.DownloadEntry(
                (success, entry, error) =>
                {
                    callbackSuccess = success;
                    callbackEntry = entry;
                    callbackError = error;
                }));

            Assert.IsTrue(callbackSuccess, callbackError == null ? string.Empty : callbackError.message);
            Assert.IsNotNull(callbackEntry);
            Assert.AreEqual(k_BaseUrl, callbackEntry.fileListBaseUrl);
            Assert.AreEqual(1, m_Downloader.requestedUrls.Count);
            Assert.AreEqual(entryUrl, m_Downloader.requestedUrls[0]);
            Assert.IsFalse(File.Exists(Path.Combine(m_TempRoot, "entry.json.tmp")));
        }

        /// <summary>清单下载地址由入口基础地址与版本组合，并解析 ZIP 为完整清单。</summary>
        [Test]
        public void DownloadManifestUsesEntryBaseAndParsesZip()
        {
            ResourceVersionEntry entry = ParseEntry(2);
            string row = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentA);
            byte[] zipBytes = ResourceHotUpdateTestData.CreateZipBytes(
                "file_list.txt",
                Encoding.UTF8.GetBytes(row + "\n"));
            string expectedUrl = k_BaseUrl + "/version_2/file_list.txt.zip";
            m_Downloader.AddResponse(expectedUrl, zipBytes);
            ResourceHotUpdateBootstrap bootstrap = new ResourceHotUpdateBootstrap(
                m_Options,
                m_Downloader,
                m_FileSystem);
            bool callbackSuccess = false;
            ResourceServerManifest callbackManifest = null;
            ResourceHotUpdateError callbackError = null;

            ResourceHotUpdateTestData.RunCoroutine(bootstrap.DownloadManifest(
                entry,
                (success, manifest, error) =>
                {
                    callbackSuccess = success;
                    callbackManifest = manifest;
                    callbackError = error;
                }));

            Assert.IsTrue(callbackSuccess, callbackError == null ? string.Empty : callbackError.message);
            Assert.IsNotNull(callbackManifest);
            Assert.AreEqual(1, callbackManifest.files.count);
            Assert.AreEqual(expectedUrl, m_Downloader.requestedUrls[0]);
        }

        /// <summary>入口下载失败必须回调明确错误，并清理假下载器可能留下的临时文件。</summary>
        [Test]
        public void DownloadEntryFailureReturnsErrorAndCleansTemporaryFile()
        {
            string entryUrl = m_Options.entryUrl;
            m_Downloader.AddFailure(entryUrl, "timeout");
            ResourceHotUpdateBootstrap bootstrap = new ResourceHotUpdateBootstrap(
                m_Options,
                m_Downloader,
                m_FileSystem);
            bool callbackSuccess = true;
            ResourceHotUpdateError callbackError = null;

            ResourceHotUpdateTestData.RunCoroutine(bootstrap.DownloadEntry(
                (success, entry, error) =>
                {
                    callbackSuccess = success;
                    callbackError = error;
                }));

            Assert.IsFalse(callbackSuccess);
            Assert.IsNotNull(callbackError);
            Assert.AreEqual(ResourceHotUpdateErrorCode.DownloadFailed, callbackError.code);
            Assert.IsFalse(File.Exists(Path.Combine(m_TempRoot, "entry.json.tmp")));
        }

        /// <summary>本地入口失败时必须按配置顺序请求下一个入口，并使用成功入口返回的基础地址。</summary>
        [Test]
        public void DownloadEntryFallsBackToCosAfterLocalFailure()
        {
            const string k_CosRoot =
                "https://spacetime-game-template-res-cdn-1251962014.cos.ap-shanghai.myqcloud.com";
            const string k_CosBaseUrl =
                k_CosRoot + "/android";
            string localEntryUrl = m_Options.entryUrl;
            string cosEntryUrl = k_CosRoot + "/versions/android/entry.json";
            ResourceHotUpdateOptions options = new ResourceHotUpdateOptions(
                localEntryUrl,
                Path.Combine(Directory.GetParent(m_TempRoot).FullName, "res"),
                m_TempRoot,
                fallbackEntryUrls: new[] { cosEntryUrl });
            m_Downloader.AddFailure(localEntryUrl, "connection refused");
            m_Downloader.AddResponse(cosEntryUrl, CreateEntryJson(k_CosBaseUrl, 7));
            ResourceHotUpdateBootstrap bootstrap = new ResourceHotUpdateBootstrap(
                options,
                m_Downloader,
                m_FileSystem);
            bool callbackSuccess = false;
            ResourceVersionEntry callbackEntry = null;
            ResourceHotUpdateError callbackError = null;

            ResourceHotUpdateTestData.RunCoroutine(bootstrap.DownloadEntry(
                (success, entry, error) =>
                {
                    callbackSuccess = success;
                    callbackEntry = entry;
                    callbackError = error;
                }));

            Assert.IsTrue(callbackSuccess, callbackError == null ? string.Empty : callbackError.message);
            Assert.IsNotNull(callbackEntry);
            Assert.AreEqual(k_CosBaseUrl, callbackEntry.fileListBaseUrl);
            Assert.AreEqual(7, callbackEntry.fileListNo);
            Assert.AreEqual(2, m_Downloader.requestedUrls.Count);
            Assert.AreEqual(localEntryUrl, m_Downloader.requestedUrls[0]);
            Assert.AreEqual(cosEntryUrl, m_Downloader.requestedUrls[1]);
        }

        /// <summary>构造测试入口字节。</summary>
        /// <param name="baseUrl">入口返回的基础地址。</param>
        /// <param name="fileListNo">清单版本。</param>
        /// <returns>入口 JSON 字节。</returns>
        static byte[] CreateEntryJson(string baseUrl, int fileListNo)
        {
            string json = string.Format(
                CultureInfo.InvariantCulture,
                "{{\"encoding\":\"utf-8\",\"file_list_base_url\":\"{0}\"," +
                    "\"file_list_no\":{1},\"schema_version\":1}}",
                baseUrl,
                fileListNo);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            return bytes;
        }

        /// <summary>解析测试入口对象。</summary>
        /// <param name="fileListNo">清单版本。</param>
        /// <returns>入口对象。</returns>
        static ResourceVersionEntry ParseEntry(int fileListNo)
        {
            byte[] json = CreateEntryJson(k_BaseUrl, fileListNo);
            bool parsed = ResourceHotUpdateProtocol.TryParseVersionEntry(json, out ResourceVersionEntry entry, out _);
            Assert.IsTrue(parsed);
            return entry;
        }
    }
}
