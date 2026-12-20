using System;
using System.Collections;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 可交给 Unity 协程逐帧驱动的单文件下载操作。
    /// </summary>
    public interface IResourceHotUpdateDownloadOperation : IEnumerator, IDisposable
    {
        /// <summary>下载是否已经结束，无论成功或失败。</summary>
        bool isDone { get; }

        /// <summary>下载结束后是否成功且文件已完整落盘。</summary>
        bool isSuccess { get; }

        /// <summary>当前已下载字节数，供上层统计进度。</summary>
        long downloadedBytes { get; }

        /// <summary>失败时返回可供记录的说明，不包含认证头。</summary>
        string errorMessage { get; }
    }
}
