using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 外存清单、追加日志、稳定整理和单文件崩溃恢复测试。
    /// </summary>
    public sealed class ResourceExternalFileStoreTest
    {
        /// <summary>每个测试独立的持久化资源根目录。</summary>
        string m_RootDirectory;

        /// <summary>系统文件系统测试适配器。</summary>
        SystemResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>被测外存存储。</summary>
        ResourceExternalFileStore m_Store;

        /// <summary>创建临时根目录和存储实例。</summary>
        [SetUp]
        public void SetUp()
        {
            m_RootDirectory = Path.Combine(
                Path.GetTempPath(),
                "spacetime_resource_hotupdate_store_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_RootDirectory);
            m_FileSystem = new SystemResourceHotUpdateFileSystem();
            m_Store = new ResourceExternalFileStore(m_RootDirectory, m_FileSystem);
        }

        /// <summary>删除测试临时目录。</summary>
        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(m_RootDirectory))
            {
                Directory.Delete(m_RootDirectory, true);
            }
        }

        /// <summary>外存清单不存在时应返回空集合。</summary>
        [Test]
        public void LoadMissingExternalListReturnsEmpty()
        {
            bool loaded = m_Store.TryLoad(out ResourceFileList files, out ResourceHotUpdateError error);

            Assert.IsTrue(loaded, error == null ? string.Empty : error.message);
            Assert.IsNotNull(files);
            Assert.AreEqual(0, files.count);
        }

        /// <summary>生效版本必须在外存清单存在时可恢复，并受新安装包基线约束。</summary>
        [Test]
        public void PersistedActiveVersionRequiresExternalListAndRespectsNewBaseline()
        {
            Assert.AreEqual(9, m_Store.ResolveInitialActiveVersion(9));
            Assert.IsTrue(m_Store.TrySaveActiveVersion(13, out ResourceHotUpdateError saveError));
            Assert.IsNull(saveError);
            Assert.AreEqual(9, m_Store.ResolveInitialActiveVersion(9));

            m_FileSystem.WriteAllBytes(
                Path.Combine(m_RootDirectory, "external_file_list.txt"),
                Encoding.UTF8.GetBytes(string.Empty));

            Assert.AreEqual(13, m_Store.ResolveInitialActiveVersion(9));
            Assert.AreEqual(14, m_Store.ResolveInitialActiveVersion(14));
        }

        /// <summary>损坏状态文件和非正生效版本不得污染当前版本。</summary>
        [Test]
        public void CorruptActiveVersionFallsBackToPackageBaseline()
        {
            m_FileSystem.WriteAllBytes(
                Path.Combine(m_RootDirectory, "external_file_list.txt"),
                Encoding.UTF8.GetBytes(string.Empty));
            m_FileSystem.WriteAllBytes(
                Path.Combine(m_RootDirectory, "hotupdate_active_version.txt"),
                Encoding.ASCII.GetBytes("13x\n"));

            Assert.AreEqual(9, m_Store.ResolveInitialActiveVersion(9));
            Assert.IsFalse(m_Store.TrySaveActiveVersion(0, out ResourceHotUpdateError error));
            Assert.IsNotNull(error);
        }

        /// <summary>替换完成但清单未写入时，恢复应根据待完成标记补写记录。</summary>
        [Test]
        public void RecoverPendingValidFileAddsExternalRecord()
        {
            ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/recovered.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentA);
            bool began = m_Store.TryBeginWrite(fileInfo, out ResourceHotUpdateError beginError);
            string beginMessage = beginError == null ? string.Empty : beginError.message;
            Assert.IsTrue(began, beginMessage);
            bool resolved = m_Store.TryResolveResourcePath(
                fileInfo.name,
                out string targetPath,
                out ResourceHotUpdateError resolveError);
            Assert.IsTrue(resolved, resolveError == null ? string.Empty : resolveError.message);
            m_FileSystem.CreateDirectory(Path.GetDirectoryName(targetPath));
            m_FileSystem.WriteAllBytes(targetPath, ResourceHotUpdateTestData.s_ContentA);
            Assert.IsTrue(m_Store.TryLoad(out ResourceFileList externalFiles, out _));

            bool recovered = m_Store.TryRecoverPending(
                externalFiles,
                out bool hasRecovery,
                out ResourceHotUpdateError recoverError);

            Assert.IsTrue(recovered, recoverError == null ? string.Empty : recoverError.message);
            Assert.IsTrue(hasRecovery);
            Assert.IsTrue(externalFiles.TryGet(fileInfo.name, out ResourceFileInfo loadedFile));
            Assert.AreEqual(fileInfo.fileMd5, loadedFile.fileMd5);
            Assert.IsFalse(m_FileSystem.FileExists(Path.Combine(m_RootDirectory, "WritingBin.txt")));
        }

        /// <summary>待完成文件无法验证时，恢复应删除残留并移除旧外存记录。</summary>
        [Test]
        public void RecoverPendingInvalidFileDeletesResidualAndOldRecord()
        {
            ResourceFileInfo oldInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/recovered.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            Assert.IsTrue(m_Store.TryBeginWrite(oldInfo, out _));
            Assert.IsTrue(m_Store.TryResolveResourcePath(oldInfo.name, out string targetPath, out _));
            m_FileSystem.CreateDirectory(Path.GetDirectoryName(targetPath));
            m_FileSystem.WriteAllBytes(targetPath, ResourceHotUpdateTestData.s_ContentA);
            Assert.IsTrue(m_Store.TryLoad(out ResourceFileList externalFiles, out _));
            Assert.IsTrue(m_Store.TryAppendRecord(externalFiles, oldInfo, out _));
            Assert.IsTrue(m_Store.TryCompleteWrite(oldInfo.name, out _));

            ResourceFileInfo newInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/recovered.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentB);
            Assert.IsTrue(m_Store.TryBeginWrite(newInfo, out _));
            m_FileSystem.WriteAllBytes(targetPath, Encoding.UTF8.GetBytes("wrong-content"));

            bool recovered = m_Store.TryRecoverPending(
                externalFiles,
                out bool hasRecovery,
                out ResourceHotUpdateError recoverError);

            Assert.IsTrue(recovered, recoverError == null ? string.Empty : recoverError.message);
            Assert.IsTrue(hasRecovery);
            Assert.IsFalse(m_FileSystem.FileExists(targetPath));
            Assert.IsFalse(externalFiles.Contains(oldInfo.name));
            Assert.IsTrue(m_Store.TryLoad(out ResourceFileList reloadedFiles, out _));
            Assert.AreEqual(0, reloadedFiles.count);
        }

        /// <summary>正常事务应按标记、替换、追加、清除顺序推进并允许外存覆盖更新。</summary>
        [Test]
        public void CompleteWriteAppendsRecordAndSupportsUpdate()
        {
            ResourceFileInfo firstInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/login.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            Assert.IsTrue(m_Store.TryBeginWrite(firstInfo, out _));
            Assert.IsTrue(m_Store.TryResolveResourcePath(firstInfo.name, out string targetPath, out _));
            m_FileSystem.CreateDirectory(Path.GetDirectoryName(targetPath));
            m_FileSystem.WriteAllBytes(targetPath, ResourceHotUpdateTestData.s_ContentA);
            Assert.IsTrue(m_Store.TryLoad(out ResourceFileList externalFiles, out _));
            Assert.IsTrue(m_Store.TryAppendRecord(externalFiles, firstInfo, out _));
            Assert.IsTrue(m_Store.TryCompleteWrite(firstInfo.name, out _));

            ResourceFileInfo secondInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/login.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentB);
            Assert.IsTrue(m_Store.TryBeginWrite(secondInfo, out _));
            m_FileSystem.WriteAllBytes(targetPath, ResourceHotUpdateTestData.s_ContentB);
            Assert.IsTrue(m_Store.TryAppendRecord(externalFiles, secondInfo, out _));
            Assert.IsTrue(m_Store.TryCompleteWrite(secondInfo.name, out _));

            Assert.IsTrue(m_Store.TryLoad(out ResourceFileList reloadedFiles, out _));
            Assert.AreEqual(1, reloadedFiles.count);
            Assert.IsTrue(reloadedFiles.TryGet(secondInfo.name, out ResourceFileInfo loadedInfo));
            Assert.AreEqual(2, loadedInfo.fileVersion);
            Assert.IsTrue(m_Store.IsValid(loadedInfo, out string validationMessage), validationMessage);
        }

        /// <summary>稳定整理应按逻辑路径排序，删除记录时同步删除正式文件。</summary>
        [Test]
        public void SaveCompactedSortsAndDeleteRemovesFile()
        {
            ResourceFileInfo zInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "z/last.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            ResourceFileInfo aInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "a/first.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentB);
            ResourceFileList externalFiles = ResourceHotUpdateTestData.CreateFileList();
            Assert.IsTrue(m_Store.TryAppendRecord(externalFiles, zInfo, out _));
            Assert.IsTrue(m_Store.TryAppendRecord(externalFiles, aInfo, out _));
            Assert.IsTrue(m_Store.TrySaveCompacted(externalFiles, out _));

            byte[] listBytes = m_FileSystem.ReadAllBytes(Path.Combine(m_RootDirectory, "external_file_list.txt"));
            string text = Encoding.UTF8.GetString(listBytes);
            int firstIndex = text.IndexOf("a/first.assetbundle", StringComparison.Ordinal);
            int lastIndex = text.IndexOf("z/last.assetbundle", StringComparison.Ordinal);
            Assert.Less(firstIndex, lastIndex);

            Assert.IsTrue(m_Store.TryResolveResourcePath(aInfo.name, out string aPath, out _));
            m_FileSystem.CreateDirectory(Path.GetDirectoryName(aPath));
            m_FileSystem.WriteAllBytes(aPath, ResourceHotUpdateTestData.s_ContentB);
            Assert.IsTrue(m_Store.TryDeleteExternalFile(externalFiles, aInfo.name, out _));
            Assert.IsFalse(m_FileSystem.FileExists(aPath));
            Assert.IsFalse(externalFiles.Contains(aInfo.name));
        }

        /// <summary>截断或坏列的外存日志必须报错，不能静默丢弃记录。</summary>
        [Test]
        public void LoadRejectsMalformedExternalList()
        {
            string listPath = Path.Combine(m_RootDirectory, "external_file_list.txt");
            m_FileSystem.WriteAllBytes(listPath, Encoding.UTF8.GetBytes("truncated\trow"));

            bool loaded = m_Store.TryLoad(out ResourceFileList externalFiles, out ResourceHotUpdateError error);

            Assert.IsFalse(loaded);
            Assert.IsNull(externalFiles);
            Assert.IsNotNull(error);
        }

        /// <summary>缺少待完成标记时不能把完成调用误判为成功。</summary>
        [Test]
        public void CompleteWriteWithoutPendingMarkerFails()
        {
            bool completed = m_Store.TryCompleteWrite(
                "ui/missing-marker.assetbundle",
                out ResourceHotUpdateError error);

            Assert.IsFalse(completed);
            Assert.IsNotNull(error);
            Assert.AreEqual(ResourceHotUpdateErrorCode.FileMissing, error.code);
        }

        /// <summary>已有待恢复标记时必须拒绝下一事务，且只有匹配记录能主动取消标记。</summary>
        [Test]
        public void BeginWriteRequiresRecoveryOrMatchingCancel()
        {
            ResourceFileInfo firstInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/first.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            ResourceFileInfo secondInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/second.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentB);
            Assert.IsTrue(m_Store.TryBeginWrite(firstInfo, out _));

            bool secondBegan = m_Store.TryBeginWrite(secondInfo, out ResourceHotUpdateError secondError);
            bool wrongCancelled = m_Store.TryCancelWrite(secondInfo.name, out ResourceHotUpdateError cancelError);
            bool firstCancelled = m_Store.TryCancelWrite(firstInfo.name, out ResourceHotUpdateError firstCancelError);
            bool retryBegan = m_Store.TryBeginWrite(secondInfo, out ResourceHotUpdateError retryError);

            Assert.IsFalse(secondBegan);
            Assert.AreEqual(ResourceHotUpdateErrorCode.InstallFailed, secondError.code);
            Assert.IsFalse(wrongCancelled);
            Assert.AreEqual(ResourceHotUpdateErrorCode.InvalidArgument, cancelError.code);
            Assert.IsTrue(firstCancelled, firstCancelError == null ? string.Empty : firstCancelError.message);
            Assert.IsTrue(retryBegan, retryError == null ? string.Empty : retryError.message);
        }

        /// <summary>损坏的待完成标记必须明确失败并保留现场，不能猜测恢复。</summary>
        [Test]
        public void RecoverPendingRejectsMalformedMarker()
        {
            string pendingPath = Path.Combine(m_RootDirectory, "WritingBin.txt");
            m_FileSystem.WriteAllBytes(pendingPath, Encoding.UTF8.GetBytes("not-a-record\n"));
            Assert.IsTrue(m_Store.TryLoad(out ResourceFileList externalFiles, out _));

            bool recovered = m_Store.TryRecoverPending(
                externalFiles,
                out bool hasRecovery,
                out ResourceHotUpdateError error);

            Assert.IsFalse(recovered);
            Assert.IsFalse(hasRecovery);
            Assert.IsNotNull(error);
            Assert.IsTrue(File.Exists(pendingPath));
        }

        /// <summary>外存校验器应区分文件缺失、MD5 不一致和有效文件。</summary>
        [Test]
        public void ValidatorReportsMissingAndMd5Mismatch()
        {
            ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/validate.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            bool missingValid = m_Store.IsValid(fileInfo, out string missingMessage);
            Assert.IsFalse(missingValid);
            Assert.IsNotEmpty(missingMessage);

            Assert.IsTrue(m_Store.TryResolveResourcePath(fileInfo.name, out string targetPath, out _));
            m_FileSystem.CreateDirectory(Path.GetDirectoryName(targetPath));
            m_FileSystem.WriteAllBytes(targetPath, ResourceHotUpdateTestData.s_ContentB);
            bool mismatchValid = m_Store.IsValid(fileInfo, out string mismatchMessage);
            Assert.IsFalse(mismatchValid);
            Assert.IsNotEmpty(mismatchMessage);

            m_FileSystem.WriteAllBytes(targetPath, ResourceHotUpdateTestData.s_ContentA);
            bool valid = m_Store.IsValid(fileInfo, out string validMessage);
            Assert.IsTrue(valid, validMessage);
        }

        /// <summary>逻辑路径穿越必须在访问文件系统前被拒绝。</summary>
        [Test]
        public void ResolveResourcePathRejectsTraversal()
        {
            bool resolved = m_Store.TryResolveResourcePath(
                "../outside.bin",
                out string fullPath,
                out ResourceHotUpdateError error);

            Assert.IsFalse(resolved);
            Assert.IsNull(fullPath);
            Assert.AreEqual(ResourceHotUpdateErrorCode.InvalidPath, error.code);
        }
    }
}
