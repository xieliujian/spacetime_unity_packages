using System;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 单文件下载、解压、MD5 校验、事务替换和清理测试。
    /// </summary>
    public sealed class ResourceHotUpdateFileInstallerTest
    {
        /// <summary>测试注入基础地址。</summary>
        const string k_BaseUrl = "http://10.11.12.13:9091/hotupdate/android";

        /// <summary>测试根目录。</summary>
        string m_TestRoot;

        /// <summary>外存资源根目录。</summary>
        string m_ResourceRoot;

        /// <summary>临时根目录。</summary>
        string m_TempRoot;

        /// <summary>系统文件系统。</summary>
        SystemResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>外存事务存储。</summary>
        ResourceExternalFileStore m_Store;

        /// <summary>内存响应下载器。</summary>
        FakeResourceHotUpdateDownloader m_Downloader;

        /// <summary>测试入口。</summary>
        ResourceVersionEntry m_Entry;

        /// <summary>当前外存有效清单。</summary>
        ResourceFileList m_ExternalFiles;

        /// <summary>安装器。</summary>
        ResourceHotUpdateFileInstaller m_Installer;

        /// <summary>创建隔离资源根、外存存储、入口和安装器。</summary>
        [SetUp]
        public void SetUp()
        {
            m_TestRoot = Path.Combine(
                Path.GetTempPath(),
                "spacetime_resource_hotupdate_installer_test_" + Guid.NewGuid().ToString("N"));
            m_ResourceRoot = Path.Combine(m_TestRoot, "res");
            m_TempRoot = Path.Combine(m_TestRoot, "temp");
            Directory.CreateDirectory(m_ResourceRoot);
            Directory.CreateDirectory(m_TempRoot);
            m_FileSystem = new SystemResourceHotUpdateFileSystem();
            m_Store = new ResourceExternalFileStore(m_ResourceRoot, m_FileSystem);
            m_Downloader = new FakeResourceHotUpdateDownloader();
            m_ExternalFiles = ResourceHotUpdateTestData.CreateFileList();
            m_Entry = ParseEntry(1);
            ResourceHotUpdateOptions options = new ResourceHotUpdateOptions(
                k_BaseUrl + "/entry.json",
                m_ResourceRoot,
                m_TempRoot);
            m_Installer = new ResourceHotUpdateFileInstaller(
                options,
                m_Store,
                m_FileSystem,
                m_Downloader,
                m_ExternalFiles);
        }

        /// <summary>删除测试临时目录。</summary>
        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(m_TestRoot))
            {
                Directory.Delete(m_TestRoot, true);
            }
        }

        /// <summary>普通文件校验通过后应原子落盘、追加外存记录并清除标记。</summary>
        [Test]
        public void InstallRawFileCommitsTargetAndExternalRecord()
        {
            ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/raw.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            string fileUrl = CreateFileUrl(fileInfo.fileUrl);
            m_Downloader.AddResponse(fileUrl, ResourceHotUpdateTestData.s_ContentA);
            bool callbackSuccess = false;
            ResourceHotUpdateError callbackError = null;

            ResourceHotUpdateTestData.RunCoroutine(m_Installer.InstallFile(
                m_Entry,
                fileInfo,
                (success, error) =>
                {
                    callbackSuccess = success;
                    callbackError = error;
                }));

            Assert.IsTrue(callbackSuccess, callbackError == null ? string.Empty : callbackError.message);
            Assert.IsTrue(m_Store.TryResolveResourcePath(fileInfo.name, out string targetPath, out _));
            CollectionAssert.AreEqual(ResourceHotUpdateTestData.s_ContentA, File.ReadAllBytes(targetPath));
            Assert.IsTrue(m_ExternalFiles.Contains(fileInfo.name));
            Assert.IsFalse(File.Exists(targetPath + ".hotupdate.install.tmp"));
            string downloadTemp = Path.Combine(m_TempRoot, "version_1", "ui", "raw.assetbundle.download.tmp");
            Assert.IsFalse(File.Exists(downloadTemp));
            Assert.IsFalse(File.Exists(Path.Combine(m_ResourceRoot, "WritingBin.txt")));
            Assert.IsTrue(m_Store.TryLoad(out ResourceFileList reloaded, out _));
            Assert.IsTrue(reloaded.Contains(fileInfo.name));
        }

        /// <summary>压缩对象应校验压缩包长度、解压唯一成员并按原始 MD5 安装。</summary>
        [Test]
        public void InstallCompressedFileExtractsAndVerifiesOriginalMd5()
        {
            byte[] zipBytes = ResourceHotUpdateTestData.CreateZipBytes(
                "config/item.txt",
                ResourceHotUpdateTestData.s_ContentA);
            ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "config/item.txt",
                1,
                ResourceHotUpdateTestData.s_ContentA,
                true,
                zipBytes.Length);
            string fileUrl = CreateFileUrl(fileInfo.fileUrl);
            m_Downloader.AddResponse(fileUrl, zipBytes);
            bool callbackSuccess = false;
            ResourceHotUpdateError callbackError = null;

            ResourceHotUpdateTestData.RunCoroutine(m_Installer.InstallFile(
                m_Entry,
                fileInfo,
                (success, error) =>
                {
                    callbackSuccess = success;
                    callbackError = error;
                }));

            Assert.IsTrue(callbackSuccess, callbackError == null ? string.Empty : callbackError.message);
            Assert.IsTrue(m_Store.TryResolveResourcePath(fileInfo.name, out string targetPath, out _));
            CollectionAssert.AreEqual(ResourceHotUpdateTestData.s_ContentA, File.ReadAllBytes(targetPath));
            Assert.IsTrue(m_ExternalFiles.Contains(fileInfo.name));
            Assert.IsFalse(File.Exists(targetPath + ".hotupdate.install.tmp"));
            string downloadTemp = Path.Combine(m_TempRoot, "version_1", "config", "item.txt.download.tmp");
            string extractTemp = downloadTemp + ".extract.tmp";
            Assert.IsFalse(File.Exists(downloadTemp));
            Assert.IsFalse(File.Exists(extractTemp));
        }

        /// <summary>传输大小与清单不一致时不得写入目标或外存记录。</summary>
        [Test]
        public void InstallRejectsSizeMismatchBeforeTouchingTarget()
        {
            ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/size.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA,
                false,
                ResourceHotUpdateTestData.s_ContentA.Length + 5);
            string fileUrl = CreateFileUrl(fileInfo.fileUrl);
            m_Downloader.AddResponse(fileUrl, ResourceHotUpdateTestData.s_ContentA);
            bool callbackSuccess = true;
            ResourceHotUpdateError callbackError = null;

            ResourceHotUpdateTestData.RunCoroutine(m_Installer.InstallFile(
                m_Entry,
                fileInfo,
                (success, error) =>
                {
                    callbackSuccess = success;
                    callbackError = error;
                }));

            Assert.IsFalse(callbackSuccess);
            Assert.IsNotNull(callbackError);
            Assert.AreEqual(ResourceHotUpdateErrorCode.SizeMismatch, callbackError.code);
            Assert.IsFalse(m_ExternalFiles.Contains(fileInfo.name));
            Assert.IsTrue(m_Store.TryResolveResourcePath(fileInfo.name, out string targetPath, out _));
            Assert.IsFalse(File.Exists(targetPath));
        }

        /// <summary>原始内容 MD5 不一致时不得开始 WritingBin 或替换正式文件。</summary>
        [Test]
        public void InstallRejectsMd5MismatchBeforeTransaction()
        {
            ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/md5.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            byte[] wrongContent = CreateWrongSameLengthContent(ResourceHotUpdateTestData.s_ContentA.Length);
            string fileUrl = CreateFileUrl(fileInfo.fileUrl);
            m_Downloader.AddResponse(fileUrl, wrongContent);
            bool callbackSuccess = true;
            ResourceHotUpdateError callbackError = null;

            ResourceHotUpdateTestData.RunCoroutine(m_Installer.InstallFile(
                m_Entry,
                fileInfo,
                (success, error) =>
                {
                    callbackSuccess = success;
                    callbackError = error;
                }));

            Assert.IsFalse(callbackSuccess);
            Assert.IsNotNull(callbackError);
            Assert.AreEqual(ResourceHotUpdateErrorCode.Md5Mismatch, callbackError.code);
            Assert.IsFalse(File.Exists(Path.Combine(m_ResourceRoot, "WritingBin.txt")));
            Assert.IsTrue(m_Store.TryResolveResourcePath(fileInfo.name, out string targetPath, out _));
            Assert.IsFalse(File.Exists(targetPath));
        }

        /// <summary>清理计划应删除正式文件和记录，完成后策略能识别空集合且不命中旧路径。</summary>
        [Test]
        public void CleanupAndFinalizeRemoveObsoleteExternalFile()
        {
            ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/obsolete.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            m_Downloader.AddResponse(CreateFileUrl(fileInfo.fileUrl), ResourceHotUpdateTestData.s_ContentA);
            ResourceHotUpdateTestData.RunCoroutine(m_Installer.InstallFile(m_Entry, fileInfo, (success, error) =>
            {
                Assert.IsTrue(success, error == null ? string.Empty : error.message);
            }));
            ResourceFileList internalFiles = ResourceHotUpdateTestData.CreateFileList();
            ResourceServerManifest emptyServer = ResourceHotUpdateTestData.CreateServerManifest(2);
            ResourceUpdatePlan plan = new ResourceUpdatePlan();
            Assert.IsTrue(ResourceUpdatePlanner.TryCreatePlan(
                internalFiles,
                m_ExternalFiles,
                emptyServer,
                m_Store,
                plan,
                out _));

            bool cleaned = m_Installer.TryCleanupFiles(plan, out ResourceHotUpdateError cleanupError);
            ResourceHotUpdateResolvePolicy policy = new ResourceHotUpdateResolvePolicy(
                m_ResourceRoot,
                m_FileSystem);
            bool finalized = m_Installer.TryFinalize(policy, out ResourceHotUpdateError finalizeError);

            Assert.IsTrue(cleaned, cleanupError == null ? string.Empty : cleanupError.message);
            Assert.IsTrue(finalized, finalizeError == null ? string.Empty : finalizeError.message);
            Assert.IsTrue(m_Store.TryResolveResourcePath(fileInfo.name, out string targetPath, out _));
            Assert.IsFalse(File.Exists(targetPath));
            Assert.IsFalse(policy.ExistInExternal(fileInfo.name));
        }

        /// <summary>项目配置资源根与外存事务存储根不一致时必须在构造阶段拒绝。</summary>
        [Test]
        public void ConstructorRejectsMismatchedResourceRoot()
        {
            ResourceHotUpdateOptions options = new ResourceHotUpdateOptions(
                k_BaseUrl + "/entry.json",
                Path.Combine(m_TestRoot, "other-res"),
                m_TempRoot);

            Assert.Throws<ArgumentException>(() => new ResourceHotUpdateFileInstaller(
                options,
                m_Store,
                m_FileSystem,
                m_Downloader,
                m_ExternalFiles));
        }

        /// <summary>替换前失败应删除待完成标记和暂存文件，随后同文件可安全重试。</summary>
        [Test]
        public void ReplaceFailureCancelsMarkerAndAllowsRetry()
        {
            FaultInjectingResourceHotUpdateFileSystem failingFileSystem =
                new FaultInjectingResourceHotUpdateFileSystem();
            failingFileSystem.FailReplaceOnCall(2);
            ResourceExternalFileStore store = new ResourceExternalFileStore(m_ResourceRoot, failingFileSystem);
            ResourceHotUpdateOptions options = new ResourceHotUpdateOptions(
                k_BaseUrl + "/entry.json",
                m_ResourceRoot,
                m_TempRoot);
            ResourceHotUpdateFileInstaller installer = new ResourceHotUpdateFileInstaller(
                options,
                store,
                failingFileSystem,
                m_Downloader,
                m_ExternalFiles);
            ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/retry.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            m_Downloader.AddResponse(CreateFileUrl(fileInfo.fileUrl), ResourceHotUpdateTestData.s_ContentA);
            bool firstSuccess = true;
            ResourceHotUpdateError firstError = null;
            ResourceHotUpdateTestData.RunCoroutine(installer.InstallFile(m_Entry, fileInfo, (success, error) =>
            {
                firstSuccess = success;
                firstError = error;
            }));

            Assert.IsFalse(firstSuccess);
            Assert.IsNotNull(firstError);
            Assert.AreEqual(ResourceHotUpdateErrorCode.InstallFailed, firstError.code);
            Assert.IsFalse(File.Exists(Path.Combine(m_ResourceRoot, "WritingBin.txt")));
            Assert.IsTrue(m_Store.TryResolveResourcePath(fileInfo.name, out string targetPath, out _));
            Assert.IsFalse(File.Exists(targetPath));

            bool retrySuccess = false;
            ResourceHotUpdateError retryError = null;
            ResourceHotUpdateTestData.RunCoroutine(installer.InstallFile(m_Entry, fileInfo, (success, error) =>
            {
                retrySuccess = success;
                retryError = error;
            }));

            Assert.IsTrue(retrySuccess, retryError == null ? string.Empty : retryError.message);
            CollectionAssert.AreEqual(ResourceHotUpdateTestData.s_ContentA, File.ReadAllBytes(targetPath));
        }

        /// <summary>替换成功后追加日志失败时，安装器应立即通过待完成标记完成恢复。</summary>
        [Test]
        public void AppendFailureRecoversCommittedTargetAndRecord()
        {
            FaultInjectingResourceHotUpdateFileSystem failingFileSystem =
                new FaultInjectingResourceHotUpdateFileSystem();
            failingFileSystem.FailAppendOnCall(1);
            ResourceExternalFileStore store = new ResourceExternalFileStore(m_ResourceRoot, failingFileSystem);
            ResourceHotUpdateOptions options = new ResourceHotUpdateOptions(
                k_BaseUrl + "/entry.json",
                m_ResourceRoot,
                m_TempRoot);
            ResourceHotUpdateFileInstaller installer = new ResourceHotUpdateFileInstaller(
                options,
                store,
                failingFileSystem,
                m_Downloader,
                m_ExternalFiles);
            ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/recover-append.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            m_Downloader.AddResponse(CreateFileUrl(fileInfo.fileUrl), ResourceHotUpdateTestData.s_ContentA);
            bool callbackSuccess = false;
            ResourceHotUpdateError callbackError = null;
            ResourceHotUpdateTestData.RunCoroutine(installer.InstallFile(m_Entry, fileInfo, (success, error) =>
            {
                callbackSuccess = success;
                callbackError = error;
            }));

            Assert.IsTrue(callbackSuccess, callbackError == null ? string.Empty : callbackError.message);
            Assert.IsFalse(File.Exists(Path.Combine(m_ResourceRoot, "WritingBin.txt")));
            Assert.IsTrue(store.TryLoad(out ResourceFileList reloadedFiles, out _));
            Assert.IsTrue(reloadedFiles.Contains(fileInfo.name));
        }

        /// <summary>损坏 ZIP、成员名不符和解压超限必须在事务前失败并清理全部临时文件。</summary>
        [Test]
        public void InvalidZipPayloadsFailBeforeTransactionAndCleanTemporaryFiles()
        {
            byte[] corruptZip = new byte[ResourceHotUpdateTestData.s_ContentA.Length];
            byte[] wrongMemberZip = ResourceHotUpdateTestData.CreateZipBytes(
                "wrong/member.txt",
                ResourceHotUpdateTestData.s_ContentA);
            byte[][] payloads = { corruptZip, wrongMemberZip };
            string[] names = { "bad/corrupt.bin", "bad/wrong-member.bin" };

            for (int index = 0; index < payloads.Length; ++index)
            {
                ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                    names[index],
                    1,
                    ResourceHotUpdateTestData.s_ContentA,
                    true,
                    payloads[index].Length);
                m_Downloader.AddResponse(CreateFileUrl(fileInfo.fileUrl), payloads[index]);
                bool callbackSuccess = true;
                ResourceHotUpdateError callbackError = null;
                ResourceHotUpdateTestData.RunCoroutine(m_Installer.InstallFile(m_Entry, fileInfo, (success, error) =>
                {
                    callbackSuccess = success;
                    callbackError = error;
                }));

                Assert.IsFalse(callbackSuccess);
                Assert.IsNotNull(callbackError);
                Assert.AreEqual(ResourceHotUpdateErrorCode.InvalidZip, callbackError.code);
                Assert.IsFalse(m_ExternalFiles.Contains(fileInfo.name));
                Assert.IsFalse(File.Exists(Path.Combine(m_ResourceRoot, "WritingBin.txt")));
                Assert.IsTrue(m_Store.TryResolveResourcePath(fileInfo.name, out string targetPath, out _));
                Assert.IsFalse(File.Exists(targetPath));
                string downloadTemp = Path.Combine(
                    m_TempRoot,
                    "version_1",
                    names[index] + ".download.tmp");
                Assert.IsFalse(File.Exists(downloadTemp));
                Assert.IsFalse(File.Exists(downloadTemp + ".extract.tmp"));
            }
        }

        /// <summary>ZIP 声明解压长度超过配置上限时不得写出原始临时文件或开始事务。</summary>
        [Test]
        public void CompressedFileExceedingExtractLimitFailsBeforeTransaction()
        {
            ResourceHotUpdateOptions limitedOptions = new ResourceHotUpdateOptions(
                k_BaseUrl + "/entry.json",
                m_ResourceRoot,
                m_TempRoot,
                15,
                1);
            ResourceHotUpdateFileInstaller limitedInstaller = new ResourceHotUpdateFileInstaller(
                limitedOptions,
                m_Store,
                m_FileSystem,
                m_Downloader,
                m_ExternalFiles);
            string fileName = "config/too-large.txt";
            byte[] zipBytes = ResourceHotUpdateTestData.CreateZipBytes(
                fileName,
                ResourceHotUpdateTestData.s_ContentA);
            ResourceFileInfo sizedFileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                fileName,
                1,
                ResourceHotUpdateTestData.s_ContentA,
                true,
                zipBytes.Length);
            m_Downloader.AddResponse(CreateFileUrl(sizedFileInfo.fileUrl), zipBytes);
            bool callbackSuccess = true;
            ResourceHotUpdateError callbackError = null;
            ResourceHotUpdateTestData.RunCoroutine(limitedInstaller.InstallFile(
                m_Entry,
                sizedFileInfo,
                (success, error) =>
                {
                    callbackSuccess = success;
                    callbackError = error;
                }));

            Assert.IsFalse(callbackSuccess);
            Assert.IsNotNull(callbackError);
            Assert.AreEqual(ResourceHotUpdateErrorCode.InvalidZip, callbackError.code);
            Assert.IsFalse(File.Exists(Path.Combine(m_ResourceRoot, "WritingBin.txt")));
        }

        /// <summary>构造同长度但内容错误的测试字节。</summary>
        /// <param name="length">目标长度。</param>
        /// <returns>全部为 0 的字节数组。</returns>
        static byte[] CreateWrongSameLengthContent(int length)
        {
            byte[] content = new byte[length];
            return content;
        }

        /// <summary>
        /// 组合测试入口基础地址与对象相对地址。
        /// </summary>
        /// <param name="fileUrl">清单记录中的对象相对地址。</param>
        /// <returns>完整测试下载地址。</returns>
        static string CreateFileUrl(string fileUrl)
        {
            string fullUrl = string.Format(CultureInfo.InvariantCulture, "{0}/{1}", k_BaseUrl, fileUrl);
            return fullUrl;
        }

        /// <summary>解析测试入口。</summary>
        /// <param name="version">入口清单版本。</param>
        /// <returns>版本入口。</returns>
        static ResourceVersionEntry ParseEntry(int version)
        {
            string json = string.Format(
                CultureInfo.InvariantCulture,
                "{{\"encoding\":\"utf-8\",\"file_list_base_url\":\"{0}\"," +
                    "\"file_list_no\":{1},\"schema_version\":1}}",
                k_BaseUrl,
                version);
            bool parsed = ResourceHotUpdateProtocol.TryParseVersionEntry(
                Encoding.UTF8.GetBytes(json),
                out ResourceVersionEntry entry,
                out _);
            Assert.IsTrue(parsed);
            return entry;
        }
    }
}
