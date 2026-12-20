using System;
using System.Globalization;

namespace ST.Core
{
    /// <summary>
    /// 按分隔符顺序读取参数文本的值类型读取器；分段和数值解析不产生临时字符串分配。
    /// </summary>
    /// <remarks>
    /// 调用方可在业务对象中复用一个字段。只有显式调用 <see cref="ReadString"/> 时才为当前
    /// 分段创建字符串；需要零分配读取内容时使用 <see cref="TryReadSpan(out ReadOnlySpan{char})"/>。
    /// </remarks>
    public struct ParamReader
    {
        /// <summary>当前读取的源字符串。</summary>
        string m_Str;

        /// <summary>当前有效分段在源字符串中的起始索引。</summary>
        int m_SegmentStart;

        /// <summary>当前有效分段在源字符串中的结束索引，不包含该位置。</summary>
        int m_SegmentEnd;

        /// <summary>下一次读取的分段起始索引。</summary>
        int m_Pos;

        /// <summary>缓存的分隔段数量；负数表示尚未计算。</summary>
        int m_Count;

        /// <summary>是否只使用一个自定义分隔字符。</summary>
        bool m_HasSingleSplitChar;

        /// <summary>单一自定义分隔字符。</summary>
        char m_SingleSplitChar;

        /// <summary>调用方提供的自定义分隔字符数组；为空时使用单一或默认分隔符。</summary>
        char[] m_SplitChars;

        /// <summary>尚未读取的分段数量。</summary>
        public int remainCount
        {
            get
            {
                bool hasData = HasData();
                if (!hasData)
                {
                    return 0;
                }

                int count = 1;
                for (int index = m_Pos; index < m_SegmentEnd; ++index)
                {
                    char current = m_Str[index];
                    bool isSplit = IsSplitChar(current);
                    if (isSplit)
                    {
                        ++count;
                    }
                }

                return count;
            }
        }

        /// <summary>
        /// 使用默认分隔符或单个自定义分隔符设置源字符串。
        /// </summary>
        /// <param name="str">待读取字符串；空引用按无数据处理。</param>
        /// <param name="splitChar">自定义分隔符；传 <c>'\0'</c> 时使用逗号、分号、竖线和冒号。</param>
        public void SetStr(string str, char splitChar = '\0')
        {
            int length = 0;
            if (str != null)
            {
                length = str.Length;
            }

            SetStr(str, 0, length, splitChar);
        }

        /// <summary>
        /// 使用调用方提供的分隔字符数组设置源字符串。
        /// </summary>
        /// <param name="str">待读取字符串；空引用按无数据处理。</param>
        /// <param name="splitChars">自定义分隔字符数组；空引用时恢复默认分隔符。</param>
        public void SetStr(string str, char[] splitChars)
        {
            int length = 0;
            if (str != null)
            {
                length = str.Length;
            }

            SetStr(str, 0, length, splitChars);
        }

        /// <summary>
        /// 以源字符串的一段子区间作为读取范围，并按单个字符分隔。
        /// </summary>
        /// <param name="str">源字符串。</param>
        /// <param name="startIndex">有效区间起始索引。</param>
        /// <param name="length">有效区间长度。</param>
        /// <param name="splitChar">自定义分隔符；传 <c>'\0'</c> 时使用默认分隔符。</param>
        public void SetStr(string str, int startIndex, int length, char splitChar = '\0')
        {
            ValidateRange(str, startIndex, length);
            ResetState(str, startIndex, length);
            bool hasCustomSplit = splitChar != '\0';
            if (hasCustomSplit)
            {
                m_HasSingleSplitChar = true;
                m_SingleSplitChar = splitChar;
            }
        }

        /// <summary>
        /// 以源字符串的一段子区间作为读取范围，并按字符数组分隔。
        /// </summary>
        /// <param name="str">源字符串。</param>
        /// <param name="startIndex">有效区间起始索引。</param>
        /// <param name="length">有效区间长度。</param>
        /// <param name="splitChars">自定义分隔字符数组；空引用时使用默认分隔符。</param>
        public void SetStr(string str, int startIndex, int length, char[] splitChars)
        {
            ValidateRange(str, startIndex, length);
            ResetState(str, startIndex, length);
            m_SplitChars = splitChars;
        }

