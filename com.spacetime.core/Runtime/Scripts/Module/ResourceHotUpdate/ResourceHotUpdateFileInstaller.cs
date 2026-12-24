using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Security;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 执行单文件下载、解压校验、WritingBin 事务安装和外存清单登记。
    /// </summary>
    public sealed class ResourceHotUpdateFileInstaller
    {
        /// <summary>项目注入的运行配置。</summary>
        readonly ResourceHotUpdateOptions m_Options;

        /// <summary>当前外存事务存储。</summary>
        readonly ResourceExternalFileStore m_Store;

        /// <summary>平台文件系统适配器。</summary>
        readonly IResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>HTTP 下载适配器。</summary>
        readonly IResourceHotUpdateDownloader m_Downloader;

        /// <summary>当前进程共享的外存有效清单。</summary>
        readonly ResourceFileList m_ExternalFiles;

        /// <summary>
        /// 创建单文件安装器。
        /// </summary>
        /// <param name="options">项目运行配置。</param>
        /// <param name="store">外存事务存储。</param>
        /// <param name="fileSystem">平台文件系统适配器。</param>
        /// <param name="downloader">HTTP 下载实现。</param>
        /// <param name="externalFiles">当前外存有效清单，安装成功时原地更新。</param>
        public ResourceHotUpdateFileInstaller(
            ResourceHotUpdateOptions options,
            ResourceExternalFileStore store,
            IResourceHotUpdateFileSystem fileSystem,
            IResourceHotUpdateDownloader downloader,
            ResourceFileList externalFiles)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            if (fileSystem == null)
            {
                throw new ArgumentNullException(nameof(fileSystem));
            }

            if (downloader == null)
            {
                throw new ArgumentNullException(nameof(downloader));
            }

            if (externalFiles == null)
            {
                throw new ArgumentNullException(nameof(externalFiles));
            }

            ValidateMatchingResourceRoot(options.resourceRootDirectory, store.rootDirectory);

            m_Options = options;
            m_Store = store;
            m_FileSystem = fileSystem;
            m_Downloader = downloader;
            m_ExternalFiles = externalFiles;
        }

        /// <summary>
        /// 下载并安装一条服务端资源记录；成功时正式文件、外部日志和内存清单均已完成登记。
        /// </summary>
        /// <param name="entry">当前版本入口，用于组合相对资源 URL。</param>
        /// <param name="fileInfo">服务端完整清单中的资源记录。</param>
        /// <param name="callback">完成回调，参数为成功标记和错误对象。</param>
        /// <returns>可由 Unity 协程驱动的枚举器。</returns>
        public IEnumerator InstallFile(
            ResourceVersionEntry entry,
            ResourceFileInfo fileInfo,
            Run<bool, ResourceHotUpdateError> callback)
        {
            IEnumerator iterator = InstallFile(entry, fileInfo, null, callback);
            return iterator;
        }

        /// <summary>
        /// 下载并安装一条服务端资源记录，同时在下载、校验和提交阶段报告进度。
        /// </summary>
        /// <param name="entry">当前版本入口，用于组合相对资源 URL。</param>
        /// <param name="fileInfo">服务端完整清单中的资源记录。</param>
        /// <param name="progress">可选阶段进度回调，参数为阶段、当前字节和期望字节。</param>
        /// <param name="callback">完成回调，参数为成功标记和错误对象。</param>
        /// <returns>可由 Unity 协程驱动的枚举器。</returns>
        public IEnumerator InstallFile(
            ResourceVersionEntry entry,
            ResourceFileInfo fileInfo,
            Run<ResourceHotUpdateTransferStage, long, long> progress,
            Run<bool, ResourceHotUpdateError> callback)
        {
            bool prepared = TryPreparePaths(entry, fileInfo, out InstallPaths paths, out ResourceHotUpdateError error);
            if (!prepared)
            {
                Notify(callback, false, error);
                yield break;
            }

            IResourceHotUpdateDownloadOperation operation = null;
            try
            {
                operation = m_Downloader.Download(paths.url, paths.downloadTempPath, fileInfo.fileSize);
                bool moved = true;
                while (!operation.isDone)
                {
                    moved = operation.MoveNext();
                    long currentBytes = operation.downloadedBytes;
                    NotifyProgress(
                        progress,
                        ResourceHotUpdateTransferStage.Downloading,
                        currentBytes,
                        fileInfo.fileSize);
                    if (!moved)
                    {
                        break;
                    }

                    yield return null;
                }

                bool downloadSucceeded = operation.isSuccess;
                string downloadErrorText = operation.errorMessage;
                long downloadedBytes = operation.downloadedBytes;
                NotifyProgress(
                    progress,
                    ResourceHotUpdateTransferStage.Downloading,
                    downloadedBytes,
                    fileInfo.fileSize);
                DisposeDownloadOperation(operation);
                operation = null;
                if (!downloadSucceeded)
                {
                    CleanupTransferFiles(paths);
                    string detail = string.IsNullOrEmpty(downloadErrorText) ? "资源下载失败" : downloadErrorText;
                    ResourceHotUpdateError downloadError = CreateInstallError(
                        ResourceHotUpdateErrorCode.DownloadFailed,
                        detail);
                    Notify(callback, false, downloadError);
                    yield break;
                }

                NotifyProgress(
                    progress,
                    ResourceHotUpdateTransferStage.Verifying,
                    downloadedBytes,
                    fileInfo.fileSize);
                bool transferValid = ValidateTransferSize(paths.downloadTempPath, fileInfo, downloadedBytes);
                if (!transferValid)
                {
                    CleanupTransferFiles(paths);
                    ResourceHotUpdateError sizeError = CreateInstallError(
                        ResourceHotUpdateErrorCode.SizeMismatch,
                        "资源传输大小与完整清单不一致: " + fileInfo.name);
                    Notify(callback, false, sizeError);
                    yield break;
                }

                bool rawPrepared = TryPrepareRawFile(fileInfo, paths, out string rawTempPath, out error);
                bool md5Valid = false;
                if (rawPrepared)
                {
                    md5Valid = ValidateMd5(rawTempPath, fileInfo);
                }

                if (!rawPrepared || !md5Valid)
                {
                    CleanupTransferFiles(paths);
                    if (!rawPrepared && error == null)
                    {
                        error = CreateInstallError(ResourceHotUpdateErrorCode.InstallFailed, "准备原始资源失败");
                    }
                    else if (rawPrepared)
                    {
                        error = CreateInstallError(
                            ResourceHotUpdateErrorCode.Md5Mismatch,
                            "资源原始内容 MD5 与完整清单不一致: " + fileInfo.name);
                    }

                    Notify(callback, false, error);
                    yield break;
                }

                NotifyProgress(
                    progress,
                    ResourceHotUpdateTransferStage.Installing,
                    downloadedBytes,
                    fileInfo.fileSize);
                bool staged = TryStageForTarget(rawTempPath, fileInfo, paths, out error);
                CleanupTransferFiles(paths);
                if (!staged)
                {
                    TryDeleteTemporaryFile(paths.installTempPath);
                    Notify(callback, false, error);
                    yield break;
                }

                bool committed = TryCommitStagedFile(fileInfo, paths, out error);
                if (!committed)
                {
                    TryDeleteTemporaryFile(paths.installTempPath);
                }

                Notify(callback, committed, error);
                yield break;
            }
            finally
            {
                DisposeDownloadOperation(operation);
            }
        }

        /// <summary>
        /// 按更新计划清理失效外存文件并整理清单。
        /// </summary>
        /// <param name="plan">包含 cleanupFiles 的更新计划。</param>
        /// <param name="error">失败时返回清理错误。</param>
        /// <returns>全部清理成功时返回 <c>true</c>。</returns>
        public bool TryCleanupFiles(ResourceUpdatePlan plan, out ResourceHotUpdateError error)
        {
            error = null;
            if (plan == null)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "清理计划为空引用");
                return false;
            }

            for (int index = 0; index < plan.cleanupFiles.Count; ++index)
            {
                bool deleted = m_Store.TryDeleteExternalFile(
                    m_ExternalFiles,
                    plan.cleanupFiles[index],
                    out error);
                if (!deleted)
                {
                    return false;
                }
            }

            bool saved = m_Store.TrySaveCompacted(m_ExternalFiles, out error);
            return saved;
        }

        /// <summary>
        /// 更新完成后稳定整理外存清单并切换 FileMgr 当前解析策略。
        /// </summary>
        /// <param name="resolvePolicy">当前进程共享的解析策略。</param>
        /// <param name="error">失败时返回 I/O 错误。</param>
        /// <returns>整理成功时返回 <c>true</c>。</returns>
        public bool TryFinalize(
            ResourceHotUpdateResolvePolicy resolvePolicy,
            out ResourceHotUpdateError error)
        {
            error = null;
            if (resolvePolicy == null)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "解析策略为空引用");
                return false;
            }

            bool saved = m_Store.TrySaveCompacted(m_ExternalFiles, out error);
            if (saved)
            {
                resolvePolicy.SetExternalFileList(m_ExternalFiles);
            }

            return saved;
        }

        /// <summary>
        /// 校验入口与资源记录并解析目标、临时和事务暂存路径。
        /// </summary>
        /// <param name="entry">当前入口。</param>
        /// <param name="fileInfo">资源记录。</param>
        /// <param name="paths">成功时返回全部绝对路径。</param>
        /// <param name="error">失败时返回参数或路径错误。</param>
        /// <returns>路径准备完成时返回 <c>true</c>。</returns>
        bool TryPreparePaths(
            ResourceVersionEntry entry,
            ResourceFileInfo fileInfo,
            out InstallPaths paths,
            out ResourceHotUpdateError error)
        {
            paths = default(InstallPaths);
            error = null;
            if (entry == null || fileInfo == null)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    "安装资源前入口或资源记录为空引用");
                return false;
            }

            string url = string.Empty;
            string targetPath = string.Empty;
            string downloadTempPath = string.Empty;
            bool builtUrl = ResourceHotUpdateProtocol.TryBuildFileUrl(
                entry,
                fileInfo,
                out url,
                out error);
            bool resolvedTarget = false;
            if (builtUrl)
            {
                resolvedTarget = m_Store.TryResolveResourcePath(fileInfo.name, out targetPath, out error);
            }

            string relativeDownloadPath = string.Format(
                CultureInfo.InvariantCulture,
                "version_{0}/{1}.download.tmp",
                entry.fileListNo,
                fileInfo.name);
            bool resolvedDownload = false;
            if (resolvedTarget)
            {
                resolvedDownload = TryResolveTempPath(relativeDownloadPath, out downloadTempPath, out error);
            }

            if (!resolvedDownload)
            {
                return false;
            }

            paths = new InstallPaths(
                url,
                targetPath,
                downloadTempPath,
                downloadTempPath + ".extract.tmp",
                targetPath + ResourceProtocolEncoding.INSTALL_TEMP_SUFFIX);
            CleanupTransferFiles(paths);
            TryDeleteTemporaryFile(paths.installTempPath);
            return true;
        }

        /// <summary>将临时目录相对路径限制在项目配置的临时根目录内。</summary>
        /// <param name="relativePath">临时目录内相对路径。</param>
        /// <param name="tempPath">成功时返回绝对路径。</param>
        /// <param name="error">失败时返回路径错误。</param>
        /// <returns>路径安全时返回 <c>true</c>。</returns>
        bool TryResolveTempPath(
            string relativePath,
            out string tempPath,
            out ResourceHotUpdateError error)
        {
            bool resolved = ResourceHotUpdatePath.TryResolveUnderRoot(
                m_Options.tempRootDirectory,
                relativePath,
                out tempPath,
                out error);
            if (!resolved)
            {
                return false;
            }

            bool safe = m_FileSystem.IsPathResolutionSafe(
                m_Options.tempRootDirectory,
                tempPath,
                out string safetyError);
            if (!safe)
            {
                tempPath = null;
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidPath, safetyError);
                return false;
            }

            return true;
        }

        /// <summary>检查下载操作报告的字节数和实际临时文件长度是否都与清单一致。</summary>
        /// <param name="downloadTempPath">下载临时文件路径。</param>
        /// <param name="fileInfo">资源记录。</param>
        /// <param name="downloadedBytes">下载操作报告字节数。</param>
        /// <returns>大小一致时返回 <c>true</c>。</returns>
        bool ValidateTransferSize(string downloadTempPath, ResourceFileInfo fileInfo, long downloadedBytes)
        {
            if (downloadedBytes != fileInfo.fileSize)
            {
                return false;
            }

            try
            {
                bool exists = m_FileSystem.FileExists(downloadTempPath);
                long actualLength = exists ? m_FileSystem.GetFileLength(downloadTempPath) : -1;
                bool valid = exists && actualLength == fileInfo.fileSize;
                return valid;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                return false;
            }
        }

        /// <summary>普通对象直接使用下载文件，压缩对象按唯一成员解压到临时原始文件。</summary>
        /// <param name="fileInfo">资源记录。</param>
        /// <param name="paths">安装路径集合。</param>
        /// <param name="rawTempPath">成功时返回待校验原始文件路径。</param>
        /// <param name="error">失败时返回解压错误。</param>
        /// <returns>原始文件可校验时返回 <c>true</c>。</returns>
        bool TryPrepareRawFile(
            ResourceFileInfo fileInfo,
            InstallPaths paths,
            out string rawTempPath,
            out ResourceHotUpdateError error)
        {
            rawTempPath = paths.downloadTempPath;
            error = null;
            if (!fileInfo.isCompressed)
            {
                return true;
            }

            bool extracted = ResourceHotUpdateZipFile.TryExtractSingleMemberToFile(
                m_FileSystem,
                paths.downloadTempPath,
                fileInfo.name,
                m_Options.maxExtractedFileBytes,
                paths.extractTempPath,
                out error);
            if (extracted)
            {
                rawTempPath = paths.extractTempPath;
            }

            return extracted;
        }

        /// <summary>计算原始临时文件 MD5 并与清单比较。</summary>
        /// <param name="rawTempPath">原始临时文件路径。</param>
        /// <param name="fileInfo">资源记录。</param>
        /// <returns>MD5 相同时返回 <c>true</c>。</returns>
        bool ValidateMd5(string rawTempPath, ResourceFileInfo fileInfo)
        {
            try
            {
                string actualMd5 = m_FileSystem.ComputeMd5(rawTempPath);
                bool matches = string.Equals(actualMd5, fileInfo.fileMd5, StringComparison.Ordinal);
                return matches;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                return false;
            }
        }

        /// <summary>把已校验原始文件复制到目标同目录暂存，并再次校验复制结果。</summary>
        /// <param name="rawTempPath">原始临时文件。</param>
        /// <param name="fileInfo">资源记录。</param>
        /// <param name="paths">安装路径集合。</param>
        /// <param name="error">失败时返回安装错误。</param>
        /// <returns>目标目录暂存文件可用于原子替换时返回 <c>true</c>。</returns>
        bool TryStageForTarget(
            string rawTempPath,
            ResourceFileInfo fileInfo,
            InstallPaths paths,
            out ResourceHotUpdateError error)
        {
            error = null;
            try
            {
                string parentDirectory = Path.GetDirectoryName(paths.targetPath);
                if (!string.IsNullOrEmpty(parentDirectory))
                {
                    m_FileSystem.CreateDirectory(parentDirectory);
                }

                m_FileSystem.CopyFile(rawTempPath, paths.installTempPath);
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                error = CreateInstallError(ResourceHotUpdateErrorCode.InstallFailed, "复制资源到目标暂存失败");
                return false;
            }

            bool copiedMd5Valid = ValidateMd5(paths.installTempPath, fileInfo);
            if (!copiedMd5Valid)
            {
                TryDeleteTemporaryFile(paths.installTempPath);
                error = CreateInstallError(ResourceHotUpdateErrorCode.InstallFailed, "目标暂存复制内容校验失败");
                return false;
            }

            return true;
        }

        /// <summary>按 WritingBin、原子替换、追加日志、清除标记的顺序提交单文件。</summary>
        /// <param name="fileInfo">资源记录。</param>
        /// <param name="paths">安装路径集合。</param>
        /// <param name="error">失败时返回事务错误。</param>
        /// <returns>整个单文件事务完成时返回 <c>true</c>。</returns>
        bool TryCommitStagedFile(
            ResourceFileInfo fileInfo,
            InstallPaths paths,
            out ResourceHotUpdateError error)
        {
            bool markerWritten = m_Store.TryBeginWrite(fileInfo, out error);
            if (!markerWritten)
            {
                return false;
            }

            bool replaced = TryReplaceTarget(paths.installTempPath, paths.targetPath, out error);
            if (!replaced)
            {
                ResourceHotUpdateError cancelError;
                bool cancelled = m_Store.TryCancelWrite(fileInfo.name, out cancelError);
                if (!cancelled && cancelError != null)
                {
                    error = cancelError;
                }

                return false;
            }

            bool appended = m_Store.TryAppendRecord(m_ExternalFiles, fileInfo, out error);
            if (!appended)
            {
                bool recoveredAppend = TryRecoverCommittedFile(out error);
                return recoveredAppend;
            }

            bool completed = m_Store.TryCompleteWrite(fileInfo.name, out error);
            if (!completed)
            {
                bool recoveredComplete = TryRecoverCommittedFile(out error);
                return recoveredComplete;
            }

            return true;
        }

        /// <summary>
        /// 正式文件已替换但日志或标记收尾失败时，立即按待完成标记恢复并确认结果。
        /// </summary>
        /// <param name="error">恢复失败时返回明确错误。</param>
        /// <returns>目标文件与外部记录均确认完成时返回 <c>true</c>。</returns>
        bool TryRecoverCommittedFile(out ResourceHotUpdateError error)
        {
            bool hasRecovery = false;
            bool recovered = m_Store.TryRecoverPending(m_ExternalFiles, out hasRecovery, out error);
            bool completed = recovered && hasRecovery;
            if (!completed && error == null)
            {
                error = CreateInstallError(
                    ResourceHotUpdateErrorCode.InstallFailed,
                    "事务收尾失败且未找到可恢复的 WritingBin.txt");
            }

            return completed;
        }

        /// <summary>执行目标目录内原子替换并映射文件系统错误。</summary>
        /// <param name="sourcePath">目标目录暂存文件。</param>
        /// <param name="targetPath">正式资源路径。</param>
        /// <param name="error">失败时返回安装错误。</param>
        /// <returns>替换成功时返回 <c>true</c>。</returns>
        bool TryReplaceTarget(string sourcePath, string targetPath, out ResourceHotUpdateError error)
        {
            error = null;
            try
            {
                m_FileSystem.ReplaceFile(sourcePath, targetPath);
                return true;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                error = CreateInstallError(ResourceHotUpdateErrorCode.InstallFailed, "原子替换正式资源失败");
                return false;
            }
        }

        /// <summary>清理临时目录中的下载与解压文件，不触碰目标目录暂存。</summary>
        /// <param name="paths">安装路径集合。</param>
        void CleanupTransferFiles(InstallPaths paths)
        {
            if (!string.IsNullOrEmpty(paths.downloadTempPath))
            {
                TryDeleteTemporaryFile(paths.downloadTempPath);
            }

            if (!string.IsNullOrEmpty(paths.extractTempPath))
            {
                TryDeleteTemporaryFile(paths.extractTempPath);
            }
        }

        /// <summary>尽力清理下载、解压或目标暂存文件。</summary>
        /// <param name="path">临时文件绝对路径。</param>
        void TryDeleteTemporaryFile(string path)
        {
            try
            {
                bool exists = m_FileSystem.FileExists(path);
                if (exists)
                {
                    m_FileSystem.DeleteFile(path);
                }
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                // 临时路径不在外存清单中，不会被 FileMgr 当作资源；保留原始错误。
            }
        }

        /// <summary>
        /// 校验项目配置的正式资源根与外存事务存储绑定根指向同一目录。
        /// </summary>
        /// <param name="configuredRootDirectory">项目选项中的资源根。</param>
        /// <param name="storeRootDirectory">外存存储已规范化的资源根。</param>
        static void ValidateMatchingResourceRoot(
            string configuredRootDirectory,
            string storeRootDirectory)
        {
            string configuredRoot = Path.GetFullPath(configuredRootDirectory).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            string boundRoot = storeRootDirectory.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            StringComparison comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            bool matches = string.Equals(configuredRoot, boundRoot, comparison);
            if (!matches)
            {
                throw new ArgumentException(
                    "options.resourceRootDirectory 必须与 store.rootDirectory 指向同一目录",
                    nameof(configuredRootDirectory));
            }
        }

        /// <summary>创建安装错误对象。</summary>
        /// <param name="code">错误分类。</param>
        /// <param name="message">说明文本。</param>
        /// <returns>安装错误。</returns>
        static ResourceHotUpdateError CreateInstallError(
            ResourceHotUpdateErrorCode code,
            string message)
        {
            ResourceHotUpdateError error = new ResourceHotUpdateError(code, message);
            return error;
        }

        /// <summary>转发安装结果回调。</summary>
        /// <param name="callback">调用方回调。</param>
        /// <param name="success">是否成功。</param>
        /// <param name="error">错误对象。</param>
        static void Notify(
            Run<bool, ResourceHotUpdateError> callback,
            bool success,
            ResourceHotUpdateError error)
        {
            if (callback != null)
            {
                ERunner.Run(callback, success, error);
            }
        }

        /// <summary>转发当前资源文件的细分进度回调。</summary>
        /// <param name="callback">调用方进度回调。</param>
        /// <param name="stage">当前下载、校验或安装阶段。</param>
        /// <param name="currentBytes">当前已完成传输字节。</param>
        /// <param name="expectedBytes">协议声明的传输字节。</param>
        static void NotifyProgress(
            Run<ResourceHotUpdateTransferStage, long, long> callback,
            ResourceHotUpdateTransferStage stage,
            long currentBytes,
            long expectedBytes)
        {
            if (callback != null)
            {
                ERunner.Run(callback, stage, currentBytes, expectedBytes);
            }
        }

        /// <summary>释放下载操作，避免清理异常覆盖已经确定的安装结果。</summary>
        /// <param name="operation">待释放操作，可为空。</param>
        static void DisposeDownloadOperation(IResourceHotUpdateDownloadOperation operation)
        {
            if (operation == null)
            {
                return;
            }

            try
            {
                operation.Dispose();
            }
            catch (Exception)
            {
                // 标准实现已经吞掉释放异常；异常扩展实现也不能破坏热更回调约定。
            }
        }

        /// <summary>判断异常是否属于应转成安装错误的文件系统失败。</summary>
        /// <param name="exception">捕获到的异常。</param>
        /// <returns>属于 I/O、权限或路径失败时返回 <c>true</c>。</returns>
        static bool IsFileSystemException(Exception exception)
        {
            bool isFileSystemFailure = exception is IOException || exception is UnauthorizedAccessException ||
                exception is ArgumentException || exception is NotSupportedException ||
                exception is SecurityException;
            return isFileSystemFailure;
        }

        /// <summary>单文件安装所需的完整绝对路径集合，仅作为内部数据载体。</summary>
        struct InstallPaths
        {
            /// <summary>资源完整下载地址。</summary>
            internal readonly string url;

            /// <summary>正式资源绝对路径。</summary>
            internal readonly string targetPath;

            /// <summary>临时根内的下载文件路径。</summary>
            internal readonly string downloadTempPath;

            /// <summary>临时根内的解压文件路径。</summary>
            internal readonly string extractTempPath;

            /// <summary>目标目录内的原子替换暂存路径。</summary>
            internal readonly string installTempPath;

            /// <summary>保存本次安装的全部路径。</summary>
            /// <param name="url">资源完整下载地址。</param>
            /// <param name="targetPath">正式资源路径。</param>
            /// <param name="downloadTempPath">下载临时路径。</param>
            /// <param name="extractTempPath">解压临时路径。</param>
            /// <param name="installTempPath">目标目录暂存路径。</param>
            internal InstallPaths(
                string url,
                string targetPath,
                string downloadTempPath,
                string extractTempPath,
                string installTempPath)
            {
                this.url = url;
                this.targetPath = targetPath;
                this.downloadTempPath = downloadTempPath;
                this.extractTempPath = extractTempPath;
                this.installTempPath = installTempPath;
            }
        }
    }
}
