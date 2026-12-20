using System;
using System.Text;
using System.Globalization;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// VersionEntry 的严格单遍 JSON 解析器，拒绝重复字段、未知字段、尾随值和类型猜测。
    /// </summary>
    internal sealed class ResourceEntryJsonParser
    {
        /// <summary>入口 schema_version 当前唯一支持的版本。</summary>
        const int k_CurrentSchemaVersion = 1;

        /// <summary>当前完整 JSON 文本。</summary>
        string m_Text;

        /// <summary>解析器当前读取位置。</summary>
        int m_Index;

        /// <summary>
        /// 严格解析入口 JSON 文本。
        /// </summary>
        /// <param name="text">已经通过严格 UTF-8 预检且不含 BOM 的文本。</param>
        /// <param name="entry">成功时返回入口对象。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>入口满足当前协议时返回 <c>true</c>。</returns>
        internal bool TryParse(string text, out ResourceVersionEntry entry, out ResourceHotUpdateError error)
        {
            m_Text = text;
            m_Index = 0;
            entry = null;
            error = null;

            bool hasEncoding = false;
            bool hasBaseUrl = false;
            bool hasVersion = false;
            bool hasSchema = false;
            string encoding = null;
            string baseUrl = null;
            int fileListNo = 0;
            int schemaVersion = 0;

            SkipWhitespace();
            if (!TryConsume('{'))
            {
                error = CreateJsonError("入口顶层必须是对象");
                return false;
            }

            SkipWhitespace();
            bool isEmptyObject = TryConsume('}');
            if (!isEmptyObject)
            {
                bool parsedMembers = TryParseMembers(
                    ref hasEncoding,
                    ref hasBaseUrl,
                    ref hasVersion,
                    ref hasSchema,
                    ref encoding,
                    ref baseUrl,
                    ref fileListNo,
                    ref schemaVersion,
                    out error);
                if (!parsedMembers)
                {
                    return false;
                }
            }

            SkipWhitespace();
            bool hasTrailing = m_Index != m_Text.Length;
            if (hasTrailing)
            {
                error = CreateJsonError("入口包含尾随 JSON 数据");
                return false;
            }

            if (!hasEncoding || !hasBaseUrl || !hasVersion || !hasSchema)
            {
                error = CreateJsonError("入口字段集合不完整");
                return false;
            }

            entry = new ResourceVersionEntry(encoding, baseUrl, fileListNo, schemaVersion);
            return true;
        }

        /// <summary>
        /// 解析对象中的全部键值成员，并对每个字段应用唯一且严格的类型约束。
        /// </summary>
        /// <param name="hasEncoding">编码字段出现标记。</param>
        /// <param name="hasBaseUrl">基础地址字段出现标记。</param>
        /// <param name="hasVersion">版本字段出现标记。</param>
        /// <param name="hasSchema">协议版本字段出现标记。</param>
        /// <param name="encoding">解析到的编码。</param>
        /// <param name="baseUrl">解析到的基础地址。</param>
        /// <param name="fileListNo">解析到的清单版本。</param>
        /// <param name="schemaVersion">解析到的协议版本。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>对象闭合且所有成员合法时返回 <c>true</c>。</returns>
        bool TryParseMembers(
            ref bool hasEncoding,
            ref bool hasBaseUrl,
            ref bool hasVersion,
            ref bool hasSchema,
            ref string encoding,
            ref string baseUrl,
            ref int fileListNo,
            ref int schemaVersion,
            out ResourceHotUpdateError error)
        {
            error = null;
            while (true)
            {
                SkipWhitespace();
                bool hasKey = TryReadJsonString(out string key, out error);
                if (!hasKey)
                {
                    return false;
                }

                SkipWhitespace();
                if (!TryConsume(':'))
                {
                    error = CreateJsonError("入口字段后缺少冒号");
                    return false;
                }

                SkipWhitespace();
                bool parsedValue = TryParseMemberValue(
                    key,
                    ref hasEncoding,
                    ref hasBaseUrl,
                    ref hasVersion,
                    ref hasSchema,
                    ref encoding,
                    ref baseUrl,
                    ref fileListNo,
                    ref schemaVersion,
                    out error);
                if (!parsedValue)
                {
                    return false;
                }

                SkipWhitespace();
                bool hasComma = TryConsume(',');
                if (hasComma)
                {
                    continue;
                }

                bool hasClosingBrace = TryConsume('}');
                if (!hasClosingBrace)
                {
                    error = CreateJsonError("入口成员之间缺少逗号或对象未闭合");
                    return false;
                }

                return true;
            }
        }

        /// <summary>
        /// 按字段名读取对应标量值，未知或重复字段立即失败。
        /// </summary>
        /// <param name="key">已解码的 JSON 字段名。</param>
        /// <param name="hasEncoding">编码字段出现标记。</param>
        /// <param name="hasBaseUrl">基础地址字段出现标记。</param>
        /// <param name="hasVersion">版本字段出现标记。</param>
        /// <param name="hasSchema">协议版本字段出现标记。</param>
        /// <param name="encoding">解析到的编码。</param>
        /// <param name="baseUrl">解析到的基础地址。</param>
        /// <param name="fileListNo">解析到的清单版本。</param>
        /// <param name="schemaVersion">解析到的协议版本。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>字段合法时返回 <c>true</c>。</returns>
        bool TryParseMemberValue(
            string key,
            ref bool hasEncoding,
            ref bool hasBaseUrl,
            ref bool hasVersion,
            ref bool hasSchema,
            ref string encoding,
            ref string baseUrl,
            ref int fileListNo,
            ref int schemaVersion,
            out ResourceHotUpdateError error)
        {
            error = null;
            switch (key)
            {
                case "encoding":
                    if (hasEncoding)
                    {
                        error = CreateJsonError("入口 encoding 字段重复");
                        return false;
                    }

                    hasEncoding = true;
                    bool hasEncodingValue = TryReadJsonString(out encoding, out error);
                    bool isValidEncoding = hasEncodingValue && encoding == "utf-8";
                    if (!isValidEncoding)
                    {
                        if (error == null)
                        {
                            error = CreateJsonError("入口 encoding 必须是 utf-8");
                        }

                        return false;
                    }

                    return true;

                case "file_list_base_url":
                    if (hasBaseUrl)
                    {
                        error = CreateJsonError("入口 file_list_base_url 字段重复");
                        return false;
                    }

                    hasBaseUrl = true;
                    bool hasBaseUrlValue = TryReadJsonString(out baseUrl, out error);
                    bool isValidBaseUrl = hasBaseUrlValue && IsValidHttpBaseUrl(baseUrl);
                    if (!isValidBaseUrl)
                    {
                        if (error == null)
                        {
                            error = new ResourceHotUpdateError(
                                ResourceHotUpdateErrorCode.InvalidFileListBaseUrl,
                                "入口 file_list_base_url 必须是可用的 HTTP 或 HTTPS 地址");
                        }

                        return false;
                    }

                    return true;

                case "file_list_no":
                    if (hasVersion)
                    {
                        error = CreateJsonError("入口 file_list_no 字段重复");
                        return false;
                    }

                    hasVersion = true;
                    bool hasFileListNoValue = TryReadJsonPositiveInteger(out fileListNo, out error);
                    return hasFileListNoValue;

                case "schema_version":
                    if (hasSchema)
                    {
                        error = CreateJsonError("入口 schema_version 字段重复");
                        return false;
                    }

                    hasSchema = true;
                    bool hasSchemaValue = TryReadJsonPositiveInteger(out schemaVersion, out error);
                    bool isSupportedSchema = hasSchemaValue && schemaVersion == k_CurrentSchemaVersion;
                    if (!isSupportedSchema)
                    {
                        if (error == null)
                        {
                            error = new ResourceHotUpdateError(
                                ResourceHotUpdateErrorCode.InvalidSchemaVersion,
                                "入口 schema_version 不受当前客户端支持");
                        }

                        return false;
                    }

                    return true;

                default:
                    error = CreateJsonError("入口包含协议外字段 " + key);
                    return false;
            }
        }

        /// <summary>
        /// 读取 JSON 字符串值并处理标准转义与代理对。
        /// </summary>
        /// <param name="value">成功时返回解码字符串。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>字符串闭合并合法时返回 <c>true</c>。</returns>
        bool TryReadJsonString(out string value, out ResourceHotUpdateError error)
        {
            value = null;
            error = null;
            if (!TryConsume('"'))
            {
                error = CreateJsonError("字段名或字符串值必须以双引号开始");
                return false;
            }

            StringBuilder builder = new StringBuilder();
            while (m_Index < m_Text.Length)
            {
                char current = m_Text[m_Index++];
                if (current == '"')
                {
                    value = builder.ToString();
                    return true;
                }

                if (current < 0x20)
                {
                    error = CreateJsonError("JSON 字符串包含未转义控制字符");
                    return false;
                }

                if (current != '\\')
                {
                    builder.Append(current);
                    continue;
                }

                if (!TryAppendEscapedCharacter(builder, out error))
                {
                    return false;
                }
            }

            error = CreateJsonError("JSON 字符串未闭合");
            return false;
        }

        /// <summary>
        /// 解码反斜杠后的单个 JSON 转义序列并追加到缓冲区。
        /// </summary>
        /// <param name="builder">当前字符串缓冲区。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>转义序列合法时返回 <c>true</c>。</returns>
        bool TryAppendEscapedCharacter(StringBuilder builder, out ResourceHotUpdateError error)
        {
            error = null;
            if (m_Index >= m_Text.Length)
            {
                error = CreateJsonError("JSON 转义序列不完整");
                return false;
            }

            char escaped = m_Text[m_Index++];
            switch (escaped)
            {
                case '"': builder.Append('"'); return true;
                case '\\': builder.Append('\\'); return true;
                case '/': builder.Append('/'); return true;
                case 'b': builder.Append('\b'); return true;
                case 'f': builder.Append('\f'); return true;
                case 'n': builder.Append('\n'); return true;
                case 'r': builder.Append('\r'); return true;
                case 't': builder.Append('\t'); return true;
                case 'u':
                    bool appendedUnicode = TryAppendUnicodeEscape(builder, out error);
                    return appendedUnicode;
                default:
                    error = CreateJsonError("JSON 字符串包含非法转义");
                    return false;
            }
        }

        /// <summary>
        /// 解码 \uXXXX，并校验 UTF-16 高代理项必须紧跟合法低代理项。
        /// </summary>
        /// <param name="builder">当前字符串缓冲区。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>Unicode 转义合法时返回 <c>true</c>。</returns>
        bool TryAppendUnicodeEscape(StringBuilder builder, out ResourceHotUpdateError error)
        {
            error = null;
            bool hasHighCodeUnit = TryReadHexCodeUnit(out ushort highCodeUnit);
            if (!hasHighCodeUnit)
            {
                error = CreateJsonError("JSON Unicode 转义不完整");
                return false;
            }

            char high = (char)highCodeUnit;
            bool isHighSurrogate = char.IsHighSurrogate(high);
            bool isLowSurrogate = char.IsLowSurrogate(high);
            if (isLowSurrogate)
            {
                error = CreateJsonError("JSON Unicode 转义包含孤立低代理项");
                return false;
            }

            if (!isHighSurrogate)
            {
                builder.Append(high);
                return true;
            }

            bool hasLowEscape = m_Index + 2 <= m_Text.Length &&
                m_Text[m_Index] == '\\' && m_Text[m_Index + 1] == 'u';
            if (!hasLowEscape)
            {
                error = CreateJsonError("JSON 高代理项后缺少低代理项转义");
                return false;
            }

            m_Index += 2;
            bool hasLowCodeUnit = TryReadHexCodeUnit(out ushort lowCodeUnit);
            char low = (char)lowCodeUnit;
            bool isValidLowSurrogate = hasLowCodeUnit && char.IsLowSurrogate(low);
            if (!isValidLowSurrogate)
            {
                error = CreateJsonError("JSON 高代理项后不是合法低代理项");
                return false;
            }

            builder.Append(high);
            builder.Append(low);
            return true;
        }

        /// <summary>
        /// 读取四个十六进制字符组成 UTF-16 码元。
        /// </summary>
        /// <param name="codeUnit">成功时返回码元。</param>
        /// <returns>四个合法十六进制字符可用时返回 <c>true</c>。</returns>
        bool TryReadHexCodeUnit(out ushort codeUnit)
        {
            codeUnit = 0;
            bool hasFourCharacters = m_Index + 4 <= m_Text.Length;
            if (!hasFourCharacters)
            {
                return false;
            }

            for (int index = 0; index < 4; ++index)
            {
                char current = m_Text[m_Index++];
                int digit = HexValue(current);
                if (digit < 0)
                {
                    return false;
                }

                codeUnit = (ushort)((codeUnit << 4) | digit);
            }

            return true;
        }

        /// <summary>
        /// 读取 JSON 规范十进制正整数。
        /// </summary>
        /// <param name="value">成功时返回正 Int32。</param>
        /// <param name="error">失败时返回协议错误。</param>
        /// <returns>字段为正规范整数时返回 <c>true</c>。</returns>
        bool TryReadJsonPositiveInteger(out int value, out ResourceHotUpdateError error)
        {
            value = 0;
            error = null;
            int start = m_Index;
            while (m_Index < m_Text.Length && !IsTokenDelimiter(m_Text[m_Index]))
            {
                ++m_Index;
            }

            string token = m_Text.Substring(start, m_Index - start);
            bool parsed = ResourceProtocolEncoding.TryParsePositiveInt32(token, out value);
            if (!parsed)
            {
                error = CreateJsonError("入口整数必须是规范正 Int32");
            }

            return parsed;
        }

        /// <summary>
        /// 跳过 JSON 对象外允许的空白字符。
        /// </summary>
        void SkipWhitespace()
        {
            while (m_Index < m_Text.Length)
            {
                char current = m_Text[m_Index];
                bool isWhitespace = current == ' ' || current == '\t' || current == '\r' || current == '\n';
                if (!isWhitespace)
                {
                    return;
                }

                ++m_Index;
            }
        }

        /// <summary>
        /// 当前字符匹配期望字符时消费并返回成功。
        /// </summary>
        /// <param name="expected">期望字符。</param>
        /// <returns>匹配时返回 <c>true</c>。</returns>
        bool TryConsume(char expected)
        {
            if (m_Index >= m_Text.Length || m_Text[m_Index] != expected)
            {
                return false;
            }

            ++m_Index;
            return true;
        }

        /// <summary>
        /// 判断字符是否结束一个 JSON 标量 token。
        /// </summary>
        /// <param name="current">当前字符。</param>
        /// <returns>空白、逗号或对象结束符时返回 <c>true</c>。</returns>
        static bool IsTokenDelimiter(char current)
        {
            bool isDelimiter = current == ' ' || current == '\t' || current == '\r' || current == '\n' ||
                current == ',' || current == '}';
            return isDelimiter;
        }

        /// <summary>
        /// 判断入口基础地址是否为客户端可请求的绝对 HTTP 或 HTTPS URL。
        /// </summary>
        /// <param name="value">待校验 URL。</param>
        /// <returns>协议满足要求时返回 <c>true</c>。</returns>
        static bool IsValidHttpBaseUrl(string value)
        {
            bool hasCleanText = !string.IsNullOrEmpty(value) && value.Trim().Length == value.Length &&
                !ResourceProtocolEncoding.ContainsControl(value);
            if (!hasCleanText)
            {
                return false;
            }

            bool isAbsoluteUri = Uri.TryCreate(value, UriKind.Absolute, out Uri parsed);
            if (!isAbsoluteUri)
            {
                return false;
            }

            bool isHttp = parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps;
            bool hasAllowedParts = isHttp && !string.IsNullOrEmpty(parsed.Host) &&
                string.IsNullOrEmpty(parsed.UserInfo) && string.IsNullOrEmpty(parsed.Query) &&
                string.IsNullOrEmpty(parsed.Fragment);
            return hasAllowedParts;
        }

        /// <summary>
        /// 返回单个十六进制字符对应的数值。
        /// </summary>
        /// <param name="current">待转换字符。</param>
        /// <returns>十六进制字符返回 0-15，否则返回 -1。</returns>
        static int HexValue(char current)
        {
            if (current >= '0' && current <= '9')
            {
                return current - '0';
            }

            if (current >= 'a' && current <= 'f')
            {
                return current - 'a' + 10;
            }

            if (current >= 'A' && current <= 'F')
            {
                return current - 'A' + 10;
            }

            return -1;
        }

        /// <summary>
        /// 创建带当前字符位置的入口 JSON 错误。
        /// </summary>
        /// <param name="message">失败说明。</param>
        /// <returns>入口协议错误。</returns>
        ResourceHotUpdateError CreateJsonError(string message)
        {
            ResourceHotUpdateError error = new ResourceHotUpdateError(
                ResourceHotUpdateErrorCode.InvalidJson,
                string.Format(CultureInfo.InvariantCulture, "{0}，字符位置 {1}", message, m_Index));
            return error;
        }
    }
}
