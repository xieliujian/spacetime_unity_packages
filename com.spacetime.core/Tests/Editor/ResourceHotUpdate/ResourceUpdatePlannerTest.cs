using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 包内、外存和服务端清单比较与更新计划测试。
    /// </summary>
    public sealed class ResourceUpdatePlannerTest
    {
        /// <summary>三份清单为空时，应下载服务端全部文件并汇总传输大小。</summary>
        [Test]
        public void EmptyLocalListsDownloadAllServerFiles()
        {
            ResourceFileList empty = ResourceHotUpdateTestData.CreateFileList();
            ResourceServerManifest server = ResourceHotUpdateTestData.CreateServerManifest(
                1,
                ResourceHotUpdateTestData.CreateRow(
                    "ui/login.assetbundle",
                    1,
                    ResourceHotUpdateTestData.s_ContentB,
                    false,
                    30),
                ResourceHotUpdateTestData.CreateRow(
                    "audio/a.bank",
                    1,
                    ResourceHotUpdateTestData.s_ContentA,
                    false,
                    20));
            ResourceUpdatePlan plan = new ResourceUpdatePlan();
            FakeResourceExternalFileValidator validator = new FakeResourceExternalFileValidator();

            bool planned = ResourceUpdatePlanner.TryCreatePlan(
                empty,
                empty,
                server,
                validator,
                plan,
                out ResourceHotUpdateError error);

            Assert.IsTrue(planned, error == null ? string.Empty : error.message);
            Assert.AreEqual(2, plan.downloadFiles.Count);
            Assert.AreEqual(0, plan.cleanupFiles.Count);
            Assert.AreEqual(0, plan.unchangedFiles.Count);
            Assert.AreEqual(50, plan.downloadTotalBytes);
            Assert.AreEqual("audio/a.bank", plan.downloadFiles[0].name);
            Assert.AreEqual("ui/login.assetbundle", plan.downloadFiles[1].name);
        }

        /// <summary>包内 MD5 与服务端一致时不应下载。</summary>
        [Test]
        public void InternalMatchingFileIsUnchanged()
        {
            string row = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            ResourceFileList internalFiles = ResourceHotUpdateTestData.CreateFileList(row);
            ResourceFileList externalFiles = ResourceHotUpdateTestData.CreateFileList();
            ResourceServerManifest server = ResourceHotUpdateTestData.CreateServerManifest(1, row);
            ResourceUpdatePlan plan = new ResourceUpdatePlan();

            bool planned = ResourceUpdatePlanner.TryCreatePlan(
                internalFiles,
                externalFiles,
                server,
                new FakeResourceExternalFileValidator(),
                plan,
                out ResourceHotUpdateError error);

            Assert.IsTrue(planned, error == null ? string.Empty : error.message);
            Assert.AreEqual(0, plan.downloadFiles.Count);
            Assert.AreEqual(1, plan.unchangedFiles.Count);
            Assert.IsFalse(plan.hasChanges);
        }

        /// <summary>有效外存 MD5 与服务端一致时应继续使用外存，不重复下载。</summary>
        [Test]
        public void ValidExternalMatchingFileIsUnchanged()
        {
            string row = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            ResourceFileList empty = ResourceHotUpdateTestData.CreateFileList();
            ResourceFileList externalFiles = ResourceHotUpdateTestData.CreateFileList(row);
            ResourceServerManifest server = ResourceHotUpdateTestData.CreateServerManifest(1, row);
            ResourceUpdatePlan plan = new ResourceUpdatePlan();
            FakeResourceExternalFileValidator validator = new FakeResourceExternalFileValidator();

            bool planned = ResourceUpdatePlanner.TryCreatePlan(
                empty,
                externalFiles,
                server,
                validator,
                plan,
                out ResourceHotUpdateError error);

            Assert.IsTrue(planned, error == null ? string.Empty : error.message);
            Assert.AreEqual(0, plan.downloadFiles.Count);
            Assert.AreEqual(1, plan.unchangedFiles.Count);
            Assert.AreEqual(0, plan.cleanupFiles.Count);
            Assert.AreEqual(1, validator.callCount);
        }

        /// <summary>外存旧版本有效但 MD5 不同，应下载服务端新内容并替换。</summary>
        [Test]
        public void ValidStaleExternalFileRequiresDownload()
        {
            ResourceFileList empty = ResourceHotUpdateTestData.CreateFileList();
            ResourceFileList externalFiles = ResourceHotUpdateTestData.CreateFileList(
                ResourceHotUpdateTestData.CreateRow("ui/login.assetbundle", 1, ResourceHotUpdateTestData.s_ContentA));
            ResourceServerManifest server = ResourceHotUpdateTestData.CreateServerManifest(
                2,
                ResourceHotUpdateTestData.CreateRow("ui/login.assetbundle", 2, ResourceHotUpdateTestData.s_ContentB));
            ResourceUpdatePlan plan = new ResourceUpdatePlan();

            bool planned = ResourceUpdatePlanner.TryCreatePlan(
                empty,
                externalFiles,
                server,
                new FakeResourceExternalFileValidator(),
                plan,
                out ResourceHotUpdateError error);

            Assert.IsTrue(planned, error == null ? string.Empty : error.message);
            Assert.AreEqual(1, plan.downloadFiles.Count);
            Assert.AreEqual(0, plan.cleanupFiles.Count);
        }

        /// <summary>失效外存记录应清理；包内已匹配服务端时无需重新下载。</summary>
        [Test]
        public void InvalidExternalFileIsCleanedAndInternalFallbackAvoidsDownload()
        {
            string serverRow = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentB);
            string internalRow = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentB);
            ResourceFileList internalFiles = ResourceHotUpdateTestData.CreateFileList(internalRow);
            ResourceFileList externalFiles = ResourceHotUpdateTestData.CreateFileList(serverRow);
            ResourceServerManifest server = ResourceHotUpdateTestData.CreateServerManifest(2, serverRow);
            ResourceUpdatePlan plan = new ResourceUpdatePlan();
            FakeResourceExternalFileValidator validator = new FakeResourceExternalFileValidator();
            validator.MarkInvalid("ui/login.assetbundle");

            bool planned = ResourceUpdatePlanner.TryCreatePlan(
                internalFiles,
                externalFiles,
                server,
                validator,
                plan,
                out ResourceHotUpdateError error);

            Assert.IsTrue(planned, error == null ? string.Empty : error.message);
            Assert.AreEqual(0, plan.downloadFiles.Count);
            Assert.AreEqual(1, plan.unchangedFiles.Count);
            Assert.AreEqual(1, plan.cleanupFiles.Count);
            Assert.AreEqual("ui/login.assetbundle", plan.cleanupFiles[0]);
        }

        /// <summary>服务端已删除的资源必须进入外存清理计划。</summary>
        [Test]
        public void ExternalFileMissingFromServerIsCleaned()
        {
            ResourceFileList empty = ResourceHotUpdateTestData.CreateFileList();
            ResourceFileList externalFiles = ResourceHotUpdateTestData.CreateFileList(
                ResourceHotUpdateTestData.CreateRow("audio/removed.bank", 1, ResourceHotUpdateTestData.s_ContentA));
            ResourceServerManifest server = ResourceHotUpdateTestData.CreateServerManifest(
                2,
                ResourceHotUpdateTestData.CreateRow("ui/login.assetbundle", 2, ResourceHotUpdateTestData.s_ContentB));
            ResourceUpdatePlan plan = new ResourceUpdatePlan();

            bool planned = ResourceUpdatePlanner.TryCreatePlan(
                empty,
                externalFiles,
                server,
                new FakeResourceExternalFileValidator(),
                plan,
                out ResourceHotUpdateError error);

            Assert.IsTrue(planned, error == null ? string.Empty : error.message);
            Assert.AreEqual(1, plan.downloadFiles.Count);
            Assert.AreEqual(1, plan.cleanupFiles.Count);
            Assert.AreEqual("audio/removed.bank", plan.cleanupFiles[0]);
        }

        /// <summary>复用同一计划对象再次生成时必须清除上一轮结果。</summary>
        [Test]
        public void PlanReuseClearsPreviousResults()
        {
            ResourceFileList empty = ResourceHotUpdateTestData.CreateFileList();
            ResourceServerManifest firstServer = ResourceHotUpdateTestData.CreateServerManifest(
                1,
                ResourceHotUpdateTestData.CreateRow("ui/first.assetbundle", 1, ResourceHotUpdateTestData.s_ContentA));
            ResourceServerManifest secondServer = ResourceHotUpdateTestData.CreateServerManifest(
                2,
                ResourceHotUpdateTestData.CreateRow("ui/second.assetbundle", 2, ResourceHotUpdateTestData.s_ContentB));
            ResourceUpdatePlan plan = new ResourceUpdatePlan();
            FakeResourceExternalFileValidator validator = new FakeResourceExternalFileValidator();
            Assert.IsTrue(ResourceUpdatePlanner.TryCreatePlan(empty, empty, firstServer, validator, plan, out _));

            Assert.IsTrue(ResourceUpdatePlanner.TryCreatePlan(empty, empty, secondServer, validator, plan, out _));

            Assert.AreEqual(1, plan.downloadFiles.Count);
            Assert.AreEqual("ui/second.assetbundle", plan.downloadFiles[0].name);
        }

        /// <summary>失效外存且包内也不匹配时，应同时清理旧外存并下载服务端文件。</summary>
        [Test]
        public void InvalidExternalWithoutMatchingInternalIsCleanedAndDownloaded()
        {
            string serverRow = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentB);
            ResourceFileList internalFiles = ResourceHotUpdateTestData.CreateFileList(
                ResourceHotUpdateTestData.CreateRow(
                    "ui/login.assetbundle",
                    1,
                    ResourceHotUpdateTestData.s_ContentA));
            ResourceFileList externalFiles = ResourceHotUpdateTestData.CreateFileList(serverRow);
            ResourceServerManifest server = ResourceHotUpdateTestData.CreateServerManifest(2, serverRow);
            ResourceUpdatePlan plan = new ResourceUpdatePlan();
            FakeResourceExternalFileValidator validator = new FakeResourceExternalFileValidator();
            validator.MarkInvalid("ui/login.assetbundle");

            bool planned = ResourceUpdatePlanner.TryCreatePlan(
                internalFiles,
                externalFiles,
                server,
                validator,
                plan,
                out ResourceHotUpdateError error);

            Assert.IsTrue(planned, error == null ? string.Empty : error.message);
            Assert.AreEqual(1, plan.downloadFiles.Count);
            Assert.AreEqual(1, plan.cleanupFiles.Count);
        }
    }
}
