using System;
using System.Collections;
using System.Globalization;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 串行执行版本检查、清单比较、清理、下载校验安装和最终整理的多文件资源更新编排器。
    /// </summary>
    public sealed class ResourceHotUpdateOrchestrator
    {
        /// <summary>项目注入的资源和重试配置。</summary>
        readonly ResourceHotUpdateOptions m_Options;

        /// <summary>安装包内由最终包体生成的资源清单。</summary>
        readonly ResourceFileList m_InternalFiles;

        /// <summary>平台文件系统适配器。</summary>
        readonly IResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>入口、清单和资源对象下载器。</summary>
        readonly IResourceHotUpdateDownloader m_Downloader;

        /// <summary>速度和重试计时使用的单调时钟。</summary>
        readonly IResourceHotUpdateClock m_Clock;

        /// <summary>下载前容量检查使用的平台磁盘空间。</summary>
        readonly IResourceHotUpdateDiskSpace m_DiskSpace;

        /// <summary>入口和清单下载解析器。</summary>
        readonly ResourceHotUpdateBootstrap m_Bootstrap;

        /// <summary>外存清单和单文件事务存储。</summary>
        readonly ResourceExternalFileStore m_Store;

        /// <summary>本轮复用并填充的更新计划。</summary>
        readonly ResourceUpdatePlan m_Plan;

        /// <summary>当前进程共享的 FileMgr 外存解析策略。</summary>
        readonly ResourceHotUpdateResolvePolicy m_ResolvePolicy;

        /// <summary>状态快照变更事件。</summary>
        readonly RunEvent<ResourceHotUpdateSnapshot> m_SnapshotChangedEvent =
            new RunEvent<ResourceHotUpdateSnapshot>();

        /// <summary>当前对外可见的状态快照。</summary>
        ResourceHotUpdateSnapshot m_Snapshot;

        /// <summary>本轮恢复后的外存有效文件集合。</summary>
        ResourceFileList m_ExternalFiles;

        /// <summary>本轮使用的单文件安装器。</summary>
        ResourceHotUpdateFileInstaller m_Installer;

        /// <summary>本轮解析后的目标版本入口。</summary>
        ResourceVersionEntry m_TargetEntry;

        /// <summary>本轮入口下载回调结果。</summary>
        bool m_EntryCallbackSucceeded;

        /// <summary>本轮入口下载回调返回的入口对象。</summary>
        ResourceVersionEntry m_EntryCallbackValue;

        /// <summary>本轮清单下载回调结果。</summary>
        bool m_ManifestCallbackSucceeded;

        /// <summary>本轮清单下载回调返回的清单对象。</summary>
        ResourceServerManifest m_ManifestCallbackValue;

        /// <summary>最近一次异步步骤返回的错误。</summary>
        ResourceHotUpdateError m_CallbackError;

        /// <summary>当前单文件安装是否成功。</summary>
        bool m_FileInstallSucceeded;

        /// <summary>当前单文件安装错误。</summary>
        ResourceHotUpdateError m_FileInstallError;

        /// <summary>本轮是否已因失败进入终态。</summary>
        bool m_AttemptFailed;

        /// <summary>本轮编排是否成功结束。</summary>
        bool m_AttemptSucceeded;

        /// <summary>本轮协程是否正在运行。</summary>
        bool m_IsRunning;

        /// <summary>本轮累计自动重试次数。</summary>
        int m_AutoRetryCount;

        /// <summary>本轮更新时间起点。</summary>
        double m_AttemptStartedAt;

        /// <summary>FileMgr 当前使用的外存清单策略。</summary>
        public ResourceHotUpdateResolvePolicy resolvePolicy
        {
            get { return m_ResolvePolicy; }
        }

        /// <summary>状态快照变更事件；监听方只接收值类型快照。</summary>
        public RunEvent<ResourceHotUpdateSnapshot> snapshotChangedEvent
        {
            get { return m_SnapshotChangedEvent; }
        }

        /// <summary>当前对外状态快照副本。</summary>
        public ResourceHotUpdateSnapshot snapshot
        {
            get { return m_Snapshot; }
        }

        /// <summary>编排协程是否正在运行。</summary>
        public bool isRunning
        {
            get { return m_IsRunning; }
        }

        /// <summary>
        /// 创建绑定项目配置、本地清单和平台适配器的资源更新编排器。
        /// </summary>
        /// <param name="options">资源和重试配置。</param>
        /// <param name="internalFiles">安装包内资源清单。</param>
        /// <param name="fileSystem">平台文件系统。</param>
        /// <param name="downloader">入口、清单和资源下载器。</param>
        /// <param name="clock">单调时间源。</param>
        /// <param name="diskSpace">目标存储可用空间提供器。</param>
        public ResourceHotUpdateOrchestrator(
            ResourceHotUpdateOptions options,
            ResourceFileList internalFiles,
            IResourceHotUpdateFileSystem fileSystem,
            IResourceHotUpdateDownloader downloader,
            IResourceHotUpdateClock clock,
            IResourceHotUpdateDiskSpace diskSpace)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (internalFiles == null)
            {
                throw new ArgumentNullException(nameof(internalFiles));
            }

            if (fileSystem == null)
            {
                throw new ArgumentNullException(nameof(fileSystem));
            }

            if (downloader == null)
            {
                throw new ArgumentNullException(nameof(downloader));
            }

            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            if (diskSpace == null)
            {
                throw new ArgumentNullException(nameof(diskSpace));
            }

            m_Options = options;
            m_InternalFiles = internalFiles;
            m_FileSystem = fileSystem;
            m_Downloader = downloader;
            m_Clock = clock;
            m_DiskSpace = diskSpace;
            m_Bootstrap = new ResourceHotUpdateBootstrap(options, downloader, fileSystem);
            m_Store = new ResourceExternalFileStore(options.resourceRootDirectory, fileSystem);
            m_Plan = new ResourceUpdatePlan();
            m_ResolvePolicy = new ResourceHotUpdateResolvePolicy(options.resourceRootDirectory, fileSystem);
            m_Snapshot = CreateInitialSnapshot(options.packageVersion);
        }

        /// <summary>
        /// 执行一次完整资源更新；可在终态后再次调用来重新检查远端版本。
        /// </summary>
        /// <param name="callback">完成回调，参数为成功标记和终态快照。</param>
        /// <returns>可由 Unity 协程驱动的枚举器。</returns>
        public IEnumerator Run(Run<bool, ResourceHotUpdateSnapshot> callback)
        {
            bool isBusy = m_IsRunning;
            if (isBusy)
            {
                ResourceHotUpdateSnapshot busySnapshot = m_Snapshot;
                busySnapshot.error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.Busy,
                    "已有资源更新协程正在运行");
                busySnapshot.canRetry = false;
                NotifyResult(callback, false, busySnapshot);
                yield break;
            }

            m_IsRunning = true;
            BeginRun();
            try
            {
                yield return RunAttempt();
            }
            finally
            {
                m_IsRunning = false;
            }

            bool success = m_AttemptSucceeded;
            NotifyResult(callback, success, m_Snapshot);
        }

        /// <summary>
        /// 在失败终态后重试当前更新，已成功写入的外存文件会在重新规划时跳过。
        /// </summary>
        /// <param name="callback">完成回调，参数为成功标记和终态快照。</param>
        /// <returns>可由 Unity 协程驱动的枚举器。</returns>
        public IEnumerator Retry(Run<bool, ResourceHotUpdateSnapshot> callback)
        {
            bool canRetry = !m_IsRunning && m_Snapshot.phase == ResourceHotUpdatePhase.Failed &&
                m_Snapshot.canRetry;
            if (!canRetry)
            {
                NotifyResult(callback, false, m_Snapshot);
                yield break;
            }

            yield return Run(callback);
        }

        /// <summary>初始化一次新运行的计数、终态字段和起始时间。</summary>
        void BeginRun()
        {
            int packageVersion = m_Options.packageVersion;
            int activeVersion = m_Snapshot.activeVersion;
            if (activeVersion <= 0)
            {
                activeVersion = packageVersion;
            }

            m_Snapshot.phase = ResourceHotUpdatePhase.DownloadingEntry;
            m_Snapshot.outcome = ResourceHotUpdateOutcome.None;
            m_Snapshot.packageVersion = packageVersion;
            m_Snapshot.activeVersion = activeVersion;
            m_Snapshot.targetVersion = 0;
            m_Snapshot.totalFiles = 0;
            m_Snapshot.completedFiles = 0;
            m_Snapshot.totalBytes = 0;
            m_Snapshot.completedBytes = 0;
            m_Snapshot.currentFileBytes = 0;
            m_Snapshot.downloadSpeed = 0d;
            m_Snapshot.elapsedSeconds = 0d;
            m_Snapshot.currentFileName = string.Empty;
            m_Snapshot.retryCount = 0;
            m_Snapshot.error = null;
            m_Snapshot.canRetry = false;
            m_Snapshot.hasChanges = false;
            m_TargetEntry = null;
            m_ExternalFiles = null;
            m_Installer = null;
            m_EntryCallbackSucceeded = false;
            m_EntryCallbackValue = null;
            m_ManifestCallbackSucceeded = false;
            m_ManifestCallbackValue = null;
            m_CallbackError = null;
            m_FileInstallSucceeded = false;
            m_FileInstallError = null;
            m_AttemptFailed = false;
            m_AttemptSucceeded = false;
            m_AutoRetryCount = 0;
            m_AttemptStartedAt = m_Clock.realtimeSeconds;
            PublishSnapshot();
        }

        /// <summary>按稳定顺序执行本次更新尝试。</summary>
        /// <returns>可由 Unity 协程驱动的枚举器。</returns>
        IEnumerator RunAttempt()
        {
            yield return m_Bootstrap.DownloadEntry(OnEntryDownloaded);
            if (!m_EntryCallbackSucceeded)
            {
                FailWithCurrentError();
                yield break;
            }

            m_TargetEntry = m_EntryCallbackValue;
            m_Snapshot.targetVersion = m_TargetEntry.fileListNo;
            m_Snapshot.phase = ResourceHotUpdatePhase.DownloadingManifest;
            PublishSnapshot();

            yield return m_Bootstrap.DownloadManifest(m_TargetEntry, OnManifestDownloaded);
            if (!m_ManifestCallbackSucceeded)
            {
                FailWithCurrentError();
                yield break;
            }

            m_Snapshot.phase = ResourceHotUpdatePhase.PreparingLocalFiles;
            PublishSnapshot();
            bool prepared = PrepareLocalFiles(m_ManifestCallbackValue);
            if (!prepared)
            {
                yield break;
            }

            if (m_Plan.cleanupFiles.Count > 0)
            {
                m_Snapshot.phase = ResourceHotUpdatePhase.CleaningFiles;
                PublishSnapshot();
                bool cleaned = m_Installer.TryCleanupFiles(m_Plan, out ResourceHotUpdateError cleanupError);
                if (!cleaned)
                {
                    Fail(cleanupError);
                    yield break;
                }
            }

            if (m_Plan.downloadFiles.Count > 0)
            {
                yield return RunDownloadFiles();
                if (m_AttemptFailed)
                {
                    yield break;
                }
            }

            m_Snapshot.phase = ResourceHotUpdatePhase.Finalizing;
            PublishSnapshot();
            bool finalized = m_Installer.TryFinalize(m_ResolvePolicy, out ResourceHotUpdateError finalizeError);
            if (!finalized)
            {
                Fail(finalizeError);
                yield break;
            }

            bool hasChanges = m_Plan.hasChanges;
            m_Snapshot.phase = ResourceHotUpdatePhase.Completed;
            m_Snapshot.outcome = hasChanges ? ResourceHotUpdateOutcome.Updated : ResourceHotUpdateOutcome.UpToDate;
            m_Snapshot.activeVersion = m_Snapshot.targetVersion;
            m_Snapshot.currentFileName = string.Empty;
            m_Snapshot.currentFileBytes = 0;
            m_Snapshot.error = null;
            m_Snapshot.canRetry = false;
            PublishSnapshot();
            m_AttemptSucceeded = true;
        }

        /// <summary>加载并恢复外存清单，生成更新计划并检查磁盘空间。</summary>
        /// <param name="manifest">刚下载解析的服务端完整清单。</param>
        /// <returns>本地状态准备完成时返回 <c>true</c>。</returns>
        bool PrepareLocalFiles(ResourceServerManifest manifest)
        {
            bool loaded = m_Store.TryLoad(out ResourceFileList externalFiles, out ResourceHotUpdateError loadError);
            if (!loaded)
            {
                Fail(loadError);
                return false;
            }

            bool recovered = m_Store.TryRecoverPending(
                externalFiles,
                out bool hasRecovery,
                out ResourceHotUpdateError recoveryError);
            if (!recovered)
            {
                Fail(recoveryError);
                return false;
            }

            m_ExternalFiles = externalFiles;
            m_Installer = new ResourceHotUpdateFileInstaller(
                m_Options,
                m_Store,
                m_FileSystem,
                m_Downloader,
                m_ExternalFiles);
            bool planned = ResourceUpdatePlanner.TryCreatePlan(
                m_InternalFiles,
                m_ExternalFiles,
                manifest,
                m_Store,
                m_Plan,
                out ResourceHotUpdateError planError);
            if (!planned)
            {
                Fail(planError);
                return false;
            }

            int totalFiles = m_Plan.downloadFiles.Count;
            long totalBytes = m_Plan.downloadTotalBytes;
            m_Snapshot.totalFiles = totalFiles;
            m_Snapshot.completedFiles = 0;
            m_Snapshot.totalBytes = totalBytes;
            m_Snapshot.completedBytes = 0;
            m_Snapshot.hasChanges = m_Plan.hasChanges;
            PublishSnapshot();

            bool requiresTransferSpace = totalBytes > 0;
            if (!requiresTransferSpace)
            {
                return true;
            }

            bool tempHasSpace = CheckAvailableSpace(
                m_Options.tempRootDirectory,
                totalBytes,
                "临时目录",
                out ResourceHotUpdateError tempSpaceError);
            if (!tempHasSpace)
            {
                Fail(tempSpaceError);
                return false;
            }

            bool resourceHasSpace = CheckAvailableSpace(
                m_Options.resourceRootDirectory,
                totalBytes,
                "资源目录",
                out ResourceHotUpdateError resourceSpaceError);
            if (!resourceHasSpace)
            {
                Fail(resourceSpaceError);
                return false;
            }

            return true;
        }

        /// <summary>
        /// 查询指定根目录所在存储并确认不少于本轮传输总字节。
        /// </summary>
        /// <param name="rootDirectory">待检查根目录。</param>
        /// <param name="requiredBytes">所需传输字节。</param>
        /// <param name="rootName">错误说明中的目录用途。</param>
        /// <param name="error">失败时返回容量查询或空间不足错误。</param>
        /// <returns>可用空间充足时返回 <c>true</c>。</returns>
        bool CheckAvailableSpace(
            string rootDirectory,
            long requiredBytes,
            string rootName,
            out ResourceHotUpdateError error)
        {
            error = null;
            bool known = m_DiskSpace.TryGetAvailableBytes(
                rootDirectory,
                out long availableBytes,
                out ResourceHotUpdateError queryError);
            if (!known)
            {
                error = queryError;
                if (error == null)
                {
                    error = new ResourceHotUpdateError(
                        ResourceHotUpdateErrorCode.IoError,
                        rootName + "容量查询失败");
                }

                return false;
            }

            bool enough = availableBytes >= requiredBytes;
            if (!enough)
            {
                string message = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}空间不足，需要 {1} 字节，可用 {2} 字节",
                    rootName,
                    requiredBytes,
                    availableBytes);
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InsufficientSpace,
                    message);
            }

            return enough;
        }

        /// <summary>串行安装计划中的资源，并对单个文件执行有限次数自动重试。</summary>
        /// <returns>可由 Unity 协程驱动的枚举器。</returns>
        IEnumerator RunDownloadFiles()
        {
            for (int index = 0; index < m_Plan.downloadFiles.Count; ++index)
            {
                ResourceFileInfo fileInfo = m_Plan.downloadFiles[index];
                m_Snapshot.currentFileName = fileInfo.name;
                m_Snapshot.currentFileBytes = 0;
                m_Snapshot.error = null;
                m_Snapshot.canRetry = false;
                m_Snapshot.phase = ResourceHotUpdatePhase.DownloadingFiles;
                PublishSnapshot();

                int automaticRetries = 0;
                while (true)
                {
                    m_FileInstallSucceeded = false;
                    m_FileInstallError = null;
                    yield return m_Installer.InstallFile(
                        m_TargetEntry,
                        fileInfo,
                        OnFileProgress,
                        OnFileInstalled);
                    if (m_FileInstallSucceeded)
                    {
                        break;
                    }

                    ResourceHotUpdateError fileError = m_FileInstallError;
                    bool retryableError = IsRetryableFileError(fileError);
                    bool hasRetryBudget = automaticRetries < m_Options.fileRetryCount;
                    bool canAutoRetry = retryableError && hasRetryBudget;
                    if (!canAutoRetry)
                    {
                        Fail(fileError);
                        yield break;
                    }

                    ++automaticRetries;
                    ++m_AutoRetryCount;
                    m_Snapshot.retryCount = m_AutoRetryCount;
                    m_Snapshot.phase = ResourceHotUpdatePhase.WaitingRetry;
                    m_Snapshot.error = fileError;
                    m_Snapshot.currentFileBytes = 0;
                    m_Snapshot.canRetry = false;
                    PublishSnapshot();
                    yield return WaitForRetry();

                    m_Snapshot.phase = ResourceHotUpdatePhase.DownloadingFiles;
                    m_Snapshot.error = null;
                    PublishSnapshot();
                }

                ++m_Snapshot.completedFiles;
                m_Snapshot.completedBytes += fileInfo.fileSize;
                m_Snapshot.currentFileBytes = 0;
                m_Snapshot.error = null;
                m_Snapshot.phase = ResourceHotUpdatePhase.DownloadingFiles;
                PublishSnapshot();
            }
        }

        /// <summary>
        /// 判断单文件错误是否属于事务前可安全重新下载的瞬时或内容校验错误。
        /// </summary>
        /// <param name="error">单文件安装错误。</param>
        /// <returns>允许自动重新下载时返回 <c>true</c>。</returns>
        static bool IsRetryableFileError(ResourceHotUpdateError error)
        {
            ResourceHotUpdateErrorCode code = ResourceHotUpdateErrorCode.None;
            if (error != null)
            {
                code = error.code;
            }

            bool retryable = code == ResourceHotUpdateErrorCode.DownloadFailed ||
                code == ResourceHotUpdateErrorCode.SizeMismatch ||
                code == ResourceHotUpdateErrorCode.Md5Mismatch ||
                code == ResourceHotUpdateErrorCode.InvalidZip;
            return retryable;
        }

        /// <summary>等待配置的自动重试间隔；测试使用零间隔时立即继续。</summary>
        /// <returns>可由 Unity 协程驱动的枚举器。</returns>
        IEnumerator WaitForRetry()
        {
            double delaySeconds = m_Options.retryDelaySeconds;
            double startedAt = m_Clock.realtimeSeconds;
            while (m_Clock.realtimeSeconds - startedAt < delaySeconds)
            {
                yield return null;
            }
        }

        /// <summary>接收入口下载解析回调。</summary>
        /// <param name="success">入口是否解析成功。</param>
        /// <param name="entry">成功时的入口对象。</param>
        /// <param name="error">失败错误。</param>
        void OnEntryDownloaded(
            bool success,
            ResourceVersionEntry entry,
            ResourceHotUpdateError error)
        {
            m_EntryCallbackSucceeded = success;
            m_EntryCallbackValue = entry;
            m_CallbackError = error;
        }

        /// <summary>接收服务端清单下载解析回调。</summary>
        /// <param name="success">清单是否解析成功。</param>
        /// <param name="manifest">成功时的完整清单。</param>
        /// <param name="error">失败错误。</param>
        void OnManifestDownloaded(
            bool success,
            ResourceServerManifest manifest,
            ResourceHotUpdateError error)
        {
            m_ManifestCallbackSucceeded = success;
            m_ManifestCallbackValue = manifest;
            m_CallbackError = error;
        }

        /// <summary>把单文件安装器的细分阶段转换为统一快照阶段。</summary>
        /// <param name="stage">细分的下载、校验或安装阶段。</param>
        /// <param name="currentBytes">当前文件已传输字节。</param>
        /// <param name="expectedBytes">当前文件期望传输字节。</param>
        void OnFileProgress(
            ResourceHotUpdateTransferStage stage,
            long currentBytes,
            long expectedBytes)
        {
            long safeBytes = currentBytes;
            if (expectedBytes >= 0 && safeBytes > expectedBytes)
            {
                safeBytes = expectedBytes;
            }

            m_Snapshot.currentFileBytes = safeBytes;
            m_Snapshot.error = null;
            bool isVerifying = stage == ResourceHotUpdateTransferStage.Verifying;
            bool isInstalling = stage == ResourceHotUpdateTransferStage.Installing;
            if (isInstalling)
            {
                m_Snapshot.phase = ResourceHotUpdatePhase.InstallingFiles;
            }
            else if (isVerifying)
            {
                m_Snapshot.phase = ResourceHotUpdatePhase.VerifyingFiles;
            }
            else
            {
                m_Snapshot.phase = ResourceHotUpdatePhase.DownloadingFiles;
            }

            PublishSnapshot();
        }

        /// <summary>接收单文件安装完成回调。</summary>
        /// <param name="success">文件是否完整安装成功。</param>
        /// <param name="error">失败错误。</param>
        void OnFileInstalled(bool success, ResourceHotUpdateError error)
        {
            m_FileInstallSucceeded = success;
            m_FileInstallError = error;
        }

        /// <summary>使用最近异步步骤错误进入失败终态。</summary>
        void FailWithCurrentError()
        {
            ResourceHotUpdateError error = m_CallbackError;
            if (error == null)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.IoError,
                    "资源热更异步步骤失败但未返回错误");
            }

            Fail(error);
        }

        /// <summary>把编排器推进到允许手动重试的失败终态。</summary>
        /// <param name="error">导致失败的错误。</param>
        void Fail(ResourceHotUpdateError error)
        {
            ResourceHotUpdateError safeError = error;
            if (safeError == null)
            {
                safeError = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.IoError,
                    "资源热更失败但未返回错误对象");
            }

            m_Snapshot.phase = ResourceHotUpdatePhase.Failed;
            m_Snapshot.outcome = ResourceHotUpdateOutcome.None;
            m_Snapshot.error = safeError;
            m_Snapshot.canRetry = true;
            m_Snapshot.currentFileBytes = 0;
            PublishSnapshot();
            m_AttemptFailed = true;
        }

        /// <summary>计算经过时间与平均已验证速度，然后通知全部状态监听者。</summary>
        void PublishSnapshot()
        {
            double elapsedSeconds = m_Clock.realtimeSeconds - m_AttemptStartedAt;
            if (elapsedSeconds < 0d)
            {
                elapsedSeconds = 0d;
            }

            double speed = 0d;
            bool hasElapsed = elapsedSeconds > 0d;
            if (hasElapsed)
            {
                speed = m_Snapshot.completedBytes / elapsedSeconds;
            }

            m_Snapshot.elapsedSeconds = elapsedSeconds;
            m_Snapshot.downloadSpeed = speed;
            m_SnapshotChangedEvent.Invoke(m_Snapshot);
        }

        /// <summary>创建尚未开始时使用的默认快照。</summary>
        /// <param name="packageVersion">包内资源基线版本。</param>
        /// <returns>Idle 状态快照。</returns>
        static ResourceHotUpdateSnapshot CreateInitialSnapshot(int packageVersion)
        {
            ResourceHotUpdateSnapshot snapshot = default(ResourceHotUpdateSnapshot);
            snapshot.phase = ResourceHotUpdatePhase.Idle;
            snapshot.outcome = ResourceHotUpdateOutcome.None;
            snapshot.packageVersion = packageVersion;
            snapshot.activeVersion = packageVersion;
            snapshot.currentFileName = string.Empty;
            return snapshot;
        }

        /// <summary>安全转发最终完成回调。</summary>
        /// <param name="callback">调用方回调。</param>
        /// <param name="success">编排是否成功。</param>
        /// <param name="snapshot">终态快照。</param>
        static void NotifyResult(
            Run<bool, ResourceHotUpdateSnapshot> callback,
            bool success,
            ResourceHotUpdateSnapshot snapshot)
        {
            if (callback != null)
            {
                ERunner.Run(callback, success, snapshot);
            }
        }
    }
}
