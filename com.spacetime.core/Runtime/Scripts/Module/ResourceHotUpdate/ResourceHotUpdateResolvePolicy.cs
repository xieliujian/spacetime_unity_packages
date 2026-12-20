using System;
using System.IO;
using ST.Core;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 将当前已校验的外存清单注入 FileMgr，使未登记的残留文件不能覆盖包内资源。
    /// </summary>
    public sealed class ResourceHotUpdateResolvePolicy : IFileResolvePolicy
    {
        /// <summary>当前进程允许覆盖包内资源的有效外存集合。</summary>
        ResourceFileList m_ExternalFileList;

        /// <summary>可选的轻量文件存在性检查适配器。</summary>
        IResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>可选的资源根目录，用于解析外存正式文件。</summary>
        string m_RootDirectory;

        /// <summary>
        /// 创建尚未就绪的清单策略；初始化完成前 FileMgr 不使用权威外存判定。
        /// </summary>
        public ResourceHotUpdateResolvePolicy()
        {
        }

        /// <summary>
        /// 创建带轻量存在性检查的解析策略；每次命中清单时只查文件属性，不重复计算 MD5。
        /// </summary>
        /// <param name="rootDirectory">资源持久化根目录。</param>
        /// <param name="fileSystem">文件存在性与路径安全检查适配器。</param>
        public ResourceHotUpdateResolvePolicy(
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
        /// 用一份已验证外存集合切换解析策略，传 null 表示回到未就绪。
        /// </summary>
        /// <param name="externalFileList"> 已由协议解析且完成恢复的外存集合。</param>
        public void SetExternalFileList(ResourceFileList externalFileList)
        {
            m_ExternalFileList = externalFileList;
        }

        /// <summary>
        /// 判断外存清单是否已经初始化并可唯一决定解析结果。
        /// </summary>
        /// <returns>集合已设置时返回 <c>true</c>。</returns>
        public bool IsManifestAuthoritative()
        {
            bool isReady = m_ExternalFileList != null;
            return isReady;
        }

        /// <summary>
        /// 判断逻辑路径是否登记在当前有效外存清单中。
        /// </summary>
        /// <param name="relativePath">FileMgr 传入的相对逻辑路径。</param>
        /// <returns>清单存在对应记录时返回 <c>true</c>。</returns>
        public bool ExistInExternal(string relativePath)
        {
            bool isRegistered = m_ExternalFileList != null && !string.IsNullOrEmpty(relativePath) &&
                m_ExternalFileList.Contains(relativePath);
            if (!isRegistered)
            {
                return false;
            }

            bool hasExistenceChecker = m_FileSystem != null && !string.IsNullOrEmpty(m_RootDirectory);
            if (!hasExistenceChecker)
            {
                return true;
            }

            bool resolved = ResourceHotUpdatePath.TryResolveUnderRoot(
                m_RootDirectory,
                relativePath,
                out string fullPath,
                out _);
            if (!resolved)
            {
                return false;
            }

            bool physicallySafe = m_FileSystem.IsPathResolutionSafe(
                m_RootDirectory,
                fullPath,
                out _);
            bool exists = false;
            if (physicallySafe)
            {
                try
                {
                    exists = m_FileSystem.FileExists(fullPath);
                }
                catch (Exception exception) when (IsFileSystemException(exception))
                {
                    exists = false;
                }
            }

            return exists;
        }

        /// <summary>
        /// 判断异常是否属于应回退包内文件的文件系统失败。
        /// </summary>
        /// <param name="exception">捕获到的异常。</param>
        /// <returns>属于 I/O、权限或路径失败时返回 <c>true</c>。</returns>
        static bool IsFileSystemException(Exception exception)
        {
            bool isFileSystemFailure = exception is IOException || exception is UnauthorizedAccessException ||
                exception is ArgumentException || exception is NotSupportedException;
            return isFileSystemFailure;
        }
    }
}
