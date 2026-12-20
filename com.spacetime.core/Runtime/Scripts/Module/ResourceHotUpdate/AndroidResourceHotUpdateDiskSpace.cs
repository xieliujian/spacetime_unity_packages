using ST.Core.Logging;
using UnityEngine;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 通过 Android StatFs 查询目标存储可用空间的磁盘适配器。
    /// </summary>
    public sealed class AndroidResourceHotUpdateDiskSpace : IResourceHotUpdateDiskSpace
    {
        /// <summary>查询 Android 目标根目录所在存储的可用字节数。</summary>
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

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaObject statFs = new AndroidJavaObject("android.os.StatFs", rootDirectory))
                {
                    long freeBytes = statFs.Call<long>("getAvailableBytes");
                    bool isValidFreeBytes = freeBytes >= 0L;
                    if (!isValidFreeBytes)
                    {
                        error = new ResourceHotUpdateError(
                            ResourceHotUpdateErrorCode.IoError,
                            "Android StatFs 返回非法可用空间");
                        return false;
                    }

                    availableBytes = freeBytes;
                    return true;
                }
            }
            catch (System.Exception exception)
            {
                STLogger.LogErrorF("Android StatFs 查询失败：{0}", exception.Message);
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.IoError,
                    "Android StatFs 查询资源存储可用空间失败");
                return false;
            }
#else
            error = new ResourceHotUpdateError(
                ResourceHotUpdateErrorCode.IoError,
                "AndroidResourceHotUpdateDiskSpace 仅支持 Android 真机");
            return false;
#endif
        }
    }
}
