using System;
using System.IO;
using System.Security;
using System.Text;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 管理 external_file_list.txt、单文件待完成标记和资源正式路径的事务型外存存储。
    /// </summary>
    public sealed class ResourceExternalFileStore : IResourceExternalFileValidator
    {
        /// <summary>元数据文件允许的最大字节数。</summary>
        const int k_MaxMetadataBytes = 64 * 1024 * 1024;

        /// <summary>单条待完成标记允许的最大字节数。</summary>
        const int k_MaxPendingBytes = 8 * 1024;

        /// <summary>生效版本状态文件允许的最大字节数。</summary>
        const int k_MaxActiveVersionBytes = 32;

        /// <summary>规范化后的资源根目录。</summary>
        readonly string m_RootDirectory;

        /// <summary>平台文件系统适配器。</summary>
        readonly IResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>当前外存资源根目录绝对路径。</summary>
        public string rootDirectory
        {
            get { return m_RootDirectory; }
        }

        /// <summary>
        /// 创建绑定根目录和文件系统的外存存储。
        /// </summary>
        /// <param name="rootDirectory">资源持久化根目录。</param>
        /// <param name="fileSystem">平台文件系统适配器。</param>
        public ResourceExternalFileStore(
            string rootDirectory,
            IResourceHotUpdateFileSystem fileSystem)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
            {
                throw new ArgumentException("rootDirectory 不能为空", nameof(rootDirectory));
            }

            if (fileSystem == null)
            {
                throw new ArgumentNullException(nameof(fileSystem));
            }

            string fullRoot = Path.GetFullPath(rootDirectory);
            m_RootDirectory = fullRoot;
            m_FileSystem = fileSystem;
        }

        /// <summary>
        /// 加载外存清单；文件不存在时返回空集合。
        /// </summary>
        /// <param name="externalList">成功时返回外存记录集合。</param>
        /// <param name="error">失败时返回协议或 I/O 错误。</param>
        /// <returns>加载或空集合初始化成功时返回 <c>true</c>。</returns>
        public bool TryLoad(out ResourceFileList externalList, out ResourceHotUpdateError error)
        {
            externalList = null;
            error = null;
            bool resolved = TryResolveSafePath(
                ResourceProtocolEncoding.EXTERNAL_LIST_FILE_NAME,
                false,
                out string listPath,
                out error);
            if (!resolved)
            {
                return false;
            }

            try
            {
                bool exists = m_FileSystem.FileExists(listPath);
                if (!exists)
                {
                    externalList = new ResourceFileList();
                    return true;
                }

                long length = m_FileSystem.GetFileLength(listPath);
                if (length > k_MaxMetadataBytes)
                {
                    error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.IoError, "外存清单超过大小上限");
                    return false;
                }

                byte[] data = m_FileSystem.ReadAllBytes(listPath);
                bool parsed = ResourceHotUpdateProtocol.TryParseExternalFileList(data, out externalList, out error);
                return parsed;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                error = CreateIoError("读取外存清单失败");
                return false;
            }
        }

        /// <summary>
        /// 读取上次成功持久化的生效版本，返回本次启动可用的当前版本。
        /// 仅在状态文件合法、外存清单存在且持久化版本不低于当前安装包基线时采用；
        /// 其余缺失、损坏或旧状态均回落到安装包基线，不阻止启动更新流程。
        /// </summary>
        /// <param name="packageVersion">当前安装包内置资源基线版本。</param>
        /// <returns>可展示且可用于本次启动的当前生效资源版本。</returns>
        public int ResolveInitialActiveVersion(int packageVersion)
        {
            int baseline = packageVersion > 0 ? packageVersion : 0;
            if (baseline <= 0)
            {
                return baseline;
            }

            bool resolvedState = TryResolveSafePath(
                ResourceProtocolEncoding.ACTIVE_VERSION_FILE_NAME,
                false,
                out string statePath,
                out _);
            bool resolvedExternal = TryResolveSafePath(
                ResourceProtocolEncoding.EXTERNAL_LIST_FILE_NAME,
                false,
                out string externalPath,
                out _);
            if (!resolvedState || !resolvedExternal)
            {
                return baseline;
            }

            try
            {
                bool hasExternal = m_FileSystem.FileExists(externalPath);
                bool hasState = m_FileSystem.FileExists(statePath);
                if (!hasExternal || !hasState)
                {
                    return baseline;
                }

                long length = m_FileSystem.GetFileLength(statePath);
                if (length <= 0 || length > k_MaxActiveVersionBytes)
                {
                    return baseline;
                }

                byte[] data = m_FileSystem.ReadAllBytes(statePath);
                long parsed = 0;
                int digitCount = 0;
                int index = 0;
                while (index < data.Length && data[index] >= (byte)'0' && data[index] <= (byte)'9')
                {
                    parsed = parsed * 10L + (data[index] - (byte)'0');
                    if (parsed > int.MaxValue)
                    {
                        return baseline;
                    }

                    ++digitCount;
                    ++index;
                }

                if (digitCount == 0 || parsed < baseline)
                {
                    return baseline;
                }

                while (index < data.Length)
                {
                    bool isLineEnd = data[index] == (byte)'\n' || data[index] == (byte)'\r';
                    if (!isLineEnd)
                    {
                        return baseline;
                    }

                    ++index;
                }

                int activeVersion = (int)parsed;
                return activeVersion;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                return baseline;
            }
        }

        /// <summary>在资源成功整理后原子保存当前生效版本号。</summary>
        /// <param name="activeVersion">已完成安装并对外生效的正资源版本。</param>
        /// <param name="error">失败时返回 I/O 错误。</param>
        /// <returns>状态文件原子替换成功时返回 <c>true</c>。</returns>
        public bool TrySaveActiveVersion(int activeVersion, out ResourceHotUpdateError error)
        {
            error = null;
            if (activeVersion <= 0)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    "生效资源版本必须大于 0");
                return false;
            }

            string content = activeVersion.ToString() + "\n";
            byte[] data = Encoding.ASCII.GetBytes(content);
            return TryWriteMetadataAtomically(
                ResourceProtocolEncoding.ACTIVE_VERSION_FILE_NAME,
                data,
                out error);
        }

        /// <summary>
        /// 恢复上次单文件替换遗留的待完成标记，验证成功则补写记录，否则删除残留并回退。
        /// </summary>
        /// <param name="externalList">当前已加载的外存记录集合，原地更新。</param>
        /// <param name="hasRecovery">存在并处理待完成标记时返回 <c>true</c>。</param>
        /// <param name="error">失败时返回协议或 I/O 错误。</param>
        /// <returns>没有待恢复项或恢复成功时返回 <c>true</c>。</returns>
        public bool TryRecoverPending(
            ResourceFileList externalList,
            out bool hasRecovery,
            out ResourceHotUpdateError error)
        {
            hasRecovery = false;
            error = null;
            if (externalList == null)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "外存记录集合为空引用");
                return false;
            }

            bool hasPending = TryReadPending(out ResourceFileInfo pendingFile, out error);
            if (!hasPending)
            {
                return error == null;
            }

            hasRecovery = true;
            bool resolvedTarget = TryResolveResourcePath(pendingFile.name, out string targetPath, out error);
            if (!resolvedTarget)
            {
                return false;
            }

            bool targetExists = false;
            bool targetValid = false;
            try
            {
                targetExists = m_FileSystem.FileExists(targetPath);
                if (targetExists)
                {
                    string actualMd5 = m_FileSystem.ComputeMd5(targetPath);
                    targetValid = string.Equals(actualMd5, pendingFile.fileMd5, StringComparison.Ordinal);
                }
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                error = CreateIoError("恢复待完成文件时校验失败");
                return false;
            }

            if (targetValid)
            {
                externalList.Upsert(pendingFile);
            }
            else
            {
                try
                {
                    if (targetExists)
                    {
                        m_FileSystem.DeleteFile(targetPath);
                    }
                }
                catch (Exception exception) when (IsFileSystemException(exception))
                {
                    error = CreateIoError("删除未确认的外存文件失败");
                    return false;
                }

                externalList.Remove(pendingFile.name);
            }

            bool saved = TrySaveCompacted(externalList, out error);
            if (!saved)
            {
                return false;
            }

            return TryDeletePending(out error);
        }

        /// <summary>
        /// 写入待完成标记；替换正式文件前必须成功调用。
        /// </summary>
        /// <param name="fileInfo">即将安装的资源记录。</param>
        /// <param name="error">失败时返回协议或 I/O 错误。</param>
        /// <returns>标记写入并刷新成功时返回 <c>true</c>。</returns>
        public bool TryBeginWrite(ResourceFileInfo fileInfo, out ResourceHotUpdateError error)
        {
            bool hasPending = TryReadPending(out _, out error);
            if (error != null)
            {
                return false;
            }

            if (hasPending)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InstallFailed,
                    "开始新事务前必须先恢复现有 WritingBin.txt");
                return false;
            }

            bool encoded = TryEncodeRecord(fileInfo, out byte[] recordBytes, out error);
            if (!encoded)
            {
                return false;
            }

            string pendingFileName = ResourceProtocolEncoding.PENDING_FILE_NAME;
            bool written = TryWriteMetadataAtomically(pendingFileName, recordBytes, out error);
            return written;
        }

        /// <summary>
        /// 在正式文件尚未替换时取消与当前记录匹配的待完成标记，允许安全重试。
        /// </summary>
        /// <param name="fileName">尚未替换成功的逻辑路径。</param>
        /// <param name="error">失败时返回协议或 I/O 错误。</param>
        /// <returns>标记已删除时返回 <c>true</c>。</returns>
        public bool TryCancelWrite(string fileName, out ResourceHotUpdateError error)
        {
            error = null;
            bool hasPending = TryReadPending(out ResourceFileInfo pendingFile, out error);
            if (!hasPending)
            {
                if (error == null)
                {
                    error = new ResourceHotUpdateError(
                        ResourceHotUpdateErrorCode.FileMissing,
                        "取消写入前缺少 WritingBin.txt 待完成标记");
                }

                return false;
            }

            bool matches = string.Equals(pendingFile.name, fileName, StringComparison.Ordinal);
            if (!matches)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    "取消文件名与待完成标记不一致");
                return false;
            }

            bool deleted = TryDeletePending(out error);
            return deleted;
        }

        /// <summary>
        /// 追加一条已完成文件记录并刷新日志，同时更新内存集合。
        /// </summary>
        /// <param name="externalList">当前外存记录集合。</param>
        /// <param name="fileInfo">已校验并正式替换成功的资源记录。</param>
        /// <param name="error">失败时返回协议或 I/O 错误。</param>
        /// <returns>追加成功时返回 <c>true</c>。</returns>
        public bool TryAppendRecord(
            ResourceFileList externalList,
            ResourceFileInfo fileInfo,
            out ResourceHotUpdateError error)
        {
            error = null;
            if (externalList == null)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "外存记录集合为空引用");
                return false;
            }

            bool encoded = TryEncodeRecord(fileInfo, out byte[] recordBytes, out error);
            if (!encoded)
            {
                return false;
            }

            bool resolved = TryResolveSafePath(
                ResourceProtocolEncoding.EXTERNAL_LIST_FILE_NAME,
                false,
                out string listPath,
                out error);
            if (!resolved)
            {
                return false;
            }

            try
            {
                m_FileSystem.CreateDirectory(m_RootDirectory);
                m_FileSystem.AppendAllBytes(listPath, recordBytes);
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                error = CreateIoError("追加外存清单失败");
                return false;
            }

            externalList.Upsert(fileInfo);
            return true;
        }

        /// <summary>
        /// 校验待完成标记与完成文件名一致后清除标记。
        /// </summary>
        /// <param name="fileName">刚刚写入外存清单的逻辑路径。</param>
        /// <param name="error">失败时返回协议或 I/O 错误。</param>
        /// <returns>标记清除成功时返回 <c>true</c>。</returns>
        public bool TryCompleteWrite(string fileName, out ResourceHotUpdateError error)
        {
            error = null;
            bool hasPending = TryReadPending(out ResourceFileInfo pendingFile, out error);
            if (!hasPending)
            {
                if (error == null)
                {
                    error = new ResourceHotUpdateError(
                        ResourceHotUpdateErrorCode.FileMissing,
                        "完成写入前缺少 WritingBin.txt 待完成标记");
                }

                return false;
            }

            bool matches = string.Equals(pendingFile.name, fileName, StringComparison.Ordinal);
            if (!matches)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "完成文件名与待完成标记不一致");
                return false;
            }

            return TryDeletePending(out error);
        }

        /// <summary>
        /// 按逻辑路径排序并去重后，通过临时文件和替换操作稳定整理外存清单。
        /// </summary>
        /// <param name="externalList">当前外存记录集合。</param>
        /// <param name="error">失败时返回协议或 I/O 错误。</param>
        /// <returns>稳定清单替换成功时返回 <c>true</c>。</returns>
        public bool TrySaveCompacted(ResourceFileList externalList, out ResourceHotUpdateError error)
        {
            bool serialized = ResourceHotUpdateProtocol.TrySerializeFileList(
                externalList,
                true,
                out byte[] data,
                out error);
            if (!serialized)
            {
                return false;
            }

            string externalListFileName = ResourceProtocolEncoding.EXTERNAL_LIST_FILE_NAME;
            bool written = TryWriteMetadataAtomically(externalListFileName, data, out error);
            return written;
        }

        /// <summary>
        /// 删除正式外存文件、移除记录并稳定写回清单。
        /// </summary>
        /// <param name="externalList">当前外存记录集合，原地更新。</param>
        /// <param name="fileName">待清理逻辑路径。</param>
        /// <param name="error">失败时返回协议或 I/O 错误。</param>
        /// <returns>文件清理和清单写回成功时返回 <c>true</c>。</returns>
        public bool TryDeleteExternalFile(
            ResourceFileList externalList,
            string fileName,
            out ResourceHotUpdateError error)
        {
            error = null;
            if (externalList == null)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "外存记录集合为空引用");
                return false;
            }

            bool resolved = TryResolveResourcePath(fileName, out string fullPath, out error);
            if (!resolved)
            {
                return false;
            }

            try
            {
                bool exists = m_FileSystem.FileExists(fullPath);
                if (exists)
                {
                    m_FileSystem.DeleteFile(fullPath);
                }
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                error = CreateIoError("删除外存资源失败");
                return false;
            }

            externalList.Remove(fileName);
            return TrySaveCompacted(externalList, out error);
        }

        /// <summary>
        /// 解析逻辑资源在配置根目录内的绝对路径。
        /// </summary>
        /// <param name="logicalPath">协议逻辑路径。</param>
        /// <param name="fullPath">成功时返回绝对路径。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>路径合法且位于根内时返回 <c>true</c>。</returns>
        public bool TryResolveResourcePath(
            string logicalPath,
            out string fullPath,
            out ResourceHotUpdateError error)
        {
            bool resolved = TryResolveSafePath(logicalPath, true, out fullPath, out error);
            return resolved;
        }

        /// <summary>
        /// 解析根目录内路径并拒绝字符串穿越、符号链接和重解析点逃逸。
        /// </summary>
        /// <param name="relativePath">相对路径文件名或逻辑资源路径。</param>
        /// <param name="validateLogicalPath">是否按清单资源协议校验路径和保留名称。</param>
        /// <param name="fullPath">成功时返回绝对路径。</param>
        /// <param name="error">失败时返回路径错误。</param>
        /// <returns>路径位于物理根目录内时返回 <c>true</c>。</returns>
        bool TryResolveSafePath(
            string relativePath,
            bool validateLogicalPath,
            out string fullPath,
            out ResourceHotUpdateError error)
        {
            bool resolved = ResourceHotUpdatePath.TryResolveUnderRoot(
                m_RootDirectory,
                relativePath,
                out fullPath,
                out error,
                validateLogicalPath);
            if (!resolved)
            {
                return false;
            }

            bool physicallySafe = m_FileSystem.IsPathResolutionSafe(
                m_RootDirectory,
                fullPath,
                out string safetyError);
            if (!physicallySafe)
            {
                fullPath = null;
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidPath, safetyError);
                return false;
            }

            return true;
        }

        /// <summary>
        /// 校验外存记录对应正式文件是否存在且原始内容 MD5 一致。
        /// </summary>
        /// <param name="fileInfo">外存清单记录。</param>
        /// <param name="errorMessage">失败时返回不含绝对路径的说明。</param>
        /// <returns>记录有效时返回 <c>true</c>。</returns>
        public bool IsValid(ResourceFileInfo fileInfo, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (fileInfo == null)
            {
                errorMessage = "外存记录为空引用";
                return false;
            }

            bool resolved = TryResolveResourcePath(
                fileInfo.name,
                out string fullPath,
                out ResourceHotUpdateError resolveError);
            if (!resolved)
            {
                errorMessage = resolveError.message;
                return false;
            }

            try
            {
                bool exists = m_FileSystem.FileExists(fullPath);
                if (!exists)
                {
                    errorMessage = "外存正式文件不存在: " + fileInfo.name;
                    return false;
                }

                string actualMd5 = m_FileSystem.ComputeMd5(fullPath);
                bool matches = string.Equals(actualMd5, fileInfo.fileMd5, StringComparison.Ordinal);
                if (!matches)
                {
                    errorMessage = "外存正式文件 MD5 不一致: " + fileInfo.name;
                }

                return matches;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                errorMessage = "读取外存正式文件失败: " + fileInfo.name;
                return false;
            }
        }

        /// <summary>
        /// 读取并严格解析待完成标记；标记不存在时成功返回且 error 为 null。
        /// </summary>
        /// <param name="pendingFile">存在合法标记时返回其中记录。</param>
        /// <param name="error">失败时返回协议或 I/O 错误。</param>
        /// <returns>存在合法标记时返回 <c>true</c>；不存在时返回 <c>false</c> 且 error 为 null。</returns>
        bool TryReadPending(out ResourceFileInfo pendingFile, out ResourceHotUpdateError error)
        {
            pendingFile = null;
            error = null;
            bool resolved = TryResolveSafePath(
                ResourceProtocolEncoding.PENDING_FILE_NAME,
                false,
                out string pendingPath,
                out error);
            if (!resolved)
            {
                return false;
            }

            try
            {
                bool exists = m_FileSystem.FileExists(pendingPath);
                if (!exists)
                {
                    return false;
                }

                long length = m_FileSystem.GetFileLength(pendingPath);
                if (length <= 0 || length > k_MaxPendingBytes)
                {
                    error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidManifest, "待完成标记大小非法");
                    return false;
                }

                byte[] data = m_FileSystem.ReadAllBytes(pendingPath);
                bool decoded = ResourceProtocolEncoding.TryDecodeUtf8(
                    data,
                    k_MaxPendingBytes,
                    "WritingBin",
                    out string text,
                    out error);
                if (!decoded)
                {
                    return false;
                }

                bool hasSingleLfLine = text.Length > 1 && text[text.Length - 1] == '\n' &&
                    text.IndexOf('\r') < 0 && text.IndexOf('\n') == text.Length - 1;
                if (!hasSingleLfLine)
                {
                    error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidEncoding, "待完成标记必须为单行 LF 文本");
                    return false;
                }

                bool parsed = ResourceManifestParser.TryParseRow(
                    text,
                    0,
                    text.Length - 1,
                    1,
                    0,
                    false,
                    out pendingFile,
                    out error);
                return parsed;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                error = CreateIoError("读取待完成标记失败");
                return false;
            }
        }

        /// <summary>
        /// 删除固定待完成标记。
        /// </summary>
        /// <param name="error">失败时返回 I/O 错误。</param>
        /// <returns>标记不存在或删除成功时返回 <c>true</c>。</returns>
        bool TryDeletePending(out ResourceHotUpdateError error)
        {
            error = null;
            bool resolved = TryResolveSafePath(
                ResourceProtocolEncoding.PENDING_FILE_NAME,
                false,
                out string pendingPath,
                out error);
            if (!resolved)
            {
                return false;
            }

            try
            {
                bool exists = m_FileSystem.FileExists(pendingPath);
                if (exists)
                {
                    m_FileSystem.DeleteFile(pendingPath);
                }

                return true;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                error = CreateIoError("删除待完成标记失败");
                return false;
            }
        }

        /// <summary>
        /// 将单条资源记录编码为一行 LF 记录。
        /// </summary>
        /// <param name="fileInfo">待编码记录。</param>
        /// <param name="recordBytes">成功时返回 UTF-8 记录字节。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>记录合法时返回 <c>true</c>。</returns>
        bool TryEncodeRecord(
            ResourceFileInfo fileInfo,
            out byte[] recordBytes,
            out ResourceHotUpdateError error)
        {
            recordBytes = null;
            error = null;
            if (fileInfo == null)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "待写入资源记录为空引用");
                return false;
            }

            bool validPath = ResourceProtocolEncoding.TryValidateLogicalPath(fileInfo.name, out error);
            if (!validPath)
            {
                return false;
            }

            ResourceFileList singleList = new ResourceFileList();
            singleList.AddParsed(fileInfo);
            bool serialized = ResourceHotUpdateProtocol.TrySerializeFileList(
                singleList,
                false,
                out recordBytes,
                out error);
            return serialized;
        }

        /// <summary>
        /// 在根目录下写临时元数据文件并原子替换正式文件。
        /// </summary>
        /// <param name="fileName">根目录下固定的元数据文件名。</param>
        /// <param name="data">完整 UTF-8 内容。</param>
        /// <param name="error">失败时返回 I/O 错误。</param>
        /// <returns>替换成功时返回 <c>true</c>。</returns>
        bool TryWriteMetadataAtomically(
            string fileName,
            byte[] data,
            out ResourceHotUpdateError error)
        {
            error = null;
            bool resolvedDestination = TryResolveSafePath(
                fileName,
                false,
                out string destinationPath,
                out error);
            if (!resolvedDestination)
            {
                return false;
            }

            bool resolvedTemp = TryResolveSafePath(
                fileName + ResourceProtocolEncoding.METADATA_TEMP_SUFFIX,
                false,
                out string tempPath,
                out error);
            if (!resolvedTemp)
            {
                return false;
            }

            bool wroteTemp = false;
            try
            {
                m_FileSystem.CreateDirectory(m_RootDirectory);
                m_FileSystem.WriteAllBytes(tempPath, data);
                wroteTemp = true;
                m_FileSystem.ReplaceFile(tempPath, destinationPath);
                return true;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                error = CreateIoError("原子写入元数据失败");
                if (wroteTemp)
                {
                    TryDeleteTemporaryFile(tempPath);
                }

                return false;
            }
        }

        /// <summary>
        /// 原子替换失败后尽力清理临时文件，不覆盖原始写入错误。
        /// </summary>
        /// <param name="tempPath">待清理临时文件绝对路径。</param>
        void TryDeleteTemporaryFile(string tempPath)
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
                // 原始写入错误更重要，临时文件留给下一次同路径覆盖处理。
            }
        }

        /// <summary>
        /// 判断异常是否属于可通过资源热更错误对象返回的文件系统失败。
        /// </summary>
        /// <param name="exception">捕获到的异常。</param>
        /// <returns>属于文件路径、权限或 I/O 失败时返回 <c>true</c>。</returns>
        static bool IsFileSystemException(Exception exception)
        {
            bool isFileSystemFailure = exception is IOException || exception is UnauthorizedAccessException ||
                exception is ArgumentException || exception is NotSupportedException || exception is SecurityException;
            return isFileSystemFailure;
        }

        /// <summary>
        /// 创建统一 I/O 分类错误。
        /// </summary>
        /// <param name="operation">失败操作说明。</param>
        /// <returns>资源热更 I/O 错误。</returns>
        static ResourceHotUpdateError CreateIoError(string operation)
        {
            ResourceHotUpdateError error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.IoError, operation);
            return error;
        }
    }
}
