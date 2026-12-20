using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 资源热更协议公开入口，集中提供入口、完整清单、本地清单和 ZIP 的严格解析。
    /// </summary>
    public static class ResourceHotUpdateProtocol
    {
        /// <summary>入口 JSON 允许的最大字节数。</summary>
        const int k_MaxEntryBytes = 64 * 1024;

        /// <summary>完整或本地清单文本允许的最大字节数。</summary>
        const int k_MaxManifestBytes = 64 * 1024 * 1024;

        /// <summary>服务端清单 ZIP 压缩包允许的最大字节数。</summary>
        const int k_MaxManifestZipBytes = 64 * 1024 * 1024;

        /// <summary>服务端清单 ZIP 内唯一成员名称。</summary>
        const string k_ManifestZipMemberName = "file_list.txt";

        /// <summary>
        /// 严格解析 VersionEntry JSON。
        /// </summary>
        /// <param name="data">入口原始字节。</param>
        /// <param name="entry">成功时返回入口对象。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>入口满足当前协议时返回 <c>true</c>。</returns>
        public static bool TryParseVersionEntry(
            byte[] data,
            out ResourceVersionEntry entry,
            out ResourceHotUpdateError error)
        {
            entry = null;
            bool decoded = ResourceProtocolEncoding.TryDecodeUtf8(
                data,
                k_MaxEntryBytes,
                "VersionEntry",
                out string text,
                out error);
            if (!decoded)
            {
                return false;
            }

            ResourceEntryJsonParser parser = new ResourceEntryJsonParser();
            bool parsed = parser.TryParse(text, out entry, out error);
            return parsed;
        }

        /// <summary>
        /// 严格解析服务端完整六字段清单文本。
        /// </summary>
        /// <param name="data">清单文本 UTF-8 字节。</param>
        /// <param name="expectedFileListNo">入口指定的当前清单版本。</param>
        /// <param name="manifest">成功时返回完整清单。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>所有记录通过当前协议校验时返回 <c>true</c>。</returns>
        public static bool TryParseServerManifest(
            byte[] data,
            int expectedFileListNo,
            out ResourceServerManifest manifest,
            out ResourceHotUpdateError error)
        {
            manifest = null;
            error = null;
            if (expectedFileListNo <= 0)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    "expectedFileListNo 必须为正 Int32");
                return false;
            }

            bool parsed = TryParseManifestText(
                data,
                expectedFileListNo,
                true,
                false,
                out ResourceFileList files,
                out error);
            if (!parsed)
            {
                return false;
            }

            manifest = new ResourceServerManifest(expectedFileListNo, files);
            return true;
        }

        /// <summary>
        /// 解析服务端 version_N/file_list.txt.zip 的唯一清单成员。
        /// </summary>
        /// <param name="zipBytes">清单 ZIP 原始字节。</param>
        /// <param name="expectedFileListNo">入口指定的当前清单版本。</param>
        /// <param name="manifest">成功时返回完整清单。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>ZIP 与清单都满足协议时返回 <c>true</c>。</returns>
        public static bool TryParseManifestZip(
            byte[] zipBytes,
            int expectedFileListNo,
            out ResourceServerManifest manifest,
            out ResourceHotUpdateError error)
        {
            manifest = null;
            error = null;
            bool readEntry = TryReadSingleZipEntry(
                zipBytes,
                k_ManifestZipMemberName,
                k_MaxManifestZipBytes,
                out byte[] manifestBytes,
                out error);
            if (!readEntry)
            {
                return false;
            }

            bool parsed = TryParseServerManifest(manifestBytes, expectedFileListNo, out manifest, out error);
            return parsed;
        }

        /// <summary>
        /// 解析 APK 或 IPA 内生成的包内清单。
        /// </summary>
        /// <param name="data">internal_file_list.txt 字节。</param>
        /// <param name="files">成功时返回包内资源集合。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>清单合法且文件名唯一时返回 <c>true</c>。</returns>
        public static bool TryParseInternalFileList(
            byte[] data,
            out ResourceFileList files,
            out ResourceHotUpdateError error)
        {
            bool parsed = TryParseManifestText(data, 0, false, false, out files, out error);
            return parsed;
        }

        /// <summary>
        /// 解析外存追加日志；同一路径后出现的完整记录覆盖先前记录。
        /// </summary>
        /// <param name="data">external_file_list.txt 字节。</param>
        /// <param name="files">成功时返回去重且排序后的外存集合。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>所有行合法时返回 <c>true</c>。</returns>
        public static bool TryParseExternalFileList(
            byte[] data,
            out ResourceFileList files,
            out ResourceHotUpdateError error)
        {
            bool parsed = TryParseManifestText(data, 0, false, true, out files, out error);
            return parsed;
        }

        /// <summary>
        /// 序列化文件清单；外存整理时启用按逻辑路径排序。
        /// </summary>
        /// <param name="files">待序列化集合。</param>
        /// <param name="sortByName">是否按逻辑路径稳定排序。</param>
        /// <param name="data">成功时返回 UTF-8 字节。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>集合有效时返回 <c>true</c>。</returns>
        public static bool TrySerializeFileList(
            ResourceFileList files,
            bool sortByName,
            out byte[] data,
            out ResourceHotUpdateError error)
        {
            bool serialized = ResourceManifestParser.TrySerialize(files, sortByName, out data, out error);
            return serialized;
        }

        /// <summary>
        /// 将入口基础地址和资源相对 URL 组合为完整下载地址。
        /// </summary>
        /// <param name="entry">已校验的 VersionEntry。</param>
        /// <param name="fileInfo">已校验的资源记录。</param>
        /// <param name="url">成功时返回完整 HTTP 或 HTTPS 地址。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>组合地址合法时返回 <c>true</c>。</returns>
        public static bool TryBuildFileUrl(
            ResourceVersionEntry entry,
            ResourceFileInfo fileInfo,
            out string url,
            out ResourceHotUpdateError error)
        {
            url = null;
            error = null;
            if (entry == null || fileInfo == null)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "入口或资源记录为空引用");
                return false;
            }

            string baseUrl = entry.fileListBaseUrl.TrimEnd('/');
            bool hasValidBase = Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri parsedBase) &&
                (parsedBase.Scheme == Uri.UriSchemeHttp || parsedBase.Scheme == Uri.UriSchemeHttps);
            if (!hasValidBase)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidFileListBaseUrl,
                    "入口 file_list_base_url 无法生成下载地址");
                return false;
            }

            string combinedUrl = string.Format(CultureInfo.InvariantCulture, "{0}/{1}", baseUrl, fileInfo.fileUrl);
            bool hasValidResult = Uri.TryCreate(combinedUrl, UriKind.Absolute, out Uri parsedResult) &&
                !string.IsNullOrEmpty(parsedResult.Host);
            if (!hasValidResult)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidPath, "资源完整下载地址非法");
                return false;
            }

            url = combinedUrl;
            return true;
        }

        /// <summary>
        /// 严格解码并解析六字段清单文本。
        /// </summary>
        /// <param name="data">UTF-8 清单字节。</param>
        /// <param name="expectedFileListNo">服务端顶层版本，本地清单传 0。</param>
        /// <param name="requireExpectedVersion">是否应用顶层版本上限。</param>
        /// <param name="allowDuplicateLastWins">是否允许重复文件名后出现者覆盖。</param>
        /// <param name="files">成功时返回集合。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>文本与全部记录合法时返回 <c>true</c>。</returns>
        static bool TryParseManifestText(
            byte[] data,
            int expectedFileListNo,
            bool requireExpectedVersion,
            bool allowDuplicateLastWins,
            out ResourceFileList files,
            out ResourceHotUpdateError error)
        {
            files = null;
            bool decoded = ResourceProtocolEncoding.TryDecodeUtf8(
                data,
                k_MaxManifestBytes,
                "文件清单",
                out string text,
                out error);
            if (!decoded)
            {
                return false;
            }

            bool parsed = ResourceManifestParser.TryParse(
                text,
                expectedFileListNo,
                requireExpectedVersion,
                allowDuplicateLastWins,
                out files,
                out error);
            return parsed;
        }

        /// <summary>
        /// 读取只包含指定唯一成员的 ZIP，并限制压缩包与解压字节大小。
        /// </summary>
        /// <param name="zipBytes">ZIP 原始字节。</param>
        /// <param name="expectedMemberName">必须存在的唯一成员名。</param>
        /// <param name="maxBytes">解压成员允许的最大字节数。</param>
        /// <param name="entryBytes">成功时返回成员字节。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>ZIP 结构和成员均合法时返回 <c>true</c>。</returns>
        static bool TryReadSingleZipEntry(
            byte[] zipBytes,
            string expectedMemberName,
            int maxBytes,
            out byte[] entryBytes,
            out ResourceHotUpdateError error)
        {
            entryBytes = null;
            error = null;
            if (zipBytes == null || zipBytes.Length == 0 || zipBytes.Length > k_MaxManifestZipBytes)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidZip, "清单 ZIP 为空或超过大小上限");
                return false;
            }

            try
            {
                using (MemoryStream zipStream = new MemoryStream(zipBytes, false))
                using (ZipArchive archive = new ZipArchive(zipStream, ZipArchiveMode.Read, false))
                {
                    bool hasSingleExpectedEntry = archive.Entries.Count == 1 &&
                        archive.Entries[0].FullName == expectedMemberName && archive.Entries[0].Length <= maxBytes;
                    if (!hasSingleExpectedEntry)
                    {
                        error = new ResourceHotUpdateError(
                            ResourceHotUpdateErrorCode.InvalidZip,
                            "清单 ZIP 必须且只能包含指定文件并满足大小上限");
                        return false;
                    }

                    using (Stream memberStream = archive.Entries[0].Open())
                    {
                        byte[] bytes = ReadStreamWithLimit(memberStream, maxBytes);
                        if (bytes == null)
                        {
                            error = new ResourceHotUpdateError(
                                ResourceHotUpdateErrorCode.InvalidZip,
                                "清单 ZIP 成员超过大小上限");
                            return false;
                        }

                        entryBytes = bytes;
                        return true;
                    }
                }
            }
            catch (InvalidDataException)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidZip, "清单 ZIP 结构非法");
                return false;
            }
            catch (IOException)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidZip, "清单 ZIP 读取失败");
                return false;
            }
            catch (NotSupportedException)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidZip, "清单 ZIP 使用不支持的压缩方式");
                return false;
            }
        }

        /// <summary>
        /// 从流读取不超过上限的全部字节，超限时返回 null。
        /// </summary>
        /// <param name="stream">待读取流。</param>
        /// <param name="maxBytes">允许的最大字节数。</param>
        /// <returns>完整字节；超限或读取失败时返回 null。</returns>
        static byte[] ReadStreamWithLimit(Stream stream, int maxBytes)
        {
            using (MemoryStream output = new MemoryStream())
            {
                byte[] buffer = new byte[8192];
                int totalBytes = 0;
                while (true)
                {
                    int readCount = stream.Read(buffer, 0, buffer.Length);
                    if (readCount <= 0)
                    {
                        byte[] data = output.ToArray();
                        return data;
                    }

                    totalBytes += readCount;
                    if (totalBytes > maxBytes)
                    {
                        return null;
                    }

                    output.Write(buffer, 0, readCount);
                }
            }
        }
    }
}
