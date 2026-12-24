using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 以内存字典代替磁盘的文件系统，用于验证微信等虚拟文件系统下的热更安装链路。
    /// </summary>
    public sealed class MemoryResourceHotUpdateFileSystem : IResourceHotUpdateFileSystem
    {
        /// <summary>内存文件表，键为规范化绝对路径。</summary>
        readonly Dictionary<string, byte[]> m_Files = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        /// <summary>判断内存文件是否存在。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>存在时返回 true。</returns>
        public bool FileExists(string fullPath)
        {
            string normalized = Normalize(fullPath);
            bool exists = m_Files.ContainsKey(normalized);
            return exists;
        }

        /// <summary>虚拟文件系统不需要预先创建目录。</summary>
        /// <param name="fullDirectoryPath">目录路径。</param>
        public void CreateDirectory(string fullDirectoryPath)
        {
        }

        /// <summary>读取内存文件全部字节。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>文件内容。</returns>
        public byte[] ReadAllBytes(string fullPath)
        {
            string normalized = Normalize(fullPath);
            if (!m_Files.TryGetValue(normalized, out byte[] content))
            {
                throw new FileNotFoundException("memory file not found", normalized);
            }

            byte[] copy = new byte[content.Length];
            Buffer.BlockCopy(content, 0, copy, 0, content.Length);
            return copy;
        }

        /// <summary>写入或覆盖内存文件。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <param name="data">待写入字节。</param>
        public void WriteAllBytes(string fullPath, byte[] data)
        {
            string normalized = Normalize(fullPath);
            byte[] copy = new byte[data.Length];
            Buffer.BlockCopy(data, 0, copy, 0, data.Length);
            m_Files[normalized] = copy;
        }

        /// <summary>在内存文件末尾追加字节。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <param name="data">待追加字节。</param>
        public void AppendAllBytes(string fullPath, byte[] data)
        {
            string normalized = Normalize(fullPath);
            if (!m_Files.TryGetValue(normalized, out byte[] existing))
            {
                WriteAllBytes(normalized, data);
                return;
            }

            byte[] merged = new byte[existing.Length + data.Length];
            Buffer.BlockCopy(existing, 0, merged, 0, existing.Length);
            Buffer.BlockCopy(data, 0, merged, existing.Length, data.Length);
            m_Files[normalized] = merged;
        }

        /// <summary>用源文件替换目标内存文件。</summary>
        /// <param name="sourcePath">源文件路径。</param>
        /// <param name="destinationPath">目标文件路径。</param>
        public void ReplaceFile(string sourcePath, string destinationPath)
        {
            string normalizedSource = Normalize(sourcePath);
            string normalizedDestination = Normalize(destinationPath);
            if (!m_Files.TryGetValue(normalizedSource, out byte[] content))
            {
                throw new FileNotFoundException("memory source not found", normalizedSource);
            }

            m_Files[normalizedDestination] = content;
            m_Files.Remove(normalizedSource);
        }

        /// <summary>复制内存文件并覆盖目标。</summary>
        /// <param name="sourcePath">源文件路径。</param>
        /// <param name="destinationPath">目标文件路径。</param>
        public void CopyFile(string sourcePath, string destinationPath)
        {
            byte[] content = ReadAllBytes(sourcePath);
            WriteAllBytes(destinationPath, content);
        }

        /// <summary>删除内存文件。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        public void DeleteFile(string fullPath)
        {
            string normalized = Normalize(fullPath);
            m_Files.Remove(normalized);
        }

        /// <summary>读取内存文件长度。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>字节长度。</returns>
        public long GetFileLength(string fullPath)
        {
            string normalized = Normalize(fullPath);
            if (!m_Files.TryGetValue(normalized, out byte[] content))
            {
                throw new FileNotFoundException("memory file not found", normalized);
            }

            long length = content.LongLength;
            return length;
        }

        /// <summary>计算内存文件 MD5 并可选择统计 MD5 计算次数。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>32 位小写 MD5 文本。</returns>
        public string ComputeMd5(string fullPath)
        {
            byte[] content = ReadAllBytes(fullPath);
            byte[] hash;
            using (MD5 algorithm = MD5.Create())
            {
                hash = algorithm.ComputeHash(content);
            }

            StringBuilder builder = new StringBuilder(32);
            for (int index = 0; index < hash.Length; ++index)
            {
                builder.Append(hash[index].ToString("x2"));
            }

            return builder.ToString();
        }

        /// <summary>校验内存虚拟路径位于指定根目录内。</summary>
        /// <param name="rootDirectory">根目录。</param>
        /// <param name="fullPath">目标路径。</param>
        /// <param name="errorMessage">失败说明。</param>
        /// <returns>位于根内时返回 true。</returns>
        public bool IsPathResolutionSafe(string rootDirectory, string fullPath, out string errorMessage)
        {
            errorMessage = string.Empty;
            string normalizedRoot = Path.GetFullPath(rootDirectory).TrimEnd('/');
            string normalizedTarget = Normalize(fullPath);
            string prefix = normalizedRoot + "/";
            bool safe = normalizedTarget.StartsWith(prefix, StringComparison.Ordinal);
            if (!safe)
            {
                errorMessage = "memory path outside root";
            }

            return safe;
        }

        /// <summary>规范化内存路径。</summary>
        /// <param name="path">原始路径。</param>
        /// <returns>绝对规范路径。</returns>
        static string Normalize(string path)
        {
            string normalized = Path.GetFullPath(path);
            return normalized;
        }
    }

    /// <summary>把模拟响应写入内存文件系统的下载器。</summary>
    public sealed class MemoryResourceHotUpdateDownloader : IResourceHotUpdateDownloader
    {
        /// <summary>模拟下载目标使用的内存文件系统。</summary>
        readonly MemoryResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>按 URL 保存的响应字节。</summary>
        readonly Dictionary<string, byte[]> m_Responses = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        /// <summary>创建绑定内存文件系统的下载器。</summary>
        /// <param name="fileSystem">目标内存文件系统。</param>
        public MemoryResourceHotUpdateDownloader(MemoryResourceHotUpdateFileSystem fileSystem)
        {
            m_FileSystem = fileSystem;
        }

        /// <summary>注册指定地址的模拟响应。</summary>
        /// <param name="url">完整下载地址。</param>
        /// <param name="data">响应字节。</param>
        public void AddResponse(string url, byte[] data)
        {
            m_Responses[url] = data;
        }

        /// <summary>创建把响应写入内存文件系统的下载操作。</summary>
        /// <param name="url">完整下载地址。</param>
        /// <param name="destinationPath">目标内存路径。</param>
        /// <param name="maxBytes">最大允许字节数。</param>
        /// <returns>下载操作。</returns>
        public IResourceHotUpdateDownloadOperation Download(
            string url,
            string destinationPath,
            long maxBytes)
        {
            m_Responses.TryGetValue(url, out byte[] response);
            return new MemoryDownloadOperation(m_FileSystem, destinationPath, maxBytes, response);
        }
    }

    /// <summary>单次推进即把响应写入内存文件系统的下载操作。</summary>
    sealed class MemoryDownloadOperation : IResourceHotUpdateDownloadOperation
    {
        /// <summary>目标内存文件系统。</summary>
        readonly MemoryResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>目标路径。</summary>
        readonly string m_DestinationPath;

        /// <summary>最大允许字节数。</summary>
        readonly long m_MaxBytes;

        /// <summary>预置响应。</summary>
        readonly byte[] m_Response;

        /// <summary>是否已经执行写入。</summary>
        bool m_Started;

        /// <summary>创建内存下载操作。</summary>
        /// <param name="fileSystem">目标内存文件系统。</param>
        /// <param name="destinationPath">目标路径。</param>
        /// <param name="maxBytes">最大允许字节数。</param>
        /// <param name="response">预置响应。</param>
        public MemoryDownloadOperation(
            MemoryResourceHotUpdateFileSystem fileSystem,
            string destinationPath,
            long maxBytes,
            byte[] response)
        {
            m_FileSystem = fileSystem;
            m_DestinationPath = destinationPath;
            m_MaxBytes = maxBytes;
            m_Response = response;
        }

        /// <summary>是否已经完成。</summary>
        public bool isDone { get; private set; }

        /// <summary>是否下载成功。</summary>
        public bool isSuccess { get; private set; }

        /// <summary>已写入字节数。</summary>
        public long downloadedBytes { get; private set; }

        /// <summary>失败说明。</summary>
        public string errorMessage { get; private set; } = string.Empty;

        /// <summary>协程当前值。</summary>
        public object Current
        {
            get { return null; }
        }

        /// <summary>首次推进时写入响应并结束。</summary>
        /// <returns>始终返回 false。</returns>
        public bool MoveNext()
        {
            if (!m_Started)
            {
                m_Started = true;
                bool hasResponse = m_Response != null;
                bool withinLimit = hasResponse && (m_MaxBytes < 0 || m_Response.LongLength <= m_MaxBytes);
                if (withinLimit)
                {
                    m_FileSystem.WriteAllBytes(m_DestinationPath, m_Response);
                    downloadedBytes = m_Response.LongLength;
                    isSuccess = true;
                }
                else
                {
                    errorMessage = hasResponse ? "response exceeds max bytes" : "response missing";
                }

                isDone = true;
            }

            return false;
        }

        /// <summary>不支持重置。</summary>
        public void Reset()
        {
            throw new NotSupportedException();
        }

        /// <summary>释放操作不删除已写入的模拟响应。</summary>
        public void Dispose()
        {
        }
    }
}
