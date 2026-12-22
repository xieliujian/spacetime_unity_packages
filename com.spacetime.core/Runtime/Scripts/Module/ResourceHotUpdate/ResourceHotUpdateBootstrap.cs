using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Security;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 从项目配置的入口地址下载并严格解析 VersionEntry 和服务端完整清单。
    /// </summary>
    public sealed class ResourceHotUpdateBootstrap
    {
        /// <summary>入口 JSON 允许的最大字节数。</summary>
        const long k_MaxEntryBytes = 64L * 1024L;

        /// <summary>清单 ZIP 允许的最大字节数。</summary>
        const long k_MaxManifestZipBytes = 64L * 1024L * 1024L;

        /// <summary>项目注入的运行配置。</summary>
        readonly ResourceHotUpdateOptions m_Options;

        /// <summary>可替换的 HTTP 下载适配器。</summary>
        readonly IResourceHotUpdateDownloader m_Downloader;

        /// <summary>临时文件系统适配器。</summary>
        readonly IResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>入口候选开始探测时的序号、总数和本地类型通知。</summary>
        readonly Run<int, int, bool> m_EntryProbeObserver;

        /// <summary>
        /// 创建入口与清单下载器。
        /// </summary>
        /// <param name="options">项目配置。</param>
        /// <param name="downloader">HTTP 下载实现。</param>
        /// <param name="fileSystem">临时文件读写实现。</param>
        /// <param name="entryProbeObserver">可选入口探测状态通知。</param>
        public ResourceHotUpdateBootstrap(
            ResourceHotUpdateOptions options,
            IResourceHotUpdateDownloader downloader,
            IResourceHotUpdateFileSystem fileSystem,
            Run<int, int, bool> entryProbeObserver = null)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (downloader == null)
            {
                throw new ArgumentNullException(nameof(downloader));
            }

            if (fileSystem == null)
            {
                throw new ArgumentNullException(nameof(fileSystem));
            }

            m_Options = options;
            m_Downloader = downloader;
            m_FileSystem = fileSystem;
            m_EntryProbeObserver = entryProbeObserver;
        }

        /// <summary>
        /// 下载入口 JSON，成功后回调强类型入口对象。
        /// </summary>
        /// <param name="callback">完成回调，参数为成功标记、入口对象和错误。</param>
        /// <returns>可由 Unity 协程驱动的枚举器。</returns>
        public IEnumerator DownloadEntry(
            Run<bool, ResourceVersionEntry, ResourceHotUpdateError> callback)
        {
            const string k_EntryTempName = "entry.json.tmp";
            bool resolved = TryResolveTempPath(k_EntryTempName, out string tempPath, out ResourceHotUpdateError error);
            if (!resolved)
            {
                NotifyEntry(callback, false, null, error);
                yield break;
            }

            ResourceHotUpdateError lastError = null;
            string[] entryUrls = m_Options.entryUrls;
            IResourceHotUpdateEntryProbeDownloader probeDownloader =
                m_Downloader as IResourceHotUpdateEntryProbeDownloader;
            for (int index = 0; index < entryUrls.Length; index++)
            {
                if (m_EntryProbeObserver != null)
                {
                    bool isLocalEntry = entryUrls[index].StartsWith(
                        "http://",
                        StringComparison.OrdinalIgnoreCase);
                    m_EntryProbeObserver(index + 1, entryUrls.Length, isLocalEntry);
                }

                IResourceHotUpdateDownloadOperation operation;
                if (probeDownloader != null)
                {
                    operation = probeDownloader.DownloadEntry(
                        entryUrls[index],
                        tempPath,
                        k_MaxEntryBytes);
                }
                else
                {
                    operation = m_Downloader.Download(
                        entryUrls[index],
                        tempPath,
                        k_MaxEntryBytes);
                }
                yield return operation;
                bool succeeded = operation.isSuccess;
                string operationError = operation.errorMessage;
                operation.Dispose();
                if (!succeeded)
                {
                    lastError = CreateDownloadError("入口下载失败", operationError);
                    TryDeleteTemp(tempPath);
                    continue;
                }

                byte[] entryBytes = null;
                bool read = TryReadTempBytes(tempPath, k_MaxEntryBytes, out entryBytes, out ResourceHotUpdateError readError);
                TryDeleteTemp(tempPath);
                if (!read)
                {
                    lastError = readError;
                    continue;
                }

                bool parsed = ResourceHotUpdateProtocol.TryParseVersionEntry(
                    entryBytes,
                    out ResourceVersionEntry entry,
                    out ResourceHotUpdateError parseError);
                if (parsed)
                {
                    NotifyEntry(callback, true, entry, null);
                    yield break;
                }

                lastError = parseError;
            }

            if (lastError == null)
            {
                lastError = CreateDownloadError("入口下载失败", "没有可用入口");
            }

            NotifyEntry(callback, false, null, lastError);
        }

        /// <summary>
        /// 根据入口 FileListNo 下载并解析当前版本 file_list.txt.zip。
        /// </summary>
        /// <param name="entry">已解析的版本入口。</param>
        /// <param name="callback">完成回调，参数为成功标记、完整清单和错误。</param>
        /// <returns>可由 Unity 协程驱动的枚举器。</returns>
        public IEnumerator DownloadManifest(
            ResourceVersionEntry entry,
            Run<bool, ResourceServerManifest, ResourceHotUpdateError> callback)
        {
            if (entry == null)
            {
                ResourceHotUpdateError argumentError = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    "下载清单前 VersionEntry 为空引用");
                NotifyManifest(callback, false, null, argumentError);
                yield break;
            }

            string relativeTempPath = string.Format(
                CultureInfo.InvariantCulture,
                "version_{0}/file_list.txt.zip.tmp",
                entry.fileListNo);
            bool resolved = TryResolveTempPath(relativeTempPath, out string tempPath, out ResourceHotUpdateError error);
            if (!resolved)
            {
                NotifyManifest(callback, false, null, error);
                yield break;
            }

            string baseUrl = entry.fileListBaseUrl.TrimEnd('/');
            string manifestUrl = string.Format(
                CultureInfo.InvariantCulture,
                "{0}/version_{1}/file_list.txt.zip",
                baseUrl,
                entry.fileListNo);
            IResourceHotUpdateDownloadOperation operation = m_Downloader.Download(
                manifestUrl,
                tempPath,
                k_MaxManifestZipBytes);
            yield return operation;
            bool succeeded = operation.isSuccess;
            string operationError = operation.errorMessage;
            operation.Dispose();
            if (!succeeded)
            {
                ResourceHotUpdateError downloadError = CreateDownloadError("服务端清单下载失败", operationError);
                TryDeleteTemp(tempPath);
                NotifyManifest(callback, false, null, downloadError);
                yield break;
            }

            byte[] zipBytes = null;
            bool read = TryReadTempBytes(tempPath, k_MaxManifestZipBytes, out zipBytes, out error);
            TryDeleteTemp(tempPath);
            if (!read)
            {
                NotifyManifest(callback, false, null, error);
                yield break;
            }

            bool parsed = ResourceHotUpdateProtocol.TryParseManifestZip(
                zipBytes,
                entry.fileListNo,
                out ResourceServerManifest manifest,
                out error);
            NotifyManifest(callback, parsed, manifest, error);
        }

        /// <summary>
        /// 将固定临时相对路径限制在配置的临时根目录内。
        /// </summary>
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

            bool physicallySafe = m_FileSystem.IsPathResolutionSafe(
                m_Options.tempRootDirectory,
                tempPath,
                out string safetyError);
            if (!physicallySafe)
            {
                tempPath = null;
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidPath, safetyError);
                return false;
            }

            return true;
        }

        /// <summary>
        /// 读取下载完成的临时文件并检查实际字节数上限。
        /// </summary>
        /// <param name="tempPath">临时文件绝对路径。</param>
        /// <param name="maxBytes">最大允许字节数。</param>
        /// <param name="data">成功时返回完整字节。</param>
        /// <param name="error">失败时返回 I/O 错误。</param>
        /// <returns>读取成功时返回 <c>true</c>。</returns>
        bool TryReadTempBytes(
            string tempPath,
            long maxBytes,
            out byte[] data,
            out ResourceHotUpdateError error)
        {
            data = null;
            error = null;
            try
            {
                bool exists = m_FileSystem.FileExists(tempPath);
                if (!exists)
                {
                    error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.FileMissing, "下载临时文件不存在");
                    return false;
                }

                long length = m_FileSystem.GetFileLength(tempPath);
                if (length < 0 || length > maxBytes)
                {
                    error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.SizeMismatch, "下载临时文件超过大小上限");
                    return false;
                }

                byte[] bytes = m_FileSystem.ReadAllBytes(tempPath);
                data = bytes;
                return true;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.IoError, "读取下载临时文件失败");
                return false;
            }
        }

        /// <summary>尽力删除不再需要的临时文件。</summary>
        /// <param name="tempPath">临时文件绝对路径。</param>
        void TryDeleteTemp(string tempPath)
        {
            try
            {
                bool exists = m_FileSystem.FileExists(tempPath);
                if (exists)
                {
                    m_FileSystem.DeleteFile(tempPath);
                }
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                // 临时文件不参与资源解析，下次同路径下载会覆盖。
            }
        }

        /// <summary>将入口下载结果安全转发给调用方。</summary>
        /// <param name="callback">完成回调。</param>
        /// <param name="success">是否成功。</param>
        /// <param name="entry">解析后的入口。</param>
        /// <param name="error">失败错误。</param>
        static void NotifyEntry(
            Run<bool, ResourceVersionEntry, ResourceHotUpdateError> callback,
            bool success,
            ResourceVersionEntry entry,
            ResourceHotUpdateError error)
        {
            if (callback != null)
            {
                ERunner.Run(callback, success, entry, error);
            }
        }

        /// <summary>将清单下载结果安全转发给调用方。</summary>
        /// <param name="callback">完成回调。</param>
        /// <param name="success">是否成功。</param>
        /// <param name="manifest">解析后的清单。</param>
        /// <param name="error">失败错误。</param>
        static void NotifyManifest(
            Run<bool, ResourceServerManifest, ResourceHotUpdateError> callback,
            bool success,
            ResourceServerManifest manifest,
            ResourceHotUpdateError error)
        {
            if (callback != null)
            {
                ERunner.Run(callback, success, manifest, error);
            }
        }

        /// <summary>构造包含下载器说明的稳定错误。</summary>
        /// <param name="prefix">操作名称。</param>
        /// <param name="detail">下载器错误说明。</param>
        /// <returns>下载失败错误。</returns>
        static ResourceHotUpdateError CreateDownloadError(string prefix, string detail)
        {
            string message = string.IsNullOrEmpty(detail)
                ? prefix
                : string.Format(CultureInfo.InvariantCulture, "{0}: {1}", prefix, detail);
            ResourceHotUpdateError error = new ResourceHotUpdateError(
                ResourceHotUpdateErrorCode.DownloadFailed,
                message);
            return error;
        }

        /// <summary>判断异常是否属于应转成错误对象的文件系统失败。</summary>
        /// <param name="exception">捕获到的异常。</param>
        /// <returns>属于 I/O、权限或路径失败时返回 <c>true</c>。</returns>
        static bool IsFileSystemException(Exception exception)
        {
            bool isFileSystemFailure = exception is IOException || exception is UnauthorizedAccessException ||
                exception is ArgumentException || exception is NotSupportedException ||
                exception is SecurityException;
            return isFileSystemFailure;
        }
    }
}
