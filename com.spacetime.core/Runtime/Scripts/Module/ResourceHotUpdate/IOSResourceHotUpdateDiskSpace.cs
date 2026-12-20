using ST.Core.Logging;
using System.Runtime.InteropServices;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 通过 iOS FileManager 查询目标目录所在文件系统可用空间的磁盘适配器。
    /// </summary>
    public sealed class IOSResourceHotUpdateDiskSpace : IResourceHotUpdateDiskSpace
    {
#if UNITY_IOS && !UNITY_EDITOR
        /// <summary>调用 iOS 原生桥接读取可用字节数，失败时返回负数。</summary>
        [DllImport("__Internal")]
        static extern long STResourceHotUpdateAvailableBytes(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string rootDirectory);
#endif

        /// <summary>查询 iOS 目标根目录所在存储的可用字节数。</summary>
        /// <param name="rootDirectory">资源或临时根目录。</param>
        /// <param name="availableBytes">成功时返回可用字节数。</param>
        /// <param name="error">失败时返回明确错误。</param>
        /// <returns>成功查询时返回 true。</returns>
        public bool TryGetAvailableBytes(
            string rootDirectory,
            out long availableBytes,
            out ResourceHotUpdateError error)
        {
            availableBytes = 0L;
            error = null;
            bool hasRoot = !string.IsNullOrWhiteSpace(rootDirectory);
            if (!hasRoot)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    "磁盘空间检查根目录为空");
                return false;
            }

#if UNITY_IOS && !UNITY_EDITOR
            try
            {
                long freeBytes = STResourceHotUpdateAvailableBytes(rootDirectory);
                bool isValidFreeBytes = freeBytes >= 0L;
                if (!isValidFreeBytes)
                {
                    error = new ResourceHotUpdateError(
                        ResourceHotUpdateErrorCode.IoError,
                        "iOS FileManager 返回非法可用空间");
                    return false;
                }

                availableBytes = freeBytes;
                return true;
            }
            catch (System.Exception exception)
            {
                STLogger.LogErrorF("iOS 磁盘空间查询失败：{0}", exception.Message);
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.IoError,
                    "iOS FileManager 查询资源存储可用空间失败");
                return false;
            }
#else
            error = new ResourceHotUpdateError(
                ResourceHotUpdateErrorCode.IoError,
                "IOSResourceHotUpdateDiskSpace 仅支持 iOS 真机");
            return false;
#endif
        }
    }
}
