using System;
using System.IO;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using ST.Core.Native;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 微信小游戏资源热更文件适配器，通过微信用户文件系统执行同步读写与单文件事务。
    /// </summary>
    public sealed class WeChatResourceHotUpdateFileSystem : IResourceHotUpdateFileSystem
    {
        /// <summary>MD5 文本的小写十六进制字符表。</summary>
        const string k_HexDigits = "0123456789abcdef";

        /// <summary>判断微信用户文件是否存在。</summary>
        /// <param name="fullPath">微信虚拟根下的绝对路径。</param>
        /// <returns>文件存在时返回 true。</returns>
        public bool FileExists(string fullPath)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            bool exists = WeChatNative.FileExists(fullPath);
            return exists;
#else
            throw CreateUnsupportedException();
#endif
        }

        /// <summary>在微信用户文件系统中创建目录。</summary>
        /// <param name="fullDirectoryPath">微信虚拟根下的绝对目录路径。</param>
        public void CreateDirectory(string fullDirectoryPath)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WeChatNative.CreateDirectory(fullDirectoryPath);
#else
            throw CreateUnsupportedException();
#endif
        }

        /// <summary>读取微信用户文件全部字节。</summary>
        /// <param name="fullPath">微信虚拟根下的绝对文件路径。</param>
        /// <returns>文件字节。</returns>
        public byte[] ReadAllBytes(string fullPath)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            byte[] data = WeChatNative.ReadAllBytes(fullPath);
            return data;
#else
            throw CreateUnsupportedException();
#endif
        }

        /// <summary>覆盖写入微信用户文件。</summary>
        /// <param name="fullPath">微信虚拟根下的绝对文件路径。</param>
        /// <param name="data">待写入字节。</param>
        public void WriteAllBytes(string fullPath, byte[] data)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WeChatNative.WriteAllBytes(fullPath, data);
#else
            throw CreateUnsupportedException();
#endif
        }

        /// <summary>向微信用户文件尾部追加字节。</summary>
        /// <param name="fullPath">微信虚拟根下的绝对文件路径。</param>
        /// <param name="data">待追加字节。</param>
        public void AppendAllBytes(string fullPath, byte[] data)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WeChatNative.AppendAllBytes(fullPath, data);
#else
            throw CreateUnsupportedException();
#endif
        }

        /// <summary>用同目录临时文件替换正式微信用户文件。</summary>
        /// <param name="sourcePath">源临时文件路径。</param>
        /// <param name="destinationPath">正式文件路径。</param>
        public void ReplaceFile(string sourcePath, string destinationPath)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WeChatNative.ReplaceFile(sourcePath, destinationPath);
#else
            throw CreateUnsupportedException();
#endif
        }

        /// <summary>复制微信用户文件并覆盖目标。</summary>
        /// <param name="sourcePath">源文件路径。</param>
        /// <param name="destinationPath">目标文件路径。</param>
        public void CopyFile(string sourcePath, string destinationPath)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WeChatNative.CopyFile(sourcePath, destinationPath);
#else
            throw CreateUnsupportedException();
#endif
        }

        /// <summary>删除微信用户文件。</summary>
        /// <param name="fullPath">微信虚拟根下的绝对文件路径。</param>
        public void DeleteFile(string fullPath)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WeChatNative.DeleteFile(fullPath);
#else
            throw CreateUnsupportedException();
#endif
        }

        /// <summary>查询微信用户文件字节长度。</summary>
        /// <param name="fullPath">微信虚拟根下的绝对文件路径。</param>
        /// <returns>文件长度。</returns>
        public long GetFileLength(string fullPath)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            long length = WeChatNative.GetFileLength(fullPath);
            return length;
#else
            throw CreateUnsupportedException();
#endif
        }

        /// <summary>同步计算微信用户文件 MD5 并返回小写十六进制文本。</summary>
        /// <param name="fullPath">微信虚拟根下的绝对文件路径。</param>
        /// <returns>32 位小写 MD5 文本。</returns>
        public string ComputeMd5(string fullPath)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            byte[] content = WeChatNative.ReadAllBytes(fullPath);
            byte[] hash;
            using (MD5 algorithm = MD5.Create())
            {
                hash = algorithm.ComputeHash(content);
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
#else
            throw CreateUnsupportedException();
#endif
        }

        /// <summary>校验微信虚拟路径位于配置根内；微信文件系统不存在符号链接。</summary>
        /// <param name="rootDirectory">资源配置根目录。</param>
        /// <param name="fullPath">待检查绝对路径。</param>
        /// <param name="errorMessage">失败时返回说明。</param>
        /// <returns>路径位于同一微信虚拟根内时返回 true。</returns>
        public bool IsPathResolutionSafe(
            string rootDirectory,
            string fullPath,
            out string errorMessage)
        {
            errorMessage = string.Empty;
#if UNITY_WEBGL && !UNITY_EDITOR
            bool rootsAreVirtual = WeChatNative.IsVirtualPath(rootDirectory) &&
                WeChatNative.IsVirtualPath(fullPath);
            if (!rootsAreVirtual)
            {
                errorMessage = "微信资源路径不在虚拟持久化根目录内";
                return false;
            }

            try
            {
                string normalizedRoot = Path.GetFullPath(rootDirectory);
                string normalizedTarget = Path.GetFullPath(fullPath);
                string separator = Path.DirectorySeparatorChar.ToString();
                string trimmedRoot = normalizedRoot.TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar);
                string rootPrefix = trimmedRoot + separator;
                bool isInsideRoot = normalizedTarget.StartsWith(rootPrefix, StringComparison.Ordinal);
                if (!isInsideRoot)
                {
                    errorMessage = "目标路径不在配置根目录内";
                    return false;
                }

                return true;
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                errorMessage = "无法检查微信资源路径格式";
                return false;
            }
#else
            errorMessage = "WeChatResourceHotUpdateFileSystem 仅支持微信小游戏";
            return false;
#endif
        }

        /// <summary>创建非微信环境调用时的平台不支持异常。</summary>
        /// <returns>平台不支持异常。</returns>
        static PlatformNotSupportedException CreateUnsupportedException()
        {
            PlatformNotSupportedException exception = new PlatformNotSupportedException(
                "WeChatResourceHotUpdateFileSystem 仅支持微信小游戏");
            return exception;
        }

        /// <summary>判断异常是否属于文件系统路径或 I/O 失败。</summary>
        /// <param name="exception">捕获到的异常。</param>
        /// <returns>属于文件路径、权限或 I/O 失败时返回 true。</returns>
        static bool IsFileSystemException(Exception exception)
        {
            bool isFileSystemFailure = exception is IOException || exception is UnauthorizedAccessException ||
                exception is ArgumentException || exception is NotSupportedException || exception is SecurityException;
            return isFileSystemFailure;
        }
    }
}
