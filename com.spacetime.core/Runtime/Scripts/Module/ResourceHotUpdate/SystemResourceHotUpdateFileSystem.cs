using System;
using System.IO;
using System.Security;
using System.Security.Cryptography;
using System.Text;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 基于 System.IO 的默认文件适配器，供 Editor 测试和普通持久化目录使用。
    /// </summary>
    public sealed class SystemResourceHotUpdateFileSystem : IResourceHotUpdateFileSystem
    {
        /// <summary>MD5 文本的小写十六进制字符表。</summary>
        const string k_HexDigits = "0123456789abcdef";

        /// <summary>
        /// 判断目标普通文件是否存在。
        /// </summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>文件存在时返回 <c>true</c>。</returns>
        public bool FileExists(string fullPath)
        {
            bool exists = File.Exists(fullPath);
            return exists;
        }

        /// <summary>
        /// 创建目录及所有缺失父目录。
        /// </summary>
        /// <param name="fullDirectoryPath">绝对目录路径。</param>
        public void CreateDirectory(string fullDirectoryPath)
        {
            Directory.CreateDirectory(fullDirectoryPath);
        }

        /// <summary>
        /// 读取文件全部字节。
        /// </summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>文件字节。</returns>
        public byte[] ReadAllBytes(string fullPath)
        {
            byte[] data = File.ReadAllBytes(fullPath);
            return data;
        }

        /// <summary>
        /// 覆盖写入文件全部字节。
        /// </summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <param name="data">待写入字节。</param>
        public void WriteAllBytes(string fullPath, byte[] data)
        {
            File.WriteAllBytes(fullPath, data);
        }

        /// <summary>
        /// 追加字节并在返回前刷新文件流。
        /// </summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <param name="data">待追加字节。</param>
        public void AppendAllBytes(string fullPath, byte[] data)
        {
            using (FileStream stream = new FileStream(fullPath, FileMode.Append, FileAccess.Write, FileShare.Read))
            {
                stream.Write(data, 0, data.Length);
                stream.Flush(true);
            }
        }

        /// <summary>
        /// 用同目录临时文件覆盖正式文件。
        /// </summary>
        /// <param name="sourcePath">临时文件绝对路径。</param>
        /// <param name="destinationPath">正式文件绝对路径。</param>
        public void ReplaceFile(string sourcePath, string destinationPath)
        {
            bool hasDestination = File.Exists(destinationPath);
            if (!hasDestination)
            {
                File.Move(sourcePath, destinationPath);
                return;
            }

            File.Replace(sourcePath, destinationPath, null);
        }

        /// <summary>
        /// 复制源文件到目标临时位置并覆盖旧残留。
        /// </summary>
        /// <param name="sourcePath">源文件绝对路径。</param>
        /// <param name="destinationPath">目标文件绝对路径。</param>
        public void CopyFile(string sourcePath, string destinationPath)
        {
            File.Copy(sourcePath, destinationPath, true);
        }

        /// <summary>
        /// 删除指定普通文件。
        /// </summary>
        /// <param name="fullPath">绝对文件路径。</param>
        public void DeleteFile(string fullPath)
        {
            File.Delete(fullPath);
        }

        /// <summary>
        /// 查询文件字节长度。
        /// </summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>文件长度。</returns>
        public long GetFileLength(string fullPath)
        {
            FileInfo info = new FileInfo(fullPath);
            long length = info.Length;
            return length;
        }

        /// <summary>
        /// 流式计算文件 MD5 并编码为 32 位小写十六进制文本。
        /// </summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>小写 MD5 文本。</returns>
        public string ComputeMd5(string fullPath)
        {
            byte[] hash;
            using (FileStream stream = File.OpenRead(fullPath))
            using (MD5 algorithm = MD5.Create())
            {
                hash = algorithm.ComputeHash(stream);
            }

            StringBuilder builder = new StringBuilder(32);
            for (int index = 0; index < hash.Length; ++index)
            {
                byte value = hash[index];
                builder.Append(k_HexDigits[value >> 4]);
                builder.Append(k_HexDigits[value & 0x0F]);
            }

            string md5 = builder.ToString();
            return md5;
        }

        /// <summary>
        /// 逐级检查根目录及目标已存在组件，拒绝符号链接和重解析点逃逸。
        /// </summary>
        /// <param name="rootDirectory">资源配置根目录绝对路径。</param>
        /// <param name="fullPath">待检查目标绝对路径。</param>
        /// <param name="errorMessage">失败时返回路径检查说明。</param>
        /// <returns>现有路径组件全部为普通目录或文件时返回 <c>true</c>。</returns>
        public bool IsPathResolutionSafe(string rootDirectory, string fullPath, out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                string normalizedRoot = Path.GetFullPath(rootDirectory);
                string normalizedTarget = Path.GetFullPath(fullPath);
                string separator = Path.DirectorySeparatorChar.ToString();
                string trimmedRoot = normalizedRoot.TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar);
                string rootPrefix = trimmedRoot + separator;
                StringComparison comparison = Path.DirectorySeparatorChar == '\\'
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal;
                bool isInsideRoot = normalizedTarget.StartsWith(rootPrefix, comparison);
                if (!isInsideRoot)
                {
                    errorMessage = "目标路径不在配置根目录内";
                    return false;
                }

                string relativePath = normalizedTarget.Substring(rootPrefix.Length);
                string currentPath = trimmedRoot;
                bool hasRoot = Directory.Exists(currentPath) || File.Exists(currentPath);
                if (hasRoot && IsReparsePoint(currentPath))
                {
                    errorMessage = "配置根目录不能是符号链接或重解析点";
                    return false;
                }

                string[] segments = relativePath.Split(Path.DirectorySeparatorChar);
                for (int index = 0; index < segments.Length; ++index)
                {
                    currentPath = Path.Combine(currentPath, segments[index]);
                    bool exists = Directory.Exists(currentPath) || File.Exists(currentPath);
                    if (!exists)
                    {
                        break;
                    }

                    if (IsReparsePoint(currentPath))
                    {
                        errorMessage = "目标路径包含符号链接或重解析点";
                        return false;
                    }
                }

                return true;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                errorMessage = "无法检查目标路径的链接状态";
                return false;
            }
        }

        /// <summary>
        /// 判断现有文件或目录是否为符号链接或重解析点。
        /// </summary>
        /// <param name="path">已存在的绝对路径。</param>
        /// <returns>带重解析点属性时返回 <c>true</c>。</returns>
        static bool IsReparsePoint(string path)
        {
            FileAttributes attributes = File.GetAttributes(path);
            bool isReparsePoint = (attributes & FileAttributes.ReparsePoint) != 0;
            return isReparsePoint;
        }

        /// <summary>
        /// 判断异常是否属于可通过错误对象返回的文件系统失败。
        /// </summary>
        /// <param name="exception">捕获到的异常。</param>
        /// <returns>属于文件路径、权限或 I/O 失败时返回 <c>true</c>。</returns>
        static bool IsFileSystemException(Exception exception)
        {
            bool isFileSystemFailure = exception is IOException || exception is UnauthorizedAccessException ||
                exception is ArgumentException || exception is NotSupportedException ||
                exception is SecurityException;
            return isFileSystemFailure;
        }
    }
}
