using System;
using System.Globalization;
using System.Text;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 资源热更协议共用的 UTF-8、路径、整数、MD5 和 URL 编码规则。
    /// </summary>
    internal static class ResourceProtocolEncoding
    {
        /// <summary>外存有效资源清单文件名。</summary>
        internal const string EXTERNAL_LIST_FILE_NAME = "external_file_list.txt";

        /// <summary>单文件事务待完成标记文件名。</summary>
        internal const string PENDING_FILE_NAME = "WritingBin.txt";

        /// <summary>最近一次成功激活并持久化的资源版本文件名。</summary>
        internal const string ACTIVE_VERSION_FILE_NAME = "hotupdate_active_version.txt";

        /// <summary>元数据原子替换前的同目录临时后缀。</summary>
        internal const string METADATA_TEMP_SUFFIX = ".tmp";

        /// <summary>正式资源进入目标目录后的原子替换暂存后缀。</summary>
        internal const string INSTALL_TEMP_SUFFIX = ".hotupdate.install.tmp";

        /// <summary>拒绝非法字节序列和 BOM 输出的严格 UTF-8 编解码器。</summary>
        static readonly UTF8Encoding s_StrictUtf8 = new UTF8Encoding(false, true);

        /// <summary>
        /// 判断 UTF-8 字节是否以 BOM 开头。
        /// </summary>
        /// <param name="data">待检查字节。</param>
        /// <returns>存在 UTF-8 BOM 时返回 <c>true</c>。</returns>
        internal static bool HasUtf8Bom(byte[] data)
        {
            bool hasBom = data != null && data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF;
            return hasBom;
        }

        /// <summary>
        /// 严格解码 UTF-8 文本，拒绝非法字节和 BOM。
        /// </summary>
        /// <param name="data">原始字节。</param>
        /// <param name="maxBytes">允许的最大字节数。</param>
        /// <param name="context">错误说明中的内容名称。</param>
        /// <param name="text">成功时返回解码文本。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>解码成功时返回 <c>true</c>。</returns>
        internal static bool TryDecodeUtf8(
            byte[] data,
            int maxBytes,
            string context,
            out string text,
            out ResourceHotUpdateError error)
        {
            text = null;
            error = null;
            if (data == null)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, context + " bytes 为空引用");
                return false;
            }

            if (data.Length > maxBytes)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidEncoding, context + " 超过大小上限");
                return false;
            }

            if (HasUtf8Bom(data))
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidEncoding,
                    context + " 不得包含 UTF-8 BOM");
                return false;
            }

            try
            {
                string decoded = s_StrictUtf8.GetString(data);
                text = decoded;
                return true;
            }
            catch (DecoderFallbackException)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidEncoding, context + " 不是合法 UTF-8");
                return false;
            }
        }

        /// <summary>
        /// 严格 UTF-8 编码文本，不写入 BOM。
        /// </summary>
        /// <param name="text">待编码文本。</param>
        /// <returns>UTF-8 字节。</returns>
        internal static byte[] EncodeUtf8(string text)
        {
            byte[] encoded = s_StrictUtf8.GetBytes(text);
            return encoded;
        }

        /// <summary>
        /// 校验客户端资源逻辑路径。
        /// </summary>
        /// <param name="value">待校验路径。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>路径合法时返回 <c>true</c>。</returns>
        internal static bool TryValidateLogicalPath(string value, out ResourceHotUpdateError error)
        {
            bool isNull = value == null;
            if (isNull)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidPath,
                    "逻辑路径为空、绝对、含反斜杠、盘符或控制字符");
                return false;
            }

            ReadOnlySpan<char> span = value.AsSpan();
            bool valid = TryValidateLogicalPath(span, out error);
            return valid;
        }

        /// <summary>
        /// 校验客户端资源逻辑路径字符视图，不为路径分段创建临时字符串。
        /// </summary>
        /// <param name="value">待校验路径字符视图。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>路径合法时返回 <c>true</c>。</returns>
        internal static bool TryValidateLogicalPath(ReadOnlySpan<char> value, out ResourceHotUpdateError error)
        {
            error = null;
            bool isInvalid = value.Length == 0 || value[0] == '/' || value.IndexOf('\\') >= 0 ||
                value.IndexOf(':') >= 0 || ContainsControl(value);
            if (isInvalid)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidPath, "逻辑路径为空、绝对、含反斜杠、盘符或控制字符");
                return false;
            }

            int segmentStart = 0;
            int segmentIndex = 0;
            while (segmentStart <= value.Length)
            {
                ReadOnlySpan<char> remaining = value.Slice(segmentStart);
                int relativeSplit = remaining.IndexOf('/');
                bool hasSplit = relativeSplit >= 0;
                int segmentLength = hasSplit ? relativeSplit : remaining.Length;
                ReadOnlySpan<char> segment = remaining.Slice(0, segmentLength);
                bool isDot = segment.Length == 1 && segment[0] == '.';
                bool isParent = segment.Length == 2 && segment[0] == '.' && segment[1] == '.';
                bool isUnsafeSegment = segment.Length == 0 || isDot || isParent;
                if (isUnsafeSegment)
                {
                    error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidPath, "逻辑路径包含空段、点段或父目录段");
                    return false;
                }

                bool isReservedRootMetadata = segmentIndex == 0 && IsReservedRootMetadataName(segment);
                bool isReservedInstallTemp = segment.EndsWith(
                    INSTALL_TEMP_SUFFIX.AsSpan(),
                    StringComparison.OrdinalIgnoreCase);
                if (isReservedRootMetadata || isReservedInstallTemp)
                {
                    error = new ResourceHotUpdateError(
                        ResourceHotUpdateErrorCode.InvalidPath,
                        "逻辑路径使用了热更元数据或安装暂存保留名称");
                    return false;
                }

                bool isLastSegment = !hasSplit;
                if (isLastSegment)
                {
                    break;
                }

                segmentStart = segmentStart + segmentLength + 1;
                ++segmentIndex;
            }

            return true;
        }

        /// <summary>
        /// 判断路径首段是否与资源根目录内的事务元数据名称冲突。
        /// </summary>
        /// <param name="segment">逻辑路径首段。</param>
        /// <returns>属于元数据文件名或其原子写临时名时返回 <c>true</c>。</returns>
        static bool IsReservedRootMetadataName(ReadOnlySpan<char> segment)
        {
            bool isExternalList = segment.Equals(
                EXTERNAL_LIST_FILE_NAME.AsSpan(),
                StringComparison.OrdinalIgnoreCase);
            bool isExternalListTemp = segment.Equals(
                (EXTERNAL_LIST_FILE_NAME + METADATA_TEMP_SUFFIX).AsSpan(),
                StringComparison.OrdinalIgnoreCase);
            bool isPending = segment.Equals(
                PENDING_FILE_NAME.AsSpan(),
                StringComparison.OrdinalIgnoreCase);
            bool isPendingTemp = segment.Equals(
                (PENDING_FILE_NAME + METADATA_TEMP_SUFFIX).AsSpan(),
                StringComparison.OrdinalIgnoreCase);
            bool isActiveVersion = segment.Equals(
                ACTIVE_VERSION_FILE_NAME.AsSpan(),
                StringComparison.OrdinalIgnoreCase);
            bool isActiveVersionTemp = segment.Equals(
                (ACTIVE_VERSION_FILE_NAME + METADATA_TEMP_SUFFIX).AsSpan(),
                StringComparison.OrdinalIgnoreCase);
            bool isReserved = isExternalList || isExternalListTemp || isPending || isPendingTemp ||
                isActiveVersion || isActiveVersionTemp;
            return isReserved;
        }

        /// <summary>
        /// 判断文本是否包含协议禁止的控制字符。
        /// </summary>
        /// <param name="value">待检查文本。</param>
        /// <returns>包含 C0、DEL 或 Tab 换行时返回 <c>true</c>。</returns>
        internal static bool ContainsControl(string value)
        {
            ReadOnlySpan<char> span = value.AsSpan();
            bool contains = ContainsControl(span);
            return contains;
        }

        /// <summary>
        /// 判断字符视图是否包含协议禁止的控制字符。
        /// </summary>
        /// <param name="value">待检查字符视图。</param>
        /// <returns>包含 C0、DEL 或 Tab 换行时返回 <c>true</c>。</returns>
        internal static bool ContainsControl(ReadOnlySpan<char> value)
        {
            for (int index = 0; index < value.Length; ++index)
            {
                char current = value[index];
                bool isControl = current < 0x20 || current == 0x7F;
                if (isControl)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 校验协议要求的 32 位小写十六进制 MD5。
        /// </summary>
        /// <param name="value">待校验文本。</param>
        /// <returns>格式合法时返回 <c>true</c>。</returns>
        internal static bool IsLowerMd5(string value)
        {
            bool isNull = value == null;
            if (isNull)
            {
                return false;
            }

            ReadOnlySpan<char> span = value.AsSpan();
            bool valid = IsLowerMd5(span);
            return valid;
        }

        /// <summary>
        /// 校验协议要求的 32 位小写十六进制 MD5 字符视图。
        /// </summary>
        /// <param name="value">待校验字符视图。</param>
        /// <returns>格式合法时返回 <c>true</c>。</returns>
        internal static bool IsLowerMd5(ReadOnlySpan<char> value)
        {
            if (value.Length != 32)
            {
                return false;
            }

            for (int index = 0; index < value.Length; ++index)
            {
                char current = value[index];
                bool isDigit = current >= '0' && current <= '9';
                bool isLowerHexLetter = current >= 'a' && current <= 'f';
                if (!isDigit && !isLowerHexLetter)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 解析无符号、无前导零的规范十进制非负 Int32。
        /// </summary>
        /// <param name="value">待解析文本。</param>
        /// <param name="result">成功时返回整数值。</param>
        /// <returns>格式和范围合法时返回 <c>true</c>。</returns>
        internal static bool TryParseNonNegativeInt32(string value, out int result)
        {
            ReadOnlySpan<char> span = value.AsSpan();
            bool parsed = TryParseNonNegativeInt32(span, out result);
            return parsed;
        }

        /// <summary>
        /// 解析无符号、无前导零的规范十进制非负 Int32 字符视图。
        /// </summary>
        /// <param name="value">待解析字符视图。</param>
        /// <param name="result">成功时返回整数值。</param>
        /// <returns>格式和范围合法时返回 <c>true</c>。</returns>
        internal static bool TryParseNonNegativeInt32(ReadOnlySpan<char> value, out int result)
        {
            result = 0;
            bool hasCanonicalFormat = IsCanonicalNonNegativeInteger(value);
            if (!hasCanonicalFormat)
            {
                return false;
            }

            bool parsed = int.TryParse(
                value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int parsedValue);
            if (parsed)
            {
                result = parsedValue;
            }

            return parsed;
        }

        /// <summary>
        /// 解析规范十进制正 Int32。
        /// </summary>
        /// <param name="value">待解析文本。</param>
        /// <param name="result">成功时返回正整数值。</param>
        /// <returns>格式、正性和 Int32 范围合法时返回 <c>true</c>。</returns>
        internal static bool TryParsePositiveInt32(string value, out int result)
        {
            bool parsed = TryParseNonNegativeInt32(value, out result);
            bool isPositive = parsed && result > 0;
            if (!isPositive)
            {
                result = 0;
            }

            return isPositive;
        }

        /// <summary>
        /// 解析规范十进制正 Int32 字符视图。
        /// </summary>
        /// <param name="value">待解析字符视图。</param>
        /// <param name="result">成功时返回正整数值。</param>
        /// <returns>格式、正性和 Int32 范围合法时返回 <c>true</c>。</returns>
        internal static bool TryParsePositiveInt32(ReadOnlySpan<char> value, out int result)
        {
            bool parsed = TryParseNonNegativeInt32(value, out result);
            bool isPositive = parsed && result > 0;
            if (!isPositive)
            {
                result = 0;
            }

            return isPositive;
        }

        /// <summary>
        /// 判断字符串是否为规范十进制非负整数文本。
        /// </summary>
        /// <param name="value">待判断文本。</param>
        /// <returns>无正负号、无前导零且只含数字时返回 <c>true</c>。</returns>
        internal static bool IsCanonicalNonNegativeInteger(string value)
        {
            ReadOnlySpan<char> span = value.AsSpan();
            bool valid = IsCanonicalNonNegativeInteger(span);
            return valid;
        }

        /// <summary>
        /// 判断字符视图是否为规范十进制非负整数文本。
        /// </summary>
        /// <param name="value">待判断字符视图。</param>
        /// <returns>无正负号、无前导零且只含数字时返回 <c>true</c>。</returns>
        internal static bool IsCanonicalNonNegativeInteger(ReadOnlySpan<char> value)
        {
            if (value.Length == 0)
            {
                return false;
            }

            if (value.Length > 1 && value[0] == '0')
            {
                return false;
            }

            for (int index = 0; index < value.Length; ++index)
            {
                char current = value[index];
                bool isDigit = current >= '0' && current <= '9';
                if (!isDigit)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 按 Python urllib.parse.quote(..., safe="/") 规则编码逻辑路径。
        /// </summary>
        /// <param name="value">已校验的 UTF-8 逻辑路径。</param>
        /// <returns>仅保留字母、数字、连字符、下划线、点、波浪线和斜杠的 URL 路径。</returns>
        internal static string EscapePath(string value)
        {
            byte[] bytes = s_StrictUtf8.GetBytes(value);
            StringBuilder builder = new StringBuilder(bytes.Length + 16);
            const string kHexDigits = "0123456789ABCDEF";
            for (int index = 0; index < bytes.Length; ++index)
            {
                byte current = bytes[index];
                bool isUnreserved = (current >= 'a' && current <= 'z') ||
                    (current >= 'A' && current <= 'Z') ||
                    (current >= '0' && current <= '9') ||
                    current == '-' || current == '_' || current == '.' || current == '~' || current == '/';
                if (isUnreserved)
                {
                    builder.Append((char)current);
                    continue;
                }

                builder.Append('%');
                builder.Append(kHexDigits[current >> 4]);
                builder.Append(kHexDigits[current & 0x0F]);
            }

            string escaped = builder.ToString();
            return escaped;
        }
    }
}
