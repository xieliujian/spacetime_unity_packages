using System;
using System.IO;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 在真实临时文件系统外包裹可控故障，用于验证替换和日志追加失败后的恢复路径。
    /// </summary>
    public sealed class FaultInjectingResourceHotUpdateFileSystem : IResourceHotUpdateFileSystem
    {
        /// <summary>实际执行文件操作的系统适配器。</summary>
        readonly SystemResourceHotUpdateFileSystem m_Inner;

        /// <summary>已调用 ReplaceFile 的次数。</summary>
        int m_ReplaceCallCount;

        /// <summary>需要注入替换失败的一基调用序号，零表示禁用。</summary>
        int m_ReplaceFailureCall;

        /// <summary>已调用 AppendAllBytes 的次数。</summary>
        int m_AppendCallCount;

        /// <summary>需要注入追加失败的一基调用序号，零表示禁用。</summary>
        int m_AppendFailureCall;

        /// <summary>
        /// 创建转发到真实文件系统的故障注入适配器。
        /// </summary>
        public FaultInjectingResourceHotUpdateFileSystem()
        {
            m_Inner = new SystemResourceHotUpdateFileSystem();
        }

        /// <summary>
        /// 指定第几次 ReplaceFile 调用抛出 I/O 异常。
        /// </summary>
        /// <param name="callNumber">从 1 开始的调用序号。</param>
        public void FailReplaceOnCall(int callNumber)
        {
            if (callNumber <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(callNumber));
            }

            m_ReplaceFailureCall = callNumber;
        }

        /// <summary>
        /// 指定第几次 AppendAllBytes 调用抛出 I/O 异常。
        /// </summary>
        /// <param name="callNumber">从 1 开始的调用序号。</param>
        public void FailAppendOnCall(int callNumber)
        {
            if (callNumber <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(callNumber));
            }

            m_AppendFailureCall = callNumber;
        }

        /// <summary>转发文件存在性查询。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>文件存在时返回 <c>true</c>。</returns>
        public bool FileExists(string fullPath)
        {
            bool exists = m_Inner.FileExists(fullPath);
            return exists;
        }

        /// <summary>转发目录创建。</summary>
        /// <param name="fullDirectoryPath">绝对目录路径。</param>
        public void CreateDirectory(string fullDirectoryPath)
        {
            m_Inner.CreateDirectory(fullDirectoryPath);
        }

        /// <summary>转发完整文件读取。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>文件字节。</returns>
        public byte[] ReadAllBytes(string fullPath)
        {
            byte[] data = m_Inner.ReadAllBytes(fullPath);
            return data;
        }

        /// <summary>转发完整文件写入。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <param name="data">待写入字节。</param>
        public void WriteAllBytes(string fullPath, byte[] data)
        {
            m_Inner.WriteAllBytes(fullPath, data);
        }

        /// <summary>按配置在指定追加调用抛出异常，其他调用转发真实实现。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <param name="data">待追加字节。</param>
        public void AppendAllBytes(string fullPath, byte[] data)
        {
            ++m_AppendCallCount;
            bool shouldFail = m_AppendFailureCall > 0 && m_AppendCallCount == m_AppendFailureCall;
            if (shouldFail)
            {
                throw new IOException("injected append failure");
            }

            m_Inner.AppendAllBytes(fullPath, data);
        }

        /// <summary>按配置在指定替换调用抛出异常，其他调用转发真实实现。</summary>
        /// <param name="sourcePath">源临时文件。</param>
        /// <param name="destinationPath">正式目标文件。</param>
        public void ReplaceFile(string sourcePath, string destinationPath)
        {
            ++m_ReplaceCallCount;
            bool shouldFail = m_ReplaceFailureCall > 0 && m_ReplaceCallCount == m_ReplaceFailureCall;
            if (shouldFail)
            {
                throw new IOException("injected replace failure");
            }

            m_Inner.ReplaceFile(sourcePath, destinationPath);
        }

        /// <summary>转发目标目录暂存复制。</summary>
        /// <param name="sourcePath">源文件。</param>
        /// <param name="destinationPath">目标暂存文件。</param>
        public void CopyFile(string sourcePath, string destinationPath)
        {
            m_Inner.CopyFile(sourcePath, destinationPath);
        }

        /// <summary>转发文件删除。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        public void DeleteFile(string fullPath)
        {
            m_Inner.DeleteFile(fullPath);
        }

        /// <summary>转发文件长度查询。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>文件字节长度。</returns>
        public long GetFileLength(string fullPath)
        {
            long length = m_Inner.GetFileLength(fullPath);
            return length;
        }

        /// <summary>转发 MD5 计算。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>32 位小写 MD5 文本。</returns>
        public string ComputeMd5(string fullPath)
        {
            string md5 = m_Inner.ComputeMd5(fullPath);
            return md5;
        }

        /// <summary>转发符号链接和重解析点安全检查。</summary>
        /// <param name="rootDirectory">配置根目录。</param>
        /// <param name="fullPath">待检查目标。</param>
        /// <param name="errorMessage">失败说明。</param>
        /// <returns>路径安全时返回 <c>true</c>。</returns>
        public bool IsPathResolutionSafe(string rootDirectory, string fullPath, out string errorMessage)
        {
            bool safe = m_Inner.IsPathResolutionSafe(rootDirectory, fullPath, out errorMessage);
            return safe;
        }
    }
}
