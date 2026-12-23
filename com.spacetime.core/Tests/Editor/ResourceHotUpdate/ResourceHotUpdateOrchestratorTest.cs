using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 多文件资源热更编排、重试、进度和失败恢复测试。
    /// </summary>
    public sealed class ResourceHotUpdateOrchestratorTest
    {
        /// <summary>测试注入的入口基础地址。</summary>
        const string k_BaseUrl = "http://10.11.12.13:9091/hotupdate/android";

        /// <summary>本轮测试根目录。</summary>
        string m_TestRoot;

        /// <summary>外存资源根目录。</summary>
        string m_ResourceRoot;

        /// <summary>临时根目录。</summary>
        string m_TempRoot;

        /// <summary>系统文件系统。</summary>
        SystemResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>内存下载器。</summary>
        FakeResourceHotUpdateDownloader m_Downloader;

        /// <summary>可推进时钟。</summary>
        FakeResourceHotUpdateClock m_Clock;

        /// <summary>固定磁盘空间。</summary>
        FakeResourceHotUpdateDiskSpace m_DiskSpace;

        /// <summary>创建隔离目录、入口、清单和默认响应。</summary>
        [SetUp]
        public void SetUp()
        {
            m_TestRoot = Path.Combine(
                Path.GetTempPath(),
                "spacetime_resource_hotupdate_orchestrator_test_" + Guid.NewGuid().ToString("N"));
            m_ResourceRoot = Path.Combine(m_TestRoot, "res");
            m_TempRoot = Path.Combine(m_TestRoot, "temp");
            Directory.CreateDirectory(m_ResourceRoot);
            Directory.CreateDirectory(m_TempRoot);
            m_FileSystem = new SystemResourceHotUpdateFileSystem();
            m_Downloader = new FakeResourceHotUpdateDownloader();
            m_Clock = new FakeResourceHotUpdateClock();
            m_DiskSpace = new FakeResourceHotUpdateDiskSpace(1024L * 1024L);
            RegisterRemotePrefix();
        }

        /// <summary>删除测试临时根目录。</summary>
        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(m_TestRoot))
            {
                Directory.Delete(m_TestRoot, true);
            }
        }

        /// <summary>首次更新应完成下载、校验、安装、最终整理并发布单调完成进度。</summary>
        [Test]
        public void RunInstallsPlannedFilesAndPublishesVerifiedProgress()
        {
            m_Clock.SetStepOnEachRead(1d);
            ResourceHotUpdateOptions options = CreateOptions(1);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            List<ResourceHotUpdateSnapshot> snapshots = new List<ResourceHotUpdateSnapshot>();
            orchestrator.snapshotChangedEvent.AddListener(snapshot => snapshots.Add(snapshot));
            bool callbackSuccess = false;
            ResourceHotUpdateSnapshot callbackSnapshot = default(ResourceHotUpdateSnapshot);

            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                callbackSuccess = success;
                callbackSnapshot = snapshot;
            }));

            Assert.IsTrue(callbackSuccess, GetErrorMessage(callbackSnapshot));
            Assert.AreEqual(ResourceHotUpdatePhase.Completed, callbackSnapshot.phase);
            Assert.AreEqual(ResourceHotUpdateOutcome.Updated, callbackSnapshot.outcome);
            Assert.AreEqual(2, callbackSnapshot.completedFiles);
            Assert.AreEqual(2, callbackSnapshot.totalFiles);
            Assert.AreEqual(callbackSnapshot.totalBytes, callbackSnapshot.completedBytes);
            Assert.AreEqual(2, callbackSnapshot.targetVersion);
            Assert.AreEqual(2, callbackSnapshot.activeVersion);
            Assert.Greater(callbackSnapshot.downloadSpeed, 0d);
            Assert.IsTrue(orchestrator.resolvePolicy.IsManifestAuthoritative());
            Assert.IsTrue(orchestrator.resolvePolicy.ExistInExternal("config/item.txt"));
            AssertRequested(m_Downloader.requestedUrls, k_BaseUrl + "/version_2/config/item.txt");
            AssertRequested(m_Downloader.requestedUrls, k_BaseUrl + "/version_2/ui/login.assetbundle");
            AssertRootQueried(m_DiskSpace.requestedRoots, m_TempRoot);
            AssertRootQueried(m_DiskSpace.requestedRoots, m_ResourceRoot);
            AssertPhasePresent(snapshots, ResourceHotUpdatePhase.DownloadingEntry);
            AssertPhasePresent(snapshots, ResourceHotUpdatePhase.DownloadingManifest);
            AssertPhasePresent(snapshots, ResourceHotUpdatePhase.VerifyingFiles);
            AssertPhasePresent(snapshots, ResourceHotUpdatePhase.InstallingFiles);
            AssertPhasePresent(snapshots, ResourceHotUpdatePhase.Finalizing);
            AssertUnverifiedBytesExcludedFromCompletedProgress(snapshots);
            AssertProgressMonotonic(snapshots);

            ResourceHotUpdateOrchestrator restarted = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            Assert.AreEqual(2, restarted.snapshot.activeVersion);
            Assert.AreEqual(ResourceHotUpdatePhase.Idle, restarted.snapshot.phase);
        }

        /// <summary>包内资源与服务端一致时应快速完成且不请求任何资源对象。</summary>
        [Test]
        public void RunWithMatchingInternalFilesCompletesUpToDate()
        {
            m_DiskSpace.SetQueryFailure(true);
            ResourceHotUpdateOptions options = CreateOptions(0);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                CreateMatchingInternalFiles(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            bool callbackSuccess = false;
            ResourceHotUpdateSnapshot callbackSnapshot = default(ResourceHotUpdateSnapshot);

            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                callbackSuccess = success;
                callbackSnapshot = snapshot;
            }));

            Assert.IsTrue(callbackSuccess, GetErrorMessage(callbackSnapshot));
            Assert.AreEqual(ResourceHotUpdatePhase.Completed, callbackSnapshot.phase);
            Assert.AreEqual(ResourceHotUpdateOutcome.UpToDate, callbackSnapshot.outcome);
            Assert.IsFalse(callbackSnapshot.hasChanges);
            Assert.AreEqual(0, callbackSnapshot.totalFiles);
            Assert.AreEqual(0, callbackSnapshot.totalBytes);
            AssertNotRequested(m_Downloader.requestedUrls, k_BaseUrl + "/version_2/config/item.txt");
            AssertNotRequested(m_Downloader.requestedUrls, k_BaseUrl + "/version_2/ui/login.assetbundle");
            Assert.IsTrue(orchestrator.resolvePolicy.IsManifestAuthoritative());

            int requestCount = m_Downloader.requestedUrls.Count;
            bool retrySuccess = true;
            ResourceHotUpdateSnapshot retrySnapshot = default(ResourceHotUpdateSnapshot);
            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Retry((success, snapshot) =>
            {
                retrySuccess = success;
                retrySnapshot = snapshot;
            }));

            Assert.IsFalse(retrySuccess);
            Assert.AreEqual(ResourceHotUpdatePhase.Completed, retrySnapshot.phase);
            Assert.AreEqual(requestCount, m_Downloader.requestedUrls.Count);
        }

        /// <summary>单文件首次下载失败应等待并按配置自动重试，最终完成全部文件。</summary>
        [Test]
        public void RunAutomaticallyRetriesFailedFileAndKeepsCompletedProgress()
        {
            string failedUrl = k_BaseUrl + "/version_2/ui/login.assetbundle";
            m_Downloader.AddFailureOnce(failedUrl, "temporary timeout");
            ResourceHotUpdateOptions options = CreateOptions(1);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            List<ResourceHotUpdateSnapshot> snapshots = new List<ResourceHotUpdateSnapshot>();
            orchestrator.snapshotChangedEvent.AddListener(snapshot => snapshots.Add(snapshot));
            bool callbackSuccess = false;
            ResourceHotUpdateSnapshot callbackSnapshot = default(ResourceHotUpdateSnapshot);

            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                callbackSuccess = success;
                callbackSnapshot = snapshot;
            }));

            Assert.IsTrue(callbackSuccess, GetErrorMessage(callbackSnapshot));
            Assert.AreEqual(ResourceHotUpdatePhase.Completed, callbackSnapshot.phase);
            Assert.AreEqual(1, callbackSnapshot.retryCount);
            Assert.AreEqual(2, callbackSnapshot.completedFiles);
            Assert.AreEqual(2, CountRequests(failedUrl));
            AssertPhasePresent(snapshots, ResourceHotUpdatePhase.WaitingRetry);
            AssertProgressMonotonic(snapshots);
        }

        /// <summary>自动重试耗尽后应进入可重试失败终态，手动重试只继续未完成文件。</summary>
        [Test]
        public void RetryAfterExhaustionReusesCompletedExternalFile()
        {
            string completedUrl = k_BaseUrl + "/version_2/config/item.txt";
            string failedUrl = k_BaseUrl + "/version_2/ui/login.assetbundle";
            m_Downloader.AddFailureOnce(failedUrl, "temporary timeout");
            ResourceHotUpdateOptions options = CreateOptions(0);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            bool firstSuccess = true;
            ResourceHotUpdateSnapshot firstSnapshot = default(ResourceHotUpdateSnapshot);
            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                firstSuccess = success;
                firstSnapshot = snapshot;
            }));

            Assert.IsFalse(firstSuccess);
            Assert.AreEqual(ResourceHotUpdatePhase.Failed, firstSnapshot.phase);
            Assert.IsTrue(firstSnapshot.canRetry);
            Assert.AreEqual(ResourceHotUpdateErrorCode.DownloadFailed, firstSnapshot.error.code);
            Assert.AreEqual(1, firstSnapshot.completedFiles);
            Assert.AreEqual(2, firstSnapshot.totalFiles);
            Assert.IsFalse(orchestrator.resolvePolicy.IsManifestAuthoritative());

            bool retrySuccess = false;
            ResourceHotUpdateSnapshot retrySnapshot = default(ResourceHotUpdateSnapshot);
            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Retry((success, snapshot) =>
            {
                retrySuccess = success;
                retrySnapshot = snapshot;
            }));

            Assert.IsTrue(retrySuccess, retrySnapshot.error == null ? string.Empty : retrySnapshot.error.message);
            Assert.AreEqual(ResourceHotUpdatePhase.Completed, retrySnapshot.phase);
            Assert.AreEqual(1, retrySnapshot.completedFiles);
            Assert.AreEqual(1, retrySnapshot.totalFiles);
            Assert.AreEqual(1, CountRequests(completedUrl));
            Assert.AreEqual(2, CountRequests(failedUrl));
            Assert.IsTrue(orchestrator.resolvePolicy.ExistInExternal("config/item.txt"));
            Assert.IsTrue(orchestrator.resolvePolicy.ExistInExternal("ui/login.assetbundle"));
        }

        /// <summary>目标存储容量不足时必须在请求资源对象前失败并允许重试。</summary>
        [Test]
        public void RunFailsBeforeAssetDownloadsWhenDiskSpaceIsInsufficient()
        {
            m_DiskSpace.SetAvailableBytes(m_TempRoot, 0);
            m_DiskSpace.SetAvailableBytes(m_ResourceRoot, 1024L * 1024L);
            ResourceHotUpdateOptions options = CreateOptions(0);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            bool callbackSuccess = true;
            ResourceHotUpdateSnapshot callbackSnapshot = default(ResourceHotUpdateSnapshot);

            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                callbackSuccess = success;
                callbackSnapshot = snapshot;
            }));

            Assert.IsFalse(callbackSuccess);
            Assert.AreEqual(ResourceHotUpdatePhase.Failed, callbackSnapshot.phase);
            Assert.IsTrue(callbackSnapshot.canRetry);
            Assert.AreEqual(ResourceHotUpdateErrorCode.InsufficientSpace, callbackSnapshot.error.code);
            AssertNotRequested(m_Downloader.requestedUrls, k_BaseUrl + "/version_2/config/item.txt");
            AssertNotRequested(m_Downloader.requestedUrls, k_BaseUrl + "/version_2/ui/login.assetbundle");
            Assert.IsFalse(orchestrator.resolvePolicy.IsManifestAuthoritative());
        }

        /// <summary>规划前必须恢复遗留 WritingBin，已验证的恢复文件不得重复下载。</summary>
        [Test]
        public void RunRecoversPendingFileBeforePlanning()
        {
            ResourceFileInfo recoveredInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "config/item.txt",
                2,
                ResourceHotUpdateTestData.s_ContentA);
            ResourceExternalFileStore store = new ResourceExternalFileStore(m_ResourceRoot, m_FileSystem);
            Assert.IsTrue(store.TryBeginWrite(recoveredInfo, out _));
            Assert.IsTrue(store.TryResolveResourcePath(recoveredInfo.name, out string targetPath, out _));
            m_FileSystem.CreateDirectory(Path.GetDirectoryName(targetPath));
            m_FileSystem.WriteAllBytes(targetPath, ResourceHotUpdateTestData.s_ContentA);
            ResourceHotUpdateOptions options = CreateOptions(0);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            bool callbackSuccess = false;
            ResourceHotUpdateSnapshot callbackSnapshot = default(ResourceHotUpdateSnapshot);

            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                callbackSuccess = success;
                callbackSnapshot = snapshot;
            }));

            Assert.IsTrue(callbackSuccess, GetErrorMessage(callbackSnapshot));
            Assert.AreEqual(1, callbackSnapshot.totalFiles);
            Assert.AreEqual(1, callbackSnapshot.completedFiles);
            AssertNotRequested(m_Downloader.requestedUrls, k_BaseUrl + "/version_2/config/item.txt");
            Assert.IsFalse(File.Exists(Path.Combine(m_ResourceRoot, "WritingBin.txt")));
            Assert.IsTrue(orchestrator.resolvePolicy.ExistInExternal("config/item.txt"));
        }

        /// <summary>运行中再次启动必须返回 Busy，且不得破坏正在运行的协程。</summary>
        [Test]
        public void RunRejectsConcurrentInvocationWithBusyError()
        {
            ResourceHotUpdateOptions options = CreateOptions(0);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            bool firstSuccess = false;
            ResourceHotUpdateSnapshot firstSnapshot = default(ResourceHotUpdateSnapshot);
            IEnumerator firstRun = orchestrator.Run((success, snapshot) =>
            {
                firstSuccess = success;
                firstSnapshot = snapshot;
            });

            bool started = firstRun.MoveNext();
            Assert.IsTrue(started);
            Assert.IsTrue(orchestrator.isRunning);
            bool busySuccess = true;
            ResourceHotUpdateSnapshot busySnapshot = default(ResourceHotUpdateSnapshot);
            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                busySuccess = success;
                busySnapshot = snapshot;
            }));

            Assert.IsFalse(busySuccess);
            Assert.AreEqual(ResourceHotUpdateErrorCode.Busy, busySnapshot.error.code);
            Assert.IsFalse(busySnapshot.canRetry);
            ResumeCoroutineAfterFirstYield(firstRun);
            Assert.IsTrue(firstSuccess, firstSnapshot.error == null ? string.Empty : firstSnapshot.error.message);
            Assert.IsFalse(orchestrator.isRunning);
        }

        /// <summary>入口失败后应保留旧策略与可重试终态，手动重试会重新读取远端入口。</summary>
        [Test]
        public void EntryFailureProducesRetryableSnapshotAndRetryRechecksRemote()
        {
            string entryUrl = k_BaseUrl + "/entry.json";
            m_Downloader.AddFailureOnce(entryUrl, "network unavailable");
            ResourceHotUpdateOptions options = CreateOptions(0);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            bool firstSuccess = true;
            ResourceHotUpdateSnapshot firstSnapshot = default(ResourceHotUpdateSnapshot);
            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                firstSuccess = success;
                firstSnapshot = snapshot;
            }));

            Assert.IsFalse(firstSuccess);
            Assert.AreEqual(ResourceHotUpdatePhase.Failed, firstSnapshot.phase);
            Assert.AreEqual(ResourceHotUpdateErrorCode.DownloadFailed, firstSnapshot.error.code);
            Assert.AreEqual(0, firstSnapshot.targetVersion);
            Assert.IsTrue(firstSnapshot.canRetry);
            Assert.IsFalse(orchestrator.resolvePolicy.IsManifestAuthoritative());
            Assert.AreEqual(1, CountRequests(entryUrl));

            bool retrySuccess = false;
            ResourceHotUpdateSnapshot retrySnapshot = default(ResourceHotUpdateSnapshot);
            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Retry((success, snapshot) =>
            {
                retrySuccess = success;
                retrySnapshot = snapshot;
            }));

            Assert.IsTrue(retrySuccess, retrySnapshot.error == null ? string.Empty : retrySnapshot.error.message);
            Assert.AreEqual(ResourceHotUpdatePhase.Completed, retrySnapshot.phase);
            Assert.AreEqual(2, retrySnapshot.targetVersion);
            Assert.AreEqual(2, CountRequests(entryUrl));
        }

        /// <summary>服务端已删除的外存文件应由编排器在下载新资源前清理并稳定写回。</summary>
        [Test]
        public void RunCleansObsoleteExternalFileBeforeInstallingNewFiles()
        {
            ResourceFileInfo obsoleteInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/obsolete.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            ResourceExternalFileStore store = new ResourceExternalFileStore(m_ResourceRoot, m_FileSystem);
            Assert.IsTrue(store.TryBeginWrite(obsoleteInfo, out _));
            Assert.IsTrue(store.TryResolveResourcePath(obsoleteInfo.name, out string obsoletePath, out _));
            m_FileSystem.CreateDirectory(Path.GetDirectoryName(obsoletePath));
            m_FileSystem.WriteAllBytes(obsoletePath, ResourceHotUpdateTestData.s_ContentA);
            Assert.IsTrue(store.TryLoad(out ResourceFileList storedFiles, out _));
            Assert.IsTrue(store.TryAppendRecord(storedFiles, obsoleteInfo, out _));
            Assert.IsTrue(store.TryCompleteWrite(obsoleteInfo.name, out _));
            Assert.IsTrue(store.TrySaveCompacted(storedFiles, out _));
            ResourceHotUpdateOptions options = CreateOptions(0);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            List<ResourceHotUpdateSnapshot> snapshots = new List<ResourceHotUpdateSnapshot>();
            orchestrator.snapshotChangedEvent.AddListener(snapshot => snapshots.Add(snapshot));
            bool callbackSuccess = false;
            ResourceHotUpdateSnapshot callbackSnapshot = default(ResourceHotUpdateSnapshot);

            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                callbackSuccess = success;
                callbackSnapshot = snapshot;
            }));

            Assert.IsTrue(callbackSuccess, GetErrorMessage(callbackSnapshot));
            Assert.AreEqual(ResourceHotUpdateOutcome.Updated, callbackSnapshot.outcome);
            AssertPhasePresent(snapshots, ResourceHotUpdatePhase.CleaningFiles);
            Assert.IsFalse(File.Exists(obsoletePath));
            Assert.IsFalse(orchestrator.resolvePolicy.ExistInExternal(obsoleteInfo.name));
            Assert.AreEqual(2, callbackSnapshot.completedFiles);
        }

        /// <summary>事务安装失败可能已改动正式文件，不应被自动重试，必须交给手动恢复流程。</summary>
        [Test]
        public void TransactionInstallFailureIsNotAutomaticallyRetried()
        {
            FaultInjectingResourceHotUpdateFileSystem faultFileSystem =
                new FaultInjectingResourceHotUpdateFileSystem();
            faultFileSystem.FailReplaceOnCall(2);
            ResourceHotUpdateOptions options = CreateOptions(2);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                faultFileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            bool callbackSuccess = true;
            ResourceHotUpdateSnapshot callbackSnapshot = default(ResourceHotUpdateSnapshot);

            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                callbackSuccess = success;
                callbackSnapshot = snapshot;
            }));

            Assert.IsFalse(callbackSuccess);
            Assert.AreEqual(ResourceHotUpdatePhase.Failed, callbackSnapshot.phase);
            Assert.AreEqual(ResourceHotUpdateErrorCode.InstallFailed, callbackSnapshot.error.code);
            Assert.AreEqual(0, callbackSnapshot.retryCount);
            Assert.AreEqual(1, CountRequests(k_BaseUrl + "/version_2/config/item.txt"));
            Assert.IsTrue(callbackSnapshot.canRetry);
        }

        /// <summary>并发下载应重叠传输并在单协程调度中串行完成正式提交和进度累计。</summary>
        [Test]
        public void RunDownloadsConcurrentlyAndCommitsEachFileSerially()
        {
            string firstUrl = k_BaseUrl + "/version_2/config/item.txt";
            string secondUrl = k_BaseUrl + "/version_2/ui/login.assetbundle";
            m_Downloader.AddProgressiveResponse(firstUrl, ResourceHotUpdateTestData.s_ContentA, 2);
            m_Downloader.AddProgressiveResponse(secondUrl, ResourceHotUpdateTestData.s_ContentB, 2);
            ResourceHotUpdateOptions options = CreateOptions(0, 0d, 2);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            List<ResourceHotUpdateSnapshot> snapshots = new List<ResourceHotUpdateSnapshot>();
            orchestrator.snapshotChangedEvent.AddListener(snapshot => snapshots.Add(snapshot));
            bool callbackSuccess = false;
            ResourceHotUpdateSnapshot callbackSnapshot = default(ResourceHotUpdateSnapshot);

            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                callbackSuccess = success;
                callbackSnapshot = snapshot;
            }));

            Assert.IsTrue(callbackSuccess, GetErrorMessage(callbackSnapshot));
            Assert.AreEqual(2, callbackSnapshot.completedFiles);
            Assert.AreEqual(2, callbackSnapshot.totalFiles);
            long expectedInflightBytes = ResourceHotUpdateTestData.s_ContentA.Length / 2 +
                ResourceHotUpdateTestData.s_ContentB.Length / 2;
            AssertConcurrentInflightSnapshot(snapshots, expectedInflightBytes);
            AssertRequested(m_Downloader.requestedUrls, firstUrl);
            AssertRequested(m_Downloader.requestedUrls, secondUrl);
            AssertProgressMonotonic(snapshots);
        }

        /// <summary>并发度配置为一时不得同时启动第二个文件下载。</summary>
        [Test]
        public void RunRespectsMaximumConcurrentDownloadLimit()
        {
            string firstUrl = k_BaseUrl + "/version_2/config/item.txt";
            string secondUrl = k_BaseUrl + "/version_2/ui/login.assetbundle";
            m_Downloader.AddProgressiveResponse(firstUrl, ResourceHotUpdateTestData.s_ContentA, 2);
            m_Downloader.AddProgressiveResponse(secondUrl, ResourceHotUpdateTestData.s_ContentB, 2);
            ResourceHotUpdateOptions options = CreateOptions(0, 0d, 1);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            List<ResourceHotUpdateSnapshot> snapshots = new List<ResourceHotUpdateSnapshot>();
            orchestrator.snapshotChangedEvent.AddListener(snapshot => snapshots.Add(snapshot));
            bool callbackSuccess = false;
            ResourceHotUpdateSnapshot callbackSnapshot = default(ResourceHotUpdateSnapshot);

            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                callbackSuccess = success;
                callbackSnapshot = snapshot;
            }));

            Assert.IsTrue(callbackSuccess, GetErrorMessage(callbackSnapshot));
            int maximumActiveFiles = 0;
            for (int index = 0; index < snapshots.Count; ++index)
            {
                bool isHigher = snapshots[index].activeFileCount > maximumActiveFiles;
                if (isHigher)
                {
                    maximumActiveFiles = snapshots[index].activeFileCount;
                }
            }

            Assert.AreEqual(1, maximumActiveFiles);
            Assert.AreEqual(2, callbackSnapshot.completedFiles);
        }

        /// <summary>其他并发下载失败终止时，必须释放并清理尚未完成的临时下载。</summary>
        [Test]
        public void FatalFailureAbortsConcurrentDownloadAndCleansTemporaryFile()
        {
            string firstUrl = k_BaseUrl + "/version_2/config/item.txt";
            string secondUrl = k_BaseUrl + "/version_2/ui/login.assetbundle";
            m_Downloader.AddProgressiveResponse(firstUrl, ResourceHotUpdateTestData.s_ContentA, 3);
            m_Downloader.AddFailureOnce(secondUrl, "simulated concurrent failure");
            ResourceHotUpdateOptions options = CreateOptions(0, 0d, 2);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            bool callbackSuccess = true;
            ResourceHotUpdateSnapshot callbackSnapshot = default(ResourceHotUpdateSnapshot);

            ResourceHotUpdateTestData.RunCoroutine(orchestrator.Run((success, snapshot) =>
            {
                callbackSuccess = success;
                callbackSnapshot = snapshot;
            }));

            Assert.IsFalse(callbackSuccess);
            Assert.AreEqual(ResourceHotUpdatePhase.Failed, callbackSnapshot.phase);
            Assert.AreEqual(0, callbackSnapshot.activeFileCount);
            Assert.AreEqual(1, CountRequests(firstUrl));
            Assert.AreEqual(1, CountRequests(secondUrl));
            string temporaryPath = Path.Combine(
                m_TempRoot,
                "version_2",
                "config",
                "item.txt.download.tmp");
            Assert.IsFalse(File.Exists(temporaryPath));
            Assert.IsFalse(orchestrator.resolvePolicy.IsManifestAuthoritative());
        }

        /// <summary>并发槽位全部被待执行任务占用且存在延迟重试时，调度器不得死锁并应最终完成。</summary>
        [Test]
        public void DelayedRetryDoesNotDeadlockPendingConcurrentTasks()
        {
            string[] names = { "a.bin", "b.bin", "c.bin", "d.bin" };
            string[] rows = new string[names.Length];
            for (int index = 0; index < names.Length; ++index)
            {
                rows[index] = ResourceHotUpdateTestData.CreateRow(
                    names[index],
                    2,
                    ResourceHotUpdateTestData.s_ContentA);
                m_Downloader.AddResponse(
                    k_BaseUrl + "/version_2/" + names[index],
                    ResourceHotUpdateTestData.s_ContentA);
            }

            string rowText = string.Join("\n", rows) + "\n";
            byte[] manifestZip = ResourceHotUpdateTestData.CreateZipBytes(
                "file_list.txt",
                Encoding.UTF8.GetBytes(rowText));
            m_Downloader.AddResponse(k_BaseUrl + "/version_2/file_list.txt.zip", manifestZip);
            string firstUrl = k_BaseUrl + "/version_2/a.bin";
            m_Downloader.AddFailureOnce(firstUrl, "delayed retry required");
            m_Clock.SetStepOnEachRead(1d);
            ResourceHotUpdateOptions options = CreateOptions(1, 100d, 2);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            bool callbackSuccess = false;
            ResourceHotUpdateSnapshot callbackSnapshot = default(ResourceHotUpdateSnapshot);

            RunCoroutineWithLimit(
                orchestrator.Run((success, snapshot) =>
                {
                    callbackSuccess = success;
                    callbackSnapshot = snapshot;
                }),
                5000);

            Assert.IsTrue(callbackSuccess, GetErrorMessage(callbackSnapshot));
            Assert.AreEqual(4, callbackSnapshot.completedFiles);
            Assert.AreEqual(1, callbackSnapshot.retryCount);
            Assert.AreEqual(2, CountRequests(firstUrl));
        }

        /// <summary>确认下载器请求列表中存在指定完整地址。</summary>
        /// <param name="requestedUrls">按时间记录的请求地址。</param>
        /// <param name="expectedUrl">期望地址。</param>
        static void AssertRequested(IReadOnlyList<string> requestedUrls, string expectedUrl)
        {
            bool found = false;
            for (int index = 0; index < requestedUrls.Count; ++index)
            {
                bool matches = requestedUrls[index] == expectedUrl;
                if (matches)
                {
                    found = true;
                    break;
                }
            }

            Assert.IsTrue(found, "未请求地址: " + expectedUrl);
        }

        /// <summary>提取终态快照的错误文本，供成功断言提供可读失败信息。</summary>
        /// <param name="snapshot">终态快照。</param>
        /// <returns>错误文本；无错误时为空字符串。</returns>
        static string GetErrorMessage(ResourceHotUpdateSnapshot snapshot)
        {
            ResourceHotUpdateError error = snapshot.error;
            string message = string.Empty;
            if (error != null)
            {
                message = error.message;
            }

            return message;
        }

        /// <summary>确认下载器从未请求指定地址。</summary>
        /// <param name="requestedUrls">按时间记录的请求地址。</param>
        /// <param name="forbiddenUrl">不应出现的地址。</param>
        static void AssertNotRequested(IReadOnlyList<string> requestedUrls, string forbiddenUrl)
        {
            bool found = false;
            for (int index = 0; index < requestedUrls.Count; ++index)
            {
                bool matches = requestedUrls[index] == forbiddenUrl;
                if (matches)
                {
                    found = true;
                    break;
                }
            }

            Assert.IsFalse(found, "不应请求地址: " + forbiddenUrl);
        }

        /// <summary>确认磁盘空间提供器已查询指定根目录。</summary>
        /// <param name="requestedRoots">按顺序记录的查询目录。</param>
        /// <param name="expectedRoot">期望目录。</param>
        static void AssertRootQueried(IReadOnlyList<string> requestedRoots, string expectedRoot)
        {
            bool found = false;
            for (int index = 0; index < requestedRoots.Count; ++index)
            {
                bool matches = requestedRoots[index] == expectedRoot;
                if (matches)
                {
                    found = true;
                    break;
                }
            }

            Assert.IsTrue(found, "未检查容量目录: " + expectedRoot);
        }

        /// <summary>统计下载器请求指定地址的次数。</summary>
        /// <param name="url">完整地址。</param>
        /// <returns>请求次数。</returns>
        int CountRequests(string url)
        {
            int count = 0;
            IReadOnlyList<string> requestedUrls = m_Downloader.requestedUrls;
            for (int index = 0; index < requestedUrls.Count; ++index)
            {
                bool matches = requestedUrls[index] == url;
                if (matches)
                {
                    ++count;
                }
            }

            return count;
        }

        /// <summary>确认指定阶段至少发布过一次状态快照。</summary>
        /// <param name="snapshots">状态事件列表。</param>
        /// <param name="phase">期望出现的阶段。</param>
        static void AssertPhasePresent(
            List<ResourceHotUpdateSnapshot> snapshots,
            ResourceHotUpdatePhase phase)
        {
            bool found = false;
            for (int index = 0; index < snapshots.Count; ++index)
            {
                bool matches = snapshots[index].phase == phase;
                if (matches)
                {
                    found = true;
                    break;
                }
            }

            Assert.IsTrue(found, "未发布阶段: " + phase);
        }

        /// <summary>从已经完成首次 MoveNext 的根协程继续驱动其当前嵌套枚举器。</summary>
        /// <param name="root">已经首次推进并停在嵌套协程处的根枚举器。</param>
        static void ResumeCoroutineAfterFirstYield(IEnumerator root)
        {
            Stack<IEnumerator> stack = new Stack<IEnumerator>();
            stack.Push(root);
            IEnumerator firstNested = root.Current as IEnumerator;
            if (firstNested != null)
            {
                stack.Push(firstNested);
            }

            while (stack.Count > 0)
            {
                IEnumerator current = stack.Peek();
                bool hasNext = current.MoveNext();
                if (!hasNext)
                {
                    stack.Pop();
                    continue;
                }

                IEnumerator nested = current.Current as IEnumerator;
                if (nested != null)
                {
                    stack.Push(nested);
                }
            }
        }

        /// <summary>创建使用本轮路径和显式重试配置的运行选项。</summary>
        /// <param name="retryCount">单文件失败后的自动重试次数。</param>
        /// <returns>资源热更配置。</returns>
        ResourceHotUpdateOptions CreateOptions(
            int retryCount,
            double retryDelaySeconds = 0d,
            int maxConcurrentDownloads = 4)
        {
            ResourceHotUpdateOptions options = new ResourceHotUpdateOptions(
                k_BaseUrl + "/entry.json",
                m_ResourceRoot,
                m_TempRoot,
                15,
                8L * 1024L * 1024L,
                1,
                retryCount,
                retryDelaySeconds,
                maxConcurrentDownloads);
            return options;
        }

        /// <summary>确认完成文件数和字节数在所有非终态快照中不倒退。</summary>
        /// <param name="snapshots">状态事件列表。</param>
        static void AssertProgressMonotonic(List<ResourceHotUpdateSnapshot> snapshots)
        {
            int lastCompletedFiles = 0;
            long lastCompletedBytes = 0;
            for (int index = 0; index < snapshots.Count; ++index)
            {
                ResourceHotUpdateSnapshot snapshot = snapshots[index];
                Assert.GreaterOrEqual(snapshot.completedFiles, lastCompletedFiles);
                Assert.GreaterOrEqual(snapshot.completedBytes, lastCompletedBytes);
                lastCompletedFiles = snapshot.completedFiles;
                lastCompletedBytes = snapshot.completedBytes;
            }
        }

        /// <summary>确认校验阶段展示当前文件字节时，不会提前增加已完成文件和字节。</summary>
        /// <param name="snapshots">状态事件列表。</param>
        static void AssertUnverifiedBytesExcludedFromCompletedProgress(
            List<ResourceHotUpdateSnapshot> snapshots)
        {
            bool foundUnverifiedProgress = false;
            for (int index = 0; index < snapshots.Count; ++index)
            {
                ResourceHotUpdateSnapshot snapshot = snapshots[index];
                bool isVerifying = snapshot.phase == ResourceHotUpdatePhase.VerifyingFiles;
                bool hasCurrentBytes = snapshot.currentFileBytes > 0;
                bool hasNoCompletedBytes = snapshot.completedBytes == 0;
                if (isVerifying && hasCurrentBytes && hasNoCompletedBytes)
                {
                    foundUnverifiedProgress = true;
                    break;
                }
            }

            Assert.IsTrue(foundUnverifiedProgress, "未验证到下载中字节与完成字节隔离");
        }

        /// <summary>确认至少出现两个文件同时传输且完成字节尚未提前增加的快照。</summary>
        /// <param name="snapshots">状态事件列表。</param>
        /// <param name="expectedInflightBytes">两个活动文件首步完成后的字节和。</param>
        static void AssertConcurrentInflightSnapshot(
            List<ResourceHotUpdateSnapshot> snapshots,
            long expectedInflightBytes)
        {
            bool foundConcurrent = false;
            for (int index = 0; index < snapshots.Count; ++index)
            {
                ResourceHotUpdateSnapshot snapshot = snapshots[index];
                bool hasTwoActiveFiles = snapshot.activeFileCount == 2;
                bool hasExpectedInflightBytes = snapshot.currentFileBytes == expectedInflightBytes;
                bool hasNoCompletedFiles = snapshot.completedFiles == 0 && snapshot.completedBytes == 0;
                bool hasPrematureSecondActive = hasTwoActiveFiles && snapshot.currentFileBytes > 0 &&
                    snapshot.currentFileBytes < expectedInflightBytes && hasNoCompletedFiles;
                Assert.IsFalse(
                    hasPrematureSecondActive,
                    "第二个文件尚未产生下载字节时不得计为活动文件");
                if (hasTwoActiveFiles && hasExpectedInflightBytes && hasNoCompletedFiles)
                {
                    foundConcurrent = true;
                    break;
                }
            }

            Assert.IsTrue(foundConcurrent, "未观察到两个文件并发下载且完成进度保持为零");
        }

        /// <summary>在有限次 MoveNext 内驱动协程，防止调度缺陷导致同步测试永久循环。</summary>
        /// <param name="root">根协程。</param>
        /// <param name="maxMoves">允许的最大推进次数。</param>
        static void RunCoroutineWithLimit(IEnumerator root, int maxMoves)
        {
            Stack<IEnumerator> stack = new Stack<IEnumerator>();
            stack.Push(root);
            int moveCount = 0;
            while (stack.Count > 0)
            {
                IEnumerator current = stack.Peek();
                bool hasNext = current.MoveNext();
                ++moveCount;
                if (moveCount > maxMoves)
                {
                    Assert.Fail("协程超过最大推进次数，疑似并发调度死锁");
                }

                if (!hasNext)
                {
                    stack.Pop();
                    continue;
                }

                IEnumerator nested = current.Current as IEnumerator;
                if (nested != null)
                {
                    stack.Push(nested);
                }
            }
        }

        /// <summary>注册入口、清单和两个测试资源响应。</summary>
        void RegisterRemotePrefix()
        {
            string entryUrl = k_BaseUrl + "/entry.json";
            m_Downloader.AddResponse(entryUrl, CreateEntryJson(k_BaseUrl, 2));
            string[] rows =
            {
                ResourceHotUpdateTestData.CreateRow(
                    "config/item.txt",
                    2,
                    ResourceHotUpdateTestData.s_ContentA),
                ResourceHotUpdateTestData.CreateRow(
                    "ui/login.assetbundle",
                    2,
                    ResourceHotUpdateTestData.s_ContentB),
            };
            string rowText = string.Join("\n", rows) + "\n";
            byte[] manifestZip = ResourceHotUpdateTestData.CreateZipBytes(
                "file_list.txt",
                Encoding.UTF8.GetBytes(rowText));
            m_Downloader.AddResponse(k_BaseUrl + "/version_2/file_list.txt.zip", manifestZip);
            m_Downloader.AddResponse(
                k_BaseUrl + "/version_2/config/item.txt",
                ResourceHotUpdateTestData.s_ContentA);
            m_Downloader.AddResponse(
                k_BaseUrl + "/version_2/ui/login.assetbundle",
                ResourceHotUpdateTestData.s_ContentB);
        }

        /// <summary>构造与服务端清单完全一致的包内资源集合。</summary>
        /// <returns>包内文件清单。</returns>
        static ResourceFileList CreateMatchingInternalFiles()
        {
            string firstRow = ResourceHotUpdateTestData.CreateRow(
                "config/item.txt",
                2,
                ResourceHotUpdateTestData.s_ContentA);
            string secondRow = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentB);
            ResourceFileList files = ResourceHotUpdateTestData.CreateFileList(firstRow, secondRow);
            return files;
        }

        /// <summary>创建入口 JSON。</summary>
        /// <param name="baseUrl">清单基础地址。</param>
        /// <param name="version">目标清单版本。</param>
        /// <returns>入口 JSON 字节。</returns>
        static byte[] CreateEntryJson(string baseUrl, int version)
        {
            string json = string.Format(
                CultureInfo.InvariantCulture,
                "{{\"encoding\":\"utf-8\",\"file_list_base_url\":\"{0}\"," +
                    "\"file_list_no\":{1},\"schema_version\":1}}",
                baseUrl,
                version);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            return bytes;
        }

    }
}
