using System;
using System.Collections.Generic;
using System.Text;
using System.Globalization;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 六字段清单文本的严格解析与确定性序列化实现。
    /// </summary>
    internal static class ResourceManifestParser
    {
        /// <summary>清单每行的字段数量。</summary>
        const int k_FieldCount = 6;

        /// <summary>
        /// 解析完整清单文本。
        /// </summary>
        /// <param name="text">严格解码后的清单文本。</param>
        /// <param name="expectedFileListNo">服务端清单要求的顶层版本；本地清单传 0。</param>
        /// <param name="requireExpectedVersion">是否应用顶层版本上限。</param>
        /// <param name="allowDuplicateLastWins">是否允许同名记录后出现者覆盖，供外存追加日志使用。</param>
        /// <param name="files">成功时返回资源集合。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>全部行合法时返回 <c>true</c>。</returns>
        internal static bool TryParse(
            string text,
            int expectedFileListNo,
            bool requireExpectedVersion,
            bool allowDuplicateLastWins,
            out ResourceFileList files,
            out ResourceHotUpdateError error)
        {
            files = null;
            error = null;
            if (text == null)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "清单文本为空引用");
                return false;
            }

            if (text.Length == 0)
            {
                files = new ResourceFileList();
                return true;
            }

            if (text[text.Length - 1] != '\n')
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidEncoding, "非空清单必须以 LF 结束");
                return false;
            }

            if (text.IndexOf('\r') >= 0)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidEncoding, "清单不得包含 CR 或混合换行");
                return false;
            }

            Dictionary<string, ResourceFileInfo> rowsByName =
                new Dictionary<string, ResourceFileInfo>(StringComparer.Ordinal);
            List<string> orderedNames = new List<string>();
            ParamReader lineReader = default(ParamReader);
            lineReader.SetStr(text, '\n');
            int segmentCount = lineReader.Count();
            int lineCount = segmentCount - 1;
            for (int lineNumber = 1; lineNumber <= lineCount; ++lineNumber)
            {
                bool hasLine = lineReader.ReadSegment(out int lineStart, out int lineLength);
                if (!hasLine)
                {
                    error = CreateLineError(
                        ResourceHotUpdateErrorCode.InvalidManifest,
                        lineNumber,
                        "无法读取清单行范围");
                    return false;
                }

                bool parsedRow = TryParseRow(
                    text,
                    lineStart,
                    lineLength,
                    lineNumber,
                    expectedFileListNo,
                    requireExpectedVersion,
                    out ResourceFileInfo row,
                    out error);
                if (!parsedRow)
                {
                    return false;
                }

                bool hasOldRow = rowsByName.TryGetValue(row.name, out ResourceFileInfo oldRow);
                if (hasOldRow && !allowDuplicateLastWins)
                {
                    error = CreateLineError(ResourceHotUpdateErrorCode.DuplicateFile, lineNumber, "逻辑文件名重复");
                    return false;
                }

                if (!hasOldRow)
                {
                    orderedNames.Add(row.name);
                }
                else if (allowDuplicateLastWins)
                {
                    orderedNames.Remove(row.name);
                    orderedNames.Add(row.name);
                }

                rowsByName[row.name] = row;
            }

            ResourceFileList parsedFiles = new ResourceFileList();
            bool built = TryBuildFileList(
                rowsByName,
                orderedNames,
                allowDuplicateLastWins,
                parsedFiles,
                out error);
            if (!built)
            {
                return false;
            }

            files = parsedFiles;
            return true;
        }

        /// <summary>
        /// 将已解析的唯一记录装入集合，并校验不同记录不得映射到同一对象位置。
        /// </summary>
        /// <param name="rowsByName">按文件名索引的记录。</param>
        /// <param name="orderedNames">服务器清单顺序或外存最后出现顺序。</param>
        /// <param name="sortByName">是否按文件名整理，外存集合使用稳定排序。</param>
        /// <param name="files">待填充集合。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>记录集合合法时返回 <c>true</c>。</returns>
        static bool TryBuildFileList(
            Dictionary<string, ResourceFileInfo> rowsByName,
            List<string> orderedNames,
            bool sortByName,
            ResourceFileList files,
            out ResourceHotUpdateError error)
        {
            error = null;
            if (sortByName)
            {
                orderedNames.Sort(StringComparer.Ordinal);
            }

            HashSet<string> objectLocations = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < orderedNames.Count; ++index)
            {
                ResourceFileInfo row = rowsByName[orderedNames[index]];
                string transferPath = row.isCompressed ? row.name + ".zip" : row.name;
                string objectLocation = string.Format(
                    CultureInfo.InvariantCulture,
                    "version_{0}/{1}",
                    row.fileVersion,
                    transferPath);
                bool addedLocation = objectLocations.Add(objectLocation);
                if (!addedLocation)
                {
                    error = new ResourceHotUpdateError(
                        ResourceHotUpdateErrorCode.DuplicateObject,
                        "多条清单记录映射到同一对象位置 " + objectLocation);
                    return false;
                }

                files.AddParsed(row);
            }

            return true;
        }

        /// <summary>
        /// 解析一行六字段记录并验证 URL 与行版本、逻辑路径严格匹配。
        /// </summary>
        /// <param name="line">不含换行的原始行。</param>
        /// <param name="lineNumber">用于错误定位的行号。</param>
        /// <param name="expectedFileListNo">服务端顶层版本；本地记录传 0。</param>
        /// <param name="requireExpectedVersion">是否校验行版本不超过顶层。</param>
        /// <param name="fileInfo">成功时返回资源记录。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>六字段都合法时返回 <c>true</c>。</returns>
        internal static bool TryParseRow(
            string line,
            int lineNumber,
            int expectedFileListNo,
            bool requireExpectedVersion,
            out ResourceFileInfo fileInfo,
            out ResourceHotUpdateError error)
        {
            bool isNull = line == null;
            if (isNull)
            {
                fileInfo = null;
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    "清单行为空引用",
                    lineNumber);
                return false;
            }

            bool parsed = TryParseRow(
                line,
                0,
                line.Length,
                lineNumber,
                expectedFileListNo,
                requireExpectedVersion,
                out fileInfo,
                out error);
            return parsed;
        }

        /// <summary>
        /// 从源文本指定区间解析一行六字段记录，不为行和数值字段创建临时字符串。
        /// </summary>
        /// <param name="source">包含该行的完整清单文本。</param>
        /// <param name="sourceStart">该行在源文本中的起始索引。</param>
        /// <param name="sourceLength">该行长度，不包含换行符。</param>
        /// <param name="lineNumber">用于错误定位的行号。</param>
        /// <param name="expectedFileListNo">服务端顶层版本；本地记录传 0。</param>
        /// <param name="requireExpectedVersion">是否校验行版本不超过顶层。</param>
        /// <param name="fileInfo">成功时返回资源记录。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>六字段都合法时返回 <c>true</c>。</returns>
        internal static bool TryParseRow(
            string source,
            int sourceStart,
            int sourceLength,
            int lineNumber,
            int expectedFileListNo,
            bool requireExpectedVersion,
            out ResourceFileInfo fileInfo,
            out ResourceHotUpdateError error)
        {
            fileInfo = null;
            error = null;
            ParamReader reader = default(ParamReader);
            reader.SetStr(source, sourceStart, sourceLength, '\t');
            int fieldCount = reader.Count();
            if (fieldCount != k_FieldCount)
            {
                error = CreateLineError(ResourceHotUpdateErrorCode.InvalidManifest, lineNumber, "清单行必须恰有六个字段");
                return false;
            }

            bool hasName = reader.TryReadSpan(out ReadOnlySpan<char> nameSpan);
            bool hasVersion = reader.TryReadSpan(out ReadOnlySpan<char> versionSpan);
            bool hasSize = reader.TryReadSpan(out ReadOnlySpan<char> sizeSpan);
            bool hasMd5 = reader.TryReadSpan(out ReadOnlySpan<char> md5Span);
            bool hasUrl = reader.TryReadSpan(out ReadOnlySpan<char> urlSpan);
            bool hasSubpack = reader.TryReadSpan(out ReadOnlySpan<char> subpackSpan);
            bool allFieldsRead = hasName && hasVersion && hasSize && hasMd5 && hasUrl && hasSubpack;
            if (!allFieldsRead)
            {
                error = CreateLineError(ResourceHotUpdateErrorCode.InvalidManifest, lineNumber, "无法读取完整六字段");
                return false;
            }

            bool validPath = ResourceProtocolEncoding.TryValidateLogicalPath(nameSpan, out error);
            if (!validPath)
            {
                error = CreateLineError(ResourceHotUpdateErrorCode.InvalidPath, lineNumber, error.message);
                return false;
            }

            bool validVersion = ResourceProtocolEncoding.TryParsePositiveInt32(versionSpan, out int fileVersion);
            bool versionInRange = validVersion && (!requireExpectedVersion || fileVersion <= expectedFileListNo);
            if (!versionInRange)
            {
                error = CreateLineError(
                    ResourceHotUpdateErrorCode.InvalidManifest,
                    lineNumber,
                    "file_version 必须为正 Int32 且不得大于清单 FileListNo");
                return false;
            }

            bool validSize = ResourceProtocolEncoding.TryParseNonNegativeInt32(sizeSpan, out int fileSize);
            if (!validSize)
            {
                error = CreateLineError(
                    ResourceHotUpdateErrorCode.InvalidManifest,
                    lineNumber,
                    "file_size 必须为非负 Int32");
                return false;
            }

            bool validMd5 = ResourceProtocolEncoding.IsLowerMd5(md5Span);
            if (!validMd5)
            {
                error = CreateLineError(
                    ResourceHotUpdateErrorCode.InvalidManifest,
                    lineNumber,
                    "file_md5 必须为 32 位小写十六进制");
                return false;
            }

            bool isUrlTextValid = urlSpan.Length > 0 && !ResourceProtocolEncoding.ContainsControl(urlSpan);
            if (!isUrlTextValid)
            {
                error = CreateLineError(ResourceHotUpdateErrorCode.InvalidPath, lineNumber, "file_url 为空或包含控制字符");
                return false;
            }

            bool validSubpack = ResourceProtocolEncoding.TryParseNonNegativeInt32(subpackSpan, out int subpackId);
            if (!validSubpack || subpackId != 0)
            {
                error = CreateLineError(
                    ResourceHotUpdateErrorCode.UnsupportedSubpack,
                    lineNumber,
                    "当前资源热更不支持子包，FileSubpackID 必须为 0");
                return false;
            }

            string fileName = nameSpan.ToString();
            string fileMd5 = md5Span.ToString();
            string fileUrl = urlSpan.ToString();
            bool validUrl = ValidateFileUrl(fileName, fileVersion, fileUrl, out bool isCompressed);
            if (!validUrl)
            {
                error = CreateLineError(
                    ResourceHotUpdateErrorCode.InvalidPath,
                    lineNumber,
                    "file_url 必须位于该行 file_version 对应目录并匹配逻辑路径");
                return false;
            }

            fileInfo = new ResourceFileInfo(
                fileName,
                fileVersion,
                fileSize,
                fileMd5,
                fileUrl,
                subpackId,
                isCompressed);
            return true;
        }

        /// <summary>
        /// 校验对象地址位于当前行版本目录并匹配原始或压缩逻辑路径。
        /// </summary>
        /// <param name="fileName">已校验的逻辑路径。</param>
        /// <param name="fileVersion">已校验的行版本。</param>
        /// <param name="fileUrl">清单声明的对象地址。</param>
        /// <param name="isCompressed">成功时返回该对象是否为压缩传输。</param>
        /// <returns>地址严格匹配时返回 <c>true</c>。</returns>
        static bool ValidateFileUrl(
            string fileName,
            int fileVersion,
            string fileUrl,
            out bool isCompressed)
        {
            string versionDirectory = "version_" + fileVersion;
            string escapedPath = ResourceProtocolEncoding.EscapePath(fileName);
            string rawUrl = string.Format(CultureInfo.InvariantCulture, "{0}/{1}", versionDirectory, escapedPath);
            string compressedUrl = rawUrl + ".zip";
            bool isRawUrl = fileUrl == rawUrl;
            bool isCompressedUrl = fileUrl == compressedUrl;
            isCompressed = isCompressedUrl && !isRawUrl;
            bool matches = isRawUrl || isCompressedUrl;
            return matches;
        }

        /// <summary>
        /// 将文件记录集合确定性序列化为 UTF-8 六字段文本。
        /// </summary>
        /// <param name="files">待序列化记录集合。</param>
        /// <param name="sortByName">是否按逻辑路径排序，外存清单整理时启用。</param>
        /// <param name="data">成功时返回 UTF-8 字节。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>集合有效时返回 <c>true</c>。</returns>
        internal static bool TrySerialize(
            ResourceFileList files,
            bool sortByName,
            out byte[] data,
            out ResourceHotUpdateError error)
        {
            data = null;
            error = null;
            if (files == null)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "待序列化文件清单为空引用");
                return false;
            }

            List<ResourceFileInfo> orderedFiles = new List<ResourceFileInfo>(files.count);
            for (int index = 0; index < files.count; ++index)
            {
                orderedFiles.Add(files.files[index]);
            }

            if (sortByName)
            {
                orderedFiles.Sort(CompareFileNames);
            }

            StringBuilder builder = new StringBuilder(orderedFiles.Count * 96);
            for (int index = 0; index < orderedFiles.Count; ++index)
            {
                ResourceFileInfo fileInfo = orderedFiles[index];
                builder.Append(fileInfo.name);
                builder.Append('\t');
                builder.Append(fileInfo.fileVersion);
                builder.Append('\t');
                builder.Append(fileInfo.fileSize);
                builder.Append('\t');
                builder.Append(fileInfo.fileMd5);
                builder.Append('\t');
                builder.Append(fileInfo.fileUrl);
                builder.Append('\t');
                builder.Append(fileInfo.fileSubpackId);
                builder.Append('\n');
            }

            byte[] serialized = ResourceProtocolEncoding.EncodeUtf8(builder.ToString());
            data = serialized;
            return true;
        }

        /// <summary>
        /// 按逻辑路径作稳定排序，供外存清单整理使用。
        /// </summary>
        /// <param name="left">左侧记录。</param>
        /// <param name="right">右侧记录。</param>
        /// <returns>路径顺序比较结果。</returns>
        static int CompareFileNames(ResourceFileInfo left, ResourceFileInfo right)
        {
            int result = StringComparer.Ordinal.Compare(left.name, right.name);
            return result;
        }

        /// <summary>
        /// 构造带清单行号的错误对象。
        /// </summary>
        /// <param name="code">错误分类。</param>
        /// <param name="lineNumber">清单行号。</param>
        /// <param name="message">错误说明。</param>
        /// <returns>协议错误。</returns>
        static ResourceHotUpdateError CreateLineError(
            ResourceHotUpdateErrorCode code,
            int lineNumber,
            string message)
        {
            ResourceHotUpdateError error = new ResourceHotUpdateError(code, message, lineNumber);
            return error;
        }
    }
}