        /// <summary>
        /// 读取下一分段，返回它在源字符串中的绝对范围和零分配切片语义。
        /// </summary>
        /// <param name="startIndex">成功时返回分段起始索引。</param>
        /// <param name="length">成功时返回分段长度。</param>
        /// <returns>存在下一分段时返回 <c>true</c>。</returns>
        public bool ReadSegment(out int startIndex, out int length)
        {
            startIndex = 0;
            length = 0;
            bool hasData = HasData();
            if (!hasData)
            {
                return false;
            }

            bool isTrailingEmpty = m_Pos == m_SegmentEnd;
            if (isTrailingEmpty)
            {
                startIndex = m_SegmentEnd;
                m_Pos = m_SegmentEnd + 1;
                return true;
            }

            startIndex = m_Pos;
            int splitPosition = FindNextSplitPosition(m_Pos);
            bool hasSplit = splitPosition >= 0;
            if (hasSplit)
            {
                length = splitPosition - startIndex;
                m_Pos = splitPosition + 1;
                return true;
            }

            length = m_SegmentEnd - startIndex;
            m_Pos = m_SegmentEnd + 1;
            return true;
        }

        /// <summary>
        /// 读取下一分段的只读字符视图，不创建子字符串。
        /// </summary>
        /// <param name="value">成功时返回当前分段的只读视图。</param>
        /// <returns>存在下一分段时返回 <c>true</c>。</returns>
        public bool TryReadSpan(out ReadOnlySpan<char> value)
        {
            bool hasSegment = ReadSegment(out int startIndex, out int length);
            if (!hasSegment)
            {
                value = ReadOnlySpan<char>.Empty;
                return false;
            }

            value = m_Str.AsSpan(startIndex, length);
            return true;
        }

        /// <summary>
        /// 读取下一分段为字符串；仅在调用方确实需要托管字符串时创建分配。
        /// </summary>
        /// <returns>当前分段文本；无数据时返回空字符串。</returns>
        public string ReadString()
        {
            bool hasValue = TryReadSpan(out ReadOnlySpan<char> span);
            string value = string.Empty;
            if (hasValue)
            {
                value = span.ToString();
            }

            return value;
        }

