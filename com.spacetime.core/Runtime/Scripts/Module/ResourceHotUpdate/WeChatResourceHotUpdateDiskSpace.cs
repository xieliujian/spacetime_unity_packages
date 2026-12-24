using ST.Core.Native;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 微信小游戏资源热更容量适配器。微信未提供同步可用空间查询接口，下载前跳过精确容量预检。
    /// </summary>
    public sealed class WeChatResourceHotUpdateDiskSpace : IResourceHotUpdateDiskSpace
    {
        /// <summary>查询微信目标根目录可用空间。</summary>
        /// <param name="rootDirectory">微信虚拟持久化根目录下的资源或临时目录。</param>
        /// <param name="availableBytes">成功时返回一个足够通过传输前预检的正数。</param>
        /// <param name="error">非微信环境或路径非法时返回明确错误。</param>
        /// <returns>微信环境且路径合法时返回 true。</returns>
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

#if UNITY_WEBGL && !UNITY_EDITOR
            bool isWeChatPath = WeChatNative.IsVirtualPath(rootDirectory);
            if (!isWeChatPath)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidPath,
                    "微信资源空间检查必须使用虚拟持久化目录");
                return false;
            }

            // 微信文件系统没有同步剩余空间接口，具体配额由下载和写入 API 实时校验。
            availableBytes = long.MaxValue;
            return true;
#else
            error = new ResourceHotUpdateError(
                ResourceHotUpdateErrorCode.IoError,
                "WeChatResourceHotUpdateDiskSpace 仅支持微信小游戏");
            return false;
#endif
        }
    }
}
