using System;
using ST.Core;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 首次 MoveNext 主动抛异常的测试下载操作，同时记录释放次数。
    /// </summary>
    sealed class ThrowingResourceHotUpdateDownloadOperation : IResourceHotUpdateDownloadOperation
    {
        /// <summary>抛出的异常说明。</summary>
        readonly string m_Message;

        /// <summary>释放时通知下载器计数。</summary>
        readonly Run m_DisposeCallback;

        /// <summary>是否已经释放，保证重复 Dispose 幂等。</summary>
        bool m_IsDisposed;

        /// <summary>操作是否结束；始终为 false，因为测试会主动抛异常。</summary>
        public bool isDone
        {
            get { return false; }
        }

        /// <summary>操作是否成功；始终为 false。</summary>
        public bool isSuccess
        {
            get { return false; }
        }

        /// <summary>已下载字节；始终为 0。</summary>
        public long downloadedBytes
        {
            get { return 0; }
        }

        /// <summary>错误说明。</summary>
        public string errorMessage
        {
            get { return m_Message; }
        }

        /// <summary>协程当前值。</summary>
        public object Current
        {
            get { return null; }
        }

        /// <summary>
        /// 创建主动抛异常的下载操作。
        /// </summary>
        /// <param name="message">异常说明。</param>
        /// <param name="disposeCallback">释放通知。</param>
        internal ThrowingResourceHotUpdateDownloadOperation(string message, Run disposeCallback)
        {
            m_Message = message;
            m_DisposeCallback = disposeCallback;
        }

        /// <summary>推进操作并抛出预设异常。</summary>
        /// <returns>不会正常返回。</returns>
        public bool MoveNext()
        {
            throw new InvalidOperationException(m_Message);
        }

        /// <summary>测试操作不支持重置。</summary>
        public void Reset()
        {
            throw new NotSupportedException();
        }

        /// <summary>首次释放时通知下载器，重复调用保持幂等。</summary>
        public void Dispose()
        {
            bool alreadyDisposed = m_IsDisposed;
            if (alreadyDisposed)
            {
                return;
            }

            m_IsDisposed = true;
            if (m_DisposeCallback != null)
            {
                m_DisposeCallback.Invoke();
            }
        }
    }
}
