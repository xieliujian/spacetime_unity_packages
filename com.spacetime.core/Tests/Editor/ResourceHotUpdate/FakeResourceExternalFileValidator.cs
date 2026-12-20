using System.Collections.Generic;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 更新计划测试使用的外存有效性假实现，可按逻辑路径控制校验结果。
    /// </summary>
    public sealed class FakeResourceExternalFileValidator : IResourceExternalFileValidator
    {
        /// <summary>需要判定为无效的逻辑路径集合。</summary>
        readonly HashSet<string> m_InvalidPaths = new HashSet<string>();

        /// <summary>校验调用次数累计值。</summary>
        int m_CallCount;

        /// <summary>校验调用次数，用于确认规划器没有重复探测文件。</summary>
        public int callCount
        {
            get { return m_CallCount; }
        }

        /// <summary>
        /// 标记指定路径校验失败。
        /// </summary>
        /// <param name="fileName">应判定无效的逻辑路径。</param>
        public void MarkInvalid(string fileName)
        {
            m_InvalidPaths.Add(fileName);
        }

        /// <summary>
        /// 按预设集合返回有效性结果。
        /// </summary>
        /// <param name="fileInfo">待校验外存记录。</param>
        /// <param name="errorMessage">失败时返回固定说明。</param>
        /// <returns>未被标记为无效时返回 <c>true</c>。</returns>
        public bool IsValid(ResourceFileInfo fileInfo, out string errorMessage)
        {
            m_CallCount++;
            bool isInvalid = m_InvalidPaths.Contains(fileInfo.name);
            errorMessage = isInvalid ? "fake invalid external file" : string.Empty;
            return !isInvalid;
        }
    }
}
