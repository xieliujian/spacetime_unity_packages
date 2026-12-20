using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// Android 专用热更适配器在非目标平台上的安全降级测试。
    /// </summary>
    public sealed class ResourceHotUpdateAndroidPlatformTest
    {
        /// <summary>非 Android 平台调用 StatFs 适配器时不得误报容量。</summary>
        [Test]
        public void AndroidDiskSpaceFailsClosedOutsideAndroid()
        {
            AndroidResourceHotUpdateDiskSpace diskSpace = new AndroidResourceHotUpdateDiskSpace();

            bool succeeded = diskSpace.TryGetAvailableBytes(
                FilePath.persistentDataPath4Res,
                out long availableBytes,
                out ResourceHotUpdateError error);

            Assert.IsFalse(succeeded);
            Assert.AreEqual(0L, availableBytes);
            Assert.IsNotNull(error);
            Assert.AreEqual(ResourceHotUpdateErrorCode.IoError, error.code);
            StringAssert.Contains("Android", error.message);
        }

        /// <summary>非 Android 平台调用 APK 包内文件适配器时不得返回伪内容。</summary>
        [Test]
        public void AndroidPackageProviderFailsClosedOutsideAndroid()
        {
            AndroidPlatformFileProvider provider = new AndroidPlatformFileProvider();

            bool exists = provider.IsFileInPackage("internal_file_list.txt");
            byte[] content = provider.ReadFromPackage("internal_file_list.txt");
            int readLength = provider.ReadFromPackage("internal_file_list.txt", new byte[16]);
            bool copied = provider.CopyFromPackage(
                "internal_file_list.txt",
                FilePath.persistentDataPath4Temp + "android-provider-test.txt");

            Assert.IsFalse(exists);
            Assert.IsNull(content);
            Assert.AreEqual(-1, readLength);
            Assert.IsFalse(copied);
        }
    }
}
