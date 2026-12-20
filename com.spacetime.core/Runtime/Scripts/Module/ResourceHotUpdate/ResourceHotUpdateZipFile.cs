using System;
using System.IO;
using System.IO.Compression;
using System.Security;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 将单成员资源 ZIP 流式解压到指定临时文件，不信任压缩包内的其他路径。
    /// </summary>
    internal static class ResourceHotUpdateZipFile
    {
        /// <summary>
        /// 解压唯一预期成员并限制原始文件最大长度。
        /// </summary>
        /// <param name="zipPath">已下载且通过传输大小校验的 ZIP 路径。</param>
        /// <param name="expectedMemberName">必须匹配的唯一逻辑成员名。</param>
        /// <param name="maxBytes">允许解压出的最大原始字节数。</param>
        /// <param name="destinationPath">待写入的临时原始文件路径。</param>
        /// <param name="error">失败时返回协议或 I/O 错误。</param>
        /// <returns>成员完整且未超过上限时返回 <c>true</c>。</returns>
        internal static bool TryExtractSingleMemberToFile(
            string zipPath,
            string expectedMemberName,
            long maxBytes,
            string destinationPath,
            out ResourceHotUpdateError error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(zipPath) || string.IsNullOrWhiteSpace(destinationPath) || maxBytes <= 0)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "ZIP 解压参数非法");
                return false;
            }

            string parentDirectory = Path.GetDirectoryName(destinationPath);
            try
            {
                if (!string.IsNullOrEmpty(parentDirectory))
                {
                    Directory.CreateDirectory(parentDirectory);
                }

                if (File.Exists(destinationPath))
                {
                    File.Delete(destinationPath);
                }

                using (FileStream zipStream = File.OpenRead(zipPath))
                using (ZipArchive archive = new ZipArchive(zipStream, ZipArchiveMode.Read, false))
                {
                    bool hasExpectedEntry = archive.Entries.Count == 1 &&
                        archive.Entries[0].FullName == expectedMemberName && archive.Entries[0].Name.Length > 0;
                    if (!hasExpectedEntry)
                    {
                        error = new ResourceHotUpdateError(
                            ResourceHotUpdateErrorCode.InvalidZip,
                            "资源 ZIP 必须且只能包含预期逻辑成员");
                        return false;
                    }

                    ZipArchiveEntry entry = archive.Entries[0];
                    if (entry.Length > maxBytes)
                    {
                        error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidZip, "资源 ZIP 解压大小超过上限");
                        return false;
                    }

                    using (Stream source = entry.Open())
                    using (FileStream target = new FileStream(
                        destinationPath,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None))
                    {
                        byte[] buffer = new byte[1024 * 1024];
                        long totalBytes = 0;
                        while (true)
                        {
                            int readCount = source.Read(buffer, 0, buffer.Length);
                            if (readCount <= 0)
                            {
                                break;
                            }

                            totalBytes += readCount;
                            if (totalBytes > maxBytes)
                            {
                                error = new ResourceHotUpdateError(
                                    ResourceHotUpdateErrorCode.InvalidZip,
                                    "资源 ZIP 实际解压大小超过上限");
                                target.Close();
                                TryDeleteFile(destinationPath);
                                return false;
                            }

                            target.Write(buffer, 0, readCount);
                        }

                        target.Flush(true);
                    }
                }

                return true;
            }
            catch (InvalidDataException)
            {
                TryDeleteFile(destinationPath);
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidZip, "资源 ZIP 结构或校验和非法");
                return false;
            }
            catch (IOException)
            {
                TryDeleteFile(destinationPath);
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.IoError, "资源 ZIP 解压写入失败");
                return false;
            }
            catch (NotSupportedException)
            {
                TryDeleteFile(destinationPath);
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidZip, "资源 ZIP 使用不支持的压缩方式");
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                TryDeleteFile(destinationPath);
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.IoError, "资源 ZIP 解压缺少文件访问权限");
                return false;
            }
            catch (SecurityException)
            {
                TryDeleteFile(destinationPath);
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.IoError, "资源 ZIP 解压被系统安全策略拒绝");
                return false;
            }
            catch (ArgumentException)
            {
                TryDeleteFile(destinationPath);
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidZip, "资源 ZIP 路径参数非法");
                return false;
            }
        }

        /// <summary>解压失败后尽力清理临时输出文件。</summary>
        /// <param name="path">待删除的临时文件绝对路径。</param>
        static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
                // 保留原始解压错误。
            }
            catch (UnauthorizedAccessException)
            {
                // 保留原始解压错误。
            }
            catch (SecurityException)
            {
                // 保留原始解压错误。
            }
        }
    }
}
