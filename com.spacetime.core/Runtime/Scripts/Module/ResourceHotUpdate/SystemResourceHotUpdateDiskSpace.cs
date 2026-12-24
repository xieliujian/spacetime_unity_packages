using System;
using System.IO;
using System.Security;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 基于 System.IO.DriveInfo 的 Editor 与 Windows 磁盘空间适配器。
    /// </summary>
    public sealed class SystemResourceHotUpdateDiskSpace : IResourceHotUpdateDiskSpace
    {
        /// <summary>
        /// 查询目标目录所在卷的可用空间。
        /// </summary>
        /// <param name="rootDirectory">目标根目录。</param>
        /// <param name="availableBytes">成功时返回可用字节数。</param>
        /// <param name="error">失败时返回路径或 I/O 错误。</param>
        /// <returns>成功取得容量时返回 <c>true</c>。</returns>
        public bool TryGetAvailableBytes(
            string rootDirectory,
            out long availableBytes,
            out ResourceHotUpdateError error)
        {
            availableBytes = 0;
            error = null;
            bool hasRoot = !string.IsNullOrWhiteSpace(rootDirectory);
            if (!hasRoot)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    "磁盘空间检查根目录为空");
                return false;
            }

#if (UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR
            error = new ResourceHotUpdateError(
                ResourceHotUpdateErrorCode.IoError,
                "移动端必须注入基于 StatFs 的磁盘空间适配器");
            return false;
#else

            try
            {
                string fullRoot = Path.GetFullPath(rootDirectory);
                string volumeRoot = Path.GetPathRoot(fullRoot);
                bool hasVolumeRoot = !string.IsNullOrEmpty(volumeRoot);
                if (!hasVolumeRoot)
                {
                    error = new ResourceHotUpdateError(
                        ResourceHotUpdateErrorCode.InvalidPath,
                        "无法解析目标目录所在存储卷");
                    return false;
                }

                DriveInfo drive = new DriveInfo(volumeRoot);
                long freeBytes = drive.AvailableFreeSpace;
                availableBytes = freeBytes;
                return true;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.IoError,
                    "查询资源存储可用空间失败");
                return false;
            }

#endif
        }

        /// <summary>
        /// 判断异常是否属于可转换成容量查询错误的文件系统异常。
        /// </summary>
        /// <param name="exception">捕获异常。</param>
        /// <returns>属于路径、权限或 I/O 失败时返回 <c>true</c>。</returns>
        static bool IsFileSystemException(Exception exception)
        {
            bool isFileSystemFailure = exception is IOException || exception is UnauthorizedAccessException ||
                exception is ArgumentException || exception is NotSupportedException ||
                exception is SecurityException;
            return isFileSystemFailure;
        }
    }
}
