using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>验证微信虚拟文件系统下的解压安装与平台适配器边界。</summary>
    public sealed class ResourceHotUpdateWeChatAdapterTest
    {
        /// <summary>测试资源根目录，使用与微信桥接层一致的虚拟前缀。</summary>
        const string k_ResourceRoot = "/spacetime-wechat/Res/";

        /// <summary>测试临时根目录，使用与微信桥接层一致的虚拟前缀。</summary>
        const string k_TempRoot = "/spacetime-wechat/Temp/ResourceHotUpdate/";

        /// <summary>压缩资源经虚拟文件系统安装后，应校验 MD5、落盘并清除全部临时文件。</summary>
        [Test]
        public void CompressedFileInstallsThroughVirtualFileSystem()
        {
            MemoryResourceHotUpdateFileSystem fileSystem = new MemoryResourceHotUpdateFileSystem();
            MemoryResourceHotUpdateDownloader downloader = new MemoryResourceHotUpdateDownloader(fileSystem);
            ResourceExternalFileStore store = new ResourceExternalFileStore(k_ResourceRoot, fileSystem);
            ResourceFileList externalFiles = ResourceHotUpdateTestData.CreateFileList();
            ResourceHotUpdateOptions options = new ResourceHotUpdateOptions(
                "https://cos.invalid/versions/wechat/entry.json",
                k_ResourceRoot,
                k_TempRoot,
                packageVersion: 1);
            ResourceHotUpdateFileInstaller installer = new ResourceHotUpdateFileInstaller(
                options,
                store,
                fileSystem,
                downloader,
                externalFiles);
            byte[] zipBytes = ResourceHotUpdateTestData.CreateZipBytes(
                "config/item.txt",
                ResourceHotUpdateTestData.s_ContentA);
            ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "config/item.txt",
                1,
                ResourceHotUpdateTestData.s_ContentA,
                true,
                zipBytes.Length);
            string baseUrl = "https://cos.invalid/wechat";
            ResourceVersionEntry entry = ParseEntry(baseUrl, 1);
            string fileUrl = baseUrl + "/" + fileInfo.fileUrl;
            downloader.AddResponse(fileUrl, zipBytes);
            bool callbackSuccess = false;
            ResourceHotUpdateError callbackError = null;

            ResourceHotUpdateTestData.RunCoroutine(installer.InstallFile(entry, fileInfo, (success, error) =>
            {
                callbackSuccess = success;
                callbackError = error;
            }));

            Assert.IsTrue(callbackSuccess, callbackError == null ? string.Empty : callbackError.message);
            Assert.IsTrue(externalFiles.Contains("config/item.txt"));
            byte[] installed = fileSystem.ReadAllBytes(k_ResourceRoot + "config/item.txt");
            CollectionAssert.AreEqual(ResourceHotUpdateTestData.s_ContentA, installed);
            Assert.IsFalse(fileSystem.FileExists(k_ResourceRoot + "WritingBin.txt"));
            Assert.IsFalse(fileSystem.FileExists(
                k_TempRoot + "version_1/config/item.txt.download.tmp"));
            Assert.IsFalse(fileSystem.FileExists(
                k_TempRoot + "version_1/config/item.txt.download.tmp.extract.tmp"));
            Assert.IsTrue(store.TryLoad(out ResourceFileList reloaded, out ResourceHotUpdateError loadError));
            Assert.IsNull(loadError);
            Assert.IsTrue(reloaded.Contains("config/item.txt"));
        }

        /// <summary>微信容量适配器在非微信环境必须失败关闭。</summary>
        [Test]
        public void WeChatDiskSpaceFailsClosedOutsideWeChat()
        {
            WeChatResourceHotUpdateDiskSpace diskSpace = new WeChatResourceHotUpdateDiskSpace();

            bool acquired = diskSpace.TryGetAvailableBytes(k_ResourceRoot, out long availableBytes, out var error);

            Assert.IsFalse(acquired);
            Assert.AreEqual(0L, availableBytes);
            Assert.IsNotNull(error);
            Assert.AreEqual(ResourceHotUpdateErrorCode.IoError, error.code);
        }

        /// <summary>微信文件系统适配器在 Editor 中必须明确拒绝操作。</summary>
        [Test]
        public void WeChatFileSystemFailsClosedOutsideWeChat()
        {
            WeChatResourceHotUpdateFileSystem fileSystem = new WeChatResourceHotUpdateFileSystem();

            Assert.Throws<System.PlatformNotSupportedException>(
                () => fileSystem.FileExists(k_ResourceRoot + "missing"));
        }

        /// <summary>解析微信虚拟基础地址下的测试入口。</summary>
        /// <param name="baseUrl">微信资源基础地址。</param>
        /// <param name="version">清单版本。</param>
        /// <returns>入口对象。</returns>
        static ResourceVersionEntry ParseEntry(string baseUrl, int version)
        {
            string json = "{\"encoding\":\"utf-8\",\"file_list_base_url\":\"" + baseUrl +
                "\",\"file_list_no\":" + version + ",\"schema_version\":1}";
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(json);
            bool parsed = ResourceHotUpdateProtocol.TryParseVersionEntry(
                bytes,
                out ResourceVersionEntry entry,
                out ResourceHotUpdateError error);
            Assert.IsTrue(parsed, error == null ? string.Empty : error.message);
            return entry;
        }
    }
}
