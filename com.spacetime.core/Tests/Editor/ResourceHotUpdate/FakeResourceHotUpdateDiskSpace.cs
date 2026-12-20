using System.Collections.Generic;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 资源热更编排测试使用的固定可用空间提供器。
    /// </summary>
    public sealed class FakeResourceHotUpdateDiskSpace : IResourceHotUpdateDiskSpace
    {
        /// <summary>默认对外报告的可用字节数。</summary>
        long m_AvailableBytes;

        /// <summary>按根目录覆盖的可用字节数。</summary>
        readonly Dictionary<string, long> m_AvailableByRoot = new Dictionary<string, long>();

        /// <summary>按调用顺序记录的容量查询根目录。</summary>
        readonly List<string> m_RequestedRoots = new List<string>();

        /// <summary>是否模拟容量查询失败。</summary>
        bool m_FailQueries;

        /// <summary>已查询的根目录。</summary>
        public IReadOnlyList<string> requestedRoots
        {
            get { return m_RequestedRoots; }
        }

        /// <summary>
        /// 创建固定容量提供器。
        /// </summary>
        /// <param name="availableBytes">默认对外报告的可用字节数。</param>
        public FakeResourceHotUpdateDiskSpace(long availableBytes)
        {
            m_AvailableBytes = availableBytes;
        }

        /// <summary>
        /// 设置后续所有根目录查询返回的默认可用空间。
        /// </summary>
        /// <param name="availableBytes">新的默认可用字节数。</param>
        public void SetAvailableBytes(long availableBytes)
        {
            m_AvailableBytes = availableBytes;
        }

        /// <summary>
        /// 为指定根目录设置单独的可用空间。
        /// </summary>
        /// <param name="rootDirectory">目标根目录。</param>
        /// <param name="availableBytes">该目录可用字节。</param>
        public void SetAvailableBytes(string rootDirectory, long availableBytes)
        {
            m_AvailableByRoot[rootDirectory] = availableBytes;
        }

        /// <summary>
        /// 设置后续容量查询是否直接失败。
        /// </summary>
        /// <param name="shouldFail">是否失败。</param>
        public void SetQueryFailure(bool shouldFail)
        {
            m_FailQueries = shouldFail;
        }

        /// <summary>返回当前根目录对应的可用空间。</summary>
        /// <param name="rootDirectory">待检查根目录。</param>
        /// <param name="availableBytes">返回可用字节数。</param>
        /// <param name="error">成功时为 null。</param>
        /// <returns>配置为成功时返回 <c>true</c>。</returns>
        public bool TryGetAvailableBytes(
            string rootDirectory,
            out long availableBytes,
            out ResourceHotUpdateError error)
        {
            m_RequestedRoots.Add(rootDirectory);
            if (m_FailQueries)
            {
                availableBytes = 0;
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.IoError,
                    "模拟容量查询失败");
                return false;
            }

            bool hasOverride = m_AvailableByRoot.TryGetValue(rootDirectory, out long overrideBytes);
            availableBytes = hasOverride ? overrideBytes : m_AvailableBytes;
            error = null;
            return true;
        }
    }
}
