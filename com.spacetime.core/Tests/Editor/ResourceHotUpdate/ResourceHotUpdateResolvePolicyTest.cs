using System;
using System.IO;
using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 外存清单驱动 FileMgr 解析策略的集成测试。
    /// </summary>
    public sealed class ResourceHotUpdateResolvePolicyTest
    {
        /// <summary>每个用例后恢复 FileMgr 默认解析行为。</summary>
        [TearDown]
        public void TearDown()
        {
            FileMgr.SetResolvePolicy(null);
        }

        /// <summary>清单未就绪时策略不得声称权威，也不得命中任意外存路径。</summary>
        [Test]
        public void PolicyIsNotAuthoritativeBeforeInitialization()
        {
            ResourceHotUpdateResolvePolicy policy = new ResourceHotUpdateResolvePolicy();

            Assert.IsFalse(policy.IsManifestAuthoritative());
            Assert.IsFalse(policy.ExistInExternal("ui/login.assetbundle"));
        }

        /// <summary>FileMgr 注入有效外存清单后，只有登记文件可以覆盖包内路径。</summary>
        [Test]
        public void FileMgrUsesOnlyRegisteredExternalFilesWhenPolicyReady()
        {
            string row = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            ResourceFileList externalFiles = ResourceHotUpdateTestData.CreateFileList(row);
            string root = Path.Combine(
                Path.GetTempPath(),
                "spacetime_resource_hotupdate_policy_test_" + Guid.NewGuid().ToString("N"));
            string registeredFile = Path.Combine(root, "ui", "login.assetbundle");
            Directory.CreateDirectory(Path.GetDirectoryName(registeredFile));
            File.WriteAllBytes(registeredFile, ResourceHotUpdateTestData.s_ContentA);
            ResourceHotUpdateResolvePolicy policy = new ResourceHotUpdateResolvePolicy(
                root,
                new SystemResourceHotUpdateFileSystem());
            policy.SetExternalFileList(externalFiles);
            FileMgr.SetResolvePolicy(policy);

            try
            {
                string registeredPath = FileMgr.FindFilePathInExteral("ui/login.assetbundle");
                string unregisteredPath = FileMgr.FindFilePathInExteral("ui/unregistered.assetbundle");

                Assert.AreEqual(FilePath.persistentDataPath4Res + "ui/login.assetbundle", registeredPath);
                Assert.AreEqual(string.Empty, unregisteredPath);

                File.Delete(registeredFile);
                string deletedPath = FileMgr.FindFilePathInExteral("ui/login.assetbundle");
                Assert.AreEqual(string.Empty, deletedPath);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }
    }
}
