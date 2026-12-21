using System;
using System.Collections.Generic;
using ST.Core.Table;

namespace ST.Core.Launch
{
    /// <summary>启动阶段语言文本表适配器，读取 config/language 并提供带兜底的 key 查询。</summary>
    public static class LanguageTextTable
    {
        /// <summary>语言配置表名，对应 config/language 文件。</summary>
        const string TABLE_NAME = "language"; // 与设计表文件名保持一致

        /// <summary>语言 key 到当前语言文本的映射。</summary>
        static readonly Dictionary<string, string> s_TextMap =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>每次语言表成功解析或重载后递增，供启动界面刷新已显示的本地化文本。</summary>
        static int s_Version;

        /// <summary>当前语言文本版本。</summary>
        public static int version
        {
            get { return s_Version; }
        }

        /// <summary>向数据表模块登记语言表文本与二进制解析回调。</summary>
        /// <param name="tableModule">启动阶段的数据表模块。</param>
        public static void Register(TableModule tableModule)
        {
            bool hasTableModule = tableModule != null;
            if (!hasTableModule)
            {
                return;
            }

            tableModule.RegisterTable(TABLE_NAME, ParseText, ParseBinary, false);
        }

        /// <summary>按 key 查询语言文本，缺失或为空时返回调用方中文兜底。</summary>
        /// <param name="key">语言表主键。</param>
        /// <param name="fallback">语言表缺失时的默认文本。</param>
        /// <returns>当前语言的显示文本。</returns>
        public static string Get(string key, string fallback)
        {
            bool hasKey = !string.IsNullOrEmpty(key);
            string value = null;
            bool isFound = hasKey && s_TextMap.TryGetValue(key, out value);
            bool hasValue = isFound && !string.IsNullOrEmpty(value);
            string result = fallback;
            if (hasValue)
            {
                result = value;
            }

            return result;
        }

        /// <summary>解析文本语言表，跳过三行表头并仅保存 Id/Zhs 两列。</summary>
        /// <param name="content">language.txt 的完整文本。</param>
        static void ParseText(string content)
        {
            s_Version++;
            s_TextMap.Clear();
            bool hasContent = !string.IsNullOrEmpty(content);
            if (!hasContent)
            {
                return;
            }

            int position = 0;
            int lineIndex = 0;
            int contentLength = content.Length;
            while (position < contentLength)
            {
                int lineEnd = content.IndexOf('\n', position);
                bool hasLineEnd = lineEnd >= 0;
                if (!hasLineEnd)
                {
                    lineEnd = contentLength;
                }

                int lineLength = lineEnd - position;
                bool hasCarriageReturn = lineLength > 0 && content[lineEnd - 1] == '\r';
                if (hasCarriageReturn)
                {
                    lineLength--;
                }

                bool isHeader = lineIndex < 3;
                if (!isHeader && lineLength > 0)
                {
                    AddTextRow(content, position, lineLength);
                }

                lineIndex++;
                if (hasLineEnd)
                {
                    position = lineEnd + 1;
                }
                else
                {
                    position = contentLength;
                }
            }
        }

        /// <summary>解析二进制语言表，每行固定读取 Id 与中文两列。</summary>
        /// <param name="reader">已定位到首行的二进制读取器。</param>
        /// <param name="rowCount">数据行数。</param>
        static void ParseBinary(DataStreamReader reader, int rowCount)
        {
            s_Version++;
            s_TextMap.Clear();
            bool hasReader = reader != null;
            bool hasRows = rowCount > 0;
            if (!hasReader || !hasRows)
            {
                return;
            }

            for (int i = 0; i < rowCount; ++i)
            {
                string key = reader.ReadString();
                string value = reader.ReadString();
                AddEntry(key, value);
            }
        }

        /// <summary>从文本行区间解析第一列 key 与第二列中文值。</summary>
        /// <param name="content">完整语言表文本。</param>
        /// <param name="start">行起始下标。</param>
        /// <param name="length">去除行尾后的行长度。</param>
        static void AddTextRow(string content, int start, int length)
        {
            int lineEnd = start + length;
            int firstTab = content.IndexOf('\t', start, length);
            bool hasFirstTab = firstTab >= 0 && firstTab < lineEnd;
            if (!hasFirstTab)
            {
                return;
            }

            int valueStart = firstTab + 1;
            int secondTab = content.IndexOf('\t', valueStart, lineEnd - valueStart);
            int valueEnd = lineEnd;
            if (secondTab >= 0)
            {
                valueEnd = secondTab;
            }

            string key = content.Substring(start, firstTab - start);
            string value = content.Substring(valueStart, valueEnd - valueStart);
            AddEntry(key, value);
        }

        /// <summary>写入一条非空语言记录，重复 key 以后出现的值为准。</summary>
        /// <param name="key">语言表主键。</param>
        /// <param name="value">当前语言文本。</param>
        static void AddEntry(string key, string value)
        {
            bool hasKey = !string.IsNullOrEmpty(key);
            if (!hasKey)
            {
                return;
            }

            string safeValue = value;
            if (safeValue == null)
            {
                safeValue = string.Empty;
            }

            s_TextMap[key] = safeValue;
        }
    }
}