        /// <summary>
        /// 尝试把下一分段解析为 Int32；解析过程不创建临时字符串。
        /// </summary>
        /// <param name="value">成功时返回整数值。</param>
        /// <returns>存在分段且格式、范围合法时返回 <c>true</c>。</returns>
        public bool TryReadInt32(out int value)
        {
            value = 0;
            bool hasValue = TryReadSpan(out ReadOnlySpan<char> span);
            if (!hasValue)
            {
                return false;
            }

            bool parsed = int.TryParse(span, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
            return parsed;
        }

        /// <summary>
        /// 读取下一分段为 Int32；无效内容返回 0，同时仍推进到下一分段。
        /// </summary>
        /// <returns>解析结果或 0。</returns>
        public int ReadInt()
        {
            bool parsed = TryReadInt32(out int value);
            int result = 0;
            if (parsed)
            {
                result = value;
            }

            return result;
        }

        /// <summary>
        /// 尝试把下一分段解析为 Int64；解析过程不创建临时字符串。
        /// </summary>
        /// <param name="value">成功时返回长整数值。</param>
        /// <returns>存在分段且格式、范围合法时返回 <c>true</c>。</returns>
        public bool TryReadInt64(out long value)
        {
            value = 0;
            bool hasValue = TryReadSpan(out ReadOnlySpan<char> span);
            if (!hasValue)
            {
                return false;
            }

            bool parsed = long.TryParse(span, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
            return parsed;
        }

        /// <summary>
        /// 读取下一分段为 Int64；无效内容返回 0，同时仍推进到下一分段。
        /// </summary>
        /// <returns>解析结果或 0。</returns>
        public long ReadInt64()
        {
            bool parsed = TryReadInt64(out long value);
            long result = 0;
            if (parsed)
            {
                result = value;
            }

            return result;
        }

        /// <summary>
        /// 尝试把下一分段解析为有限 Single；解析过程不创建临时字符串。
        /// </summary>
        /// <param name="value">成功时返回浮点值。</param>
        /// <returns>存在分段、格式和范围合法且结果有限时返回 <c>true</c>。</returns>
        public bool TryReadSingle(out float value)
        {
            value = 0f;
            bool hasValue = TryReadSpan(out ReadOnlySpan<char> span);
            if (!hasValue)
            {
                return false;
            }

            bool parsed = float.TryParse(span, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            bool isFinite = parsed && !float.IsNaN(value) && !float.IsInfinity(value);
            if (!isFinite)
            {
                value = 0f;
            }

            return isFinite;
        }

        /// <summary>
        /// 读取下一分段为 Single；无效内容返回 0，同时仍推进到下一分段。
        /// </summary>
        /// <returns>解析结果或 0。</returns>
        public float ReadFloat()
        {
            bool parsed = TryReadSingle(out float value);
            float result = 0f;
            if (parsed)
            {
                result = value;
            }

            return result;
        }

        /// <summary>
        /// 判断当前范围是否仍有未读分段，包括末尾分隔符产生的空分段。
        /// </summary>
        /// <returns>存在未读分段时返回 <c>true</c>。</returns>
        public bool HasData()
        {
            bool hasSource = !string.IsNullOrEmpty(m_Str) && m_SegmentEnd > m_SegmentStart;
            if (!hasSource)
            {
                return false;
            }

            bool hasNormalSegment = m_Pos < m_SegmentEnd;
            if (hasNormalSegment)
            {
                return true;
            }

            bool endsWithSplit = m_Pos == m_SegmentEnd && m_Pos > m_SegmentStart &&
                IsSplitChar(m_Str[m_Pos - 1]);
            return endsWithSplit;
        }

        /// <summary>
        /// 获取并缓存当前范围内的分隔段总数。
        /// </summary>
        /// <returns>分段总数；空文本返回 0。</returns>
        public int Count()
        {
            bool hasCachedCount = m_Count >= 0;
            if (hasCachedCount)
            {
                return m_Count;
            }

            bool hasSource = !string.IsNullOrEmpty(m_Str) && m_SegmentEnd > m_SegmentStart;
            if (!hasSource)
            {
                m_Count = 0;
                return 0;
            }

            int count = 1;
            for (int index = m_SegmentStart; index < m_SegmentEnd; ++index)
            {
                char current = m_Str[index];
                bool isSplit = IsSplitChar(current);
                if (isSplit)
                {
                    ++count;
                }
            }

            m_Count = count;
            return count;
        }

        /// <summary>
        /// 跳过指定数量的分段，并将读取位置定位到后续分段开头。
        /// </summary>
        /// <param name="index">要跳过的分段数量。</param>
        /// <returns>成功定位时返回 <c>true</c>。</returns>
        public bool SkipTo(int index)
        {
            bool hasValidArgument = m_Str != null && index >= 0;
            if (!hasValidArgument)
            {
                return false;
            }

            if (index == 0)
            {
                m_Pos = m_SegmentStart;
                return true;
            }

            int count = Count();
            if (index >= count)
            {
                return false;
            }

            m_Pos = m_SegmentStart;
            for (int currentIndex = 0; currentIndex < index; ++currentIndex)
            {
                bool skipped = ReadSegment(out _, out _);
                if (!skipped)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 获取当前读取位置相对于有效区间起点的偏移。
        /// </summary>
        /// <returns>当前偏移。</returns>
        public int GetCurPos()
        {
            int position = m_Pos - m_SegmentStart;
            return position;
        }

        /// <summary>
        /// 获取上一个已消耗分隔符。
        /// </summary>
        /// <returns>上一个分隔符；当前位置之前没有字符时返回 <c>'\0'</c>。</returns>
        public char GetCurSplitChar()
        {
            int splitPosition = m_Pos - 1;
            bool isValid = !string.IsNullOrEmpty(m_Str) && splitPosition >= m_SegmentStart &&
                splitPosition < m_SegmentEnd && IsSplitChar(m_Str[splitPosition]);
            char splitChar = '\0';
            if (isValid)
            {
                splitChar = m_Str[splitPosition];
            }

            return splitChar;
        }

        /// <summary>
        /// 获取当前读取位置处的下一个字符。
        /// </summary>
        /// <returns>当前位置字符；没有后续字符时返回 <c>'\0'</c>。</returns>
        public char GetNextSplitChar()
        {
            int splitPosition = m_Pos;
            bool isValid = !string.IsNullOrEmpty(m_Str) && splitPosition >= m_SegmentStart &&
                splitPosition < m_SegmentEnd;
            char splitChar = '\0';
            if (isValid)
            {
                splitChar = m_Str[splitPosition];
            }

            return splitChar;
        }

        /// <summary>
        /// 校验源字符串和有效区间参数，避免越界分段。
        /// </summary>
        /// <param name="str">源字符串。</param>
        /// <param name="startIndex">区间起点。</param>
        /// <param name="length">区间长度。</param>
        static void ValidateRange(string str, int startIndex, int length)
        {
            bool hasValidStart = startIndex >= 0;
            bool hasValidLength = length >= 0;
            if (!hasValidStart)
            {
                throw new ArgumentOutOfRangeException(nameof(startIndex));
            }

            if (!hasValidLength)
            {
                throw new ArgumentOutOfRangeException(nameof(length));
            }

            if (str == null)
            {
                bool isEmptyRange = startIndex == 0 && length == 0;
                if (!isEmptyRange)
                {
                    throw new ArgumentNullException(nameof(str));
                }

                return;
            }

            bool isInRange = startIndex <= str.Length && length <= str.Length - startIndex;
            if (!isInRange)
            {
                throw new ArgumentOutOfRangeException(nameof(startIndex), "分段超出源字符串范围");
            }
        }

        /// <summary>
        /// 重置读取位置、计数缓存和分隔符配置。
        /// </summary>
        /// <param name="str">源字符串。</param>
        /// <param name="startIndex">区间起点。</param>
        /// <param name="length">区间长度。</param>
        void ResetState(string str, int startIndex, int length)
        {
            m_Str = str;
            m_SegmentStart = startIndex;
            m_SegmentEnd = startIndex + length;
            m_Pos = startIndex;
            m_Count = -1;
            m_HasSingleSplitChar = false;
            m_SingleSplitChar = '\0';
            m_SplitChars = null;
        }

        /// <summary>
        /// 判断字符是否属于当前分隔符配置。
        /// </summary>
        /// <param name="value">待判断字符。</param>
        /// <returns>属于分隔字符时返回 <c>true</c>。</returns>
        bool IsSplitChar(char value)
        {
            bool hasCustomArray = m_SplitChars != null;
            if (hasCustomArray)
            {
                for (int index = 0; index < m_SplitChars.Length; ++index)
                {
                    bool isCustomSplit = value == m_SplitChars[index];
                    if (isCustomSplit)
                    {
                        return true;
                    }
                }

                return false;
            }

            if (m_HasSingleSplitChar)
            {
                bool isSingleSplit = value == m_SingleSplitChar;
                return isSingleSplit;
            }

            bool isDefaultSplit = value == ',' || value == ';' || value == '|' || value == ':';
            return isDefaultSplit;
        }

        /// <summary>
        /// 查找当前有效区间内下一分隔符位置。
        /// </summary>
        /// <param name="startIndex">开始扫描的绝对索引。</param>
        /// <returns>分隔符绝对索引；不存在时返回 -1。</returns>
        int FindNextSplitPosition(int startIndex)
        {
            for (int index = startIndex; index < m_SegmentEnd; ++index)
            {
                char current = m_Str[index];
                bool isSplit = IsSplitChar(current);
                if (isSplit)
                {
                    return index;
                }
            }

            return -1;
        }
    }
}
