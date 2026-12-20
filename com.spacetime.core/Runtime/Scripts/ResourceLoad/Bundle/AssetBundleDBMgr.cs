using System.Collections.Generic;
using System.IO;
using System.Text;
using ST.Core.Logging;

namespace ST.Core
{
    /// <summary>
    /// AB 信息，包含名称和依赖列表。
    /// </summary>
    public struct AssetBundleInfo
    {
        public string name;
        public string[] depends;
    }

    /// <summary>
    /// AssetBundle 文本数据库管理器：解析 assetbundledb.txt，替代 Unity 原生 AssetBundleManifest。
    /// 文件格式：
    /// <code>
    /// AB名称\t序号ID
    /// \tDepend:依赖ID1\t依赖ID2\t...
    /// </code>
    /// </summary>
    public class AssetBundleDBMgr
    {
        Dictionary<string, AssetBundleInfo> m_ABInfoDict =
            new Dictionary<string, AssetBundleInfo>(ResourceDefine.BUNDLE_INFO_DICT_CAPACITY);
        List<string> m_TempStrList = new List<string>();
        List<string> m_TempABNameList = new List<string>();

        /// <summary>当前初始化批次是否出现无法恢复的数据库解析错误。</summary>
        bool m_HasParseError;

        /// <summary>初始化，解析指定路径的数据库文件。</summary>
        /// <param name="dbFilePath">assetbundledb.txt 的完整磁盘路径。</param>
        /// <returns>数据库读取与解析成功时返回 true。</returns>
        public bool Init(string dbFilePath)
        {
            m_ABInfoDict.Clear();
            m_HasParseError = false;
            bool parsed = ParseSingleFile(dbFilePath);
            return parsed;
        }

        /// <summary>初始化，解析多个数据库文件。</summary>
        /// <param name="dbFilePaths">多个 assetbundledb_*.txt 的完整磁盘路径。</param>
        /// <returns>全部数据库读取与解析成功时返回 true。</returns>
        public bool Init(string[] dbFilePaths)
        {
            m_ABInfoDict.Clear();
            m_HasParseError = false;

            for (int i = 0; i < dbFilePaths.Length; ++i)
            {
                ParseSingleFile(dbFilePaths[i]);
            }

            bool parsed = !m_HasParseError;
            return parsed;
        }

        /// <summary>获取指定 AB 的依赖列表。</summary>
        public string[] GetAssetBundleDepends(string abName)
        {
            AssetBundleInfo info;
            if (m_ABInfoDict.TryGetValue(abName, out info))
            {
                return info.depends;
            }

            return null;
        }

        /// <summary>获取所有已注册的 AB 名称。</summary>
        public List<string> GetAllAssetBundleNames()
        {
            List<string> names = new List<string>(m_ABInfoDict.Count);

            foreach (var kv in m_ABInfoDict)
            {
                names.Add(kv.Key);
            }

            return names;
        }

        bool ParseSingleFile(string filePath)
        {
            byte[] data = ResourceFileReader.ReadAllBytes(filePath);
            bool isDataMissing = data == null;
            if (isDataMissing)
            {
                STLogger.LogErrorF(ResourceDefine.LOG_DB_FILE_NOT_FOUND, filePath);
                m_HasParseError = true;
                return false;
            }

            string str = Encoding.UTF8.GetString(data);
            m_TempABNameList.Clear();

            int pos = 0;
            string abName = string.Empty;

            while (pos < str.Length)
            {
                if (str[pos] == '\r' || str[pos] == '\n')
                {
                    ++pos;
                    continue;
                }

                if (str[pos] == ResourceDefine.FIELD_SEPARATOR)
                {
                    bool isDependHeader = IsABAttrHeader(str, pos, ResourceDefine.DEPEND_ATTR_HEADER, ref pos);
                    if (isDependHeader)
                    {
                        AssetBundleInfo info = new AssetBundleInfo();
                        bool hasOwner = !string.IsNullOrEmpty(abName);
                        if (hasOwner)
                        {
                            hasOwner = m_ABInfoDict.TryGetValue(abName, out info);
                        }

                        if (hasOwner)
                        {
                            info.depends = ReadABAttrStringArray(str, ref pos);
                            m_ABInfoDict[abName] = info;
                        }
                        else
                        {
                            m_HasParseError = true;
                            STLogger.LogError("AssetBundle 数据库依赖行缺少所属 Bundle");
                            SkipLine(str, ref pos);
                        }
                    }
                    else
                    {
                        // 跳过未识别的属性行
                        SkipLine(str, ref pos);
                    }

                    continue;
                }

                abName = ReadABName(str, ref pos);
                ++pos;
                ReadABAttrInt(str, ref pos);

                AssetBundleInfo newInfo = new AssetBundleInfo();
                newInfo.name = abName;
                newInfo.depends = null;
                m_ABInfoDict[abName] = newInfo;
                m_TempABNameList.Add(abName);
            }

            // 将依赖中的整数 ID 还原为实际 AB 名称
            for (int i = 0; i < m_TempABNameList.Count; ++i)
            {
                string name = m_TempABNameList[i];
                AssetBundleInfo info = m_ABInfoDict[name];

                if (info.depends != null)
                {
                    for (int j = 0; j < info.depends.Length; ++j)
                    {
                        info.depends[j] = GetAssetBundleName(m_TempABNameList, info.depends[j]);
                    }
                }

                m_ABInfoDict[name] = info;
            }

            bool parsed = !m_HasParseError;
            return parsed;
        }

        bool IsABAttrHeader(string str, int startPos, string header, ref int pos)
        {
            if (startPos + header.Length >= str.Length)
            {
                return false;
            }

            for (int i = 0; i < header.Length; ++i)
            {
                if (str[startPos + i] != header[i])
                {
                    return false;
                }
            }

            pos = startPos + header.Length;
            return true;
        }

        string ReadABName(string str, ref int pos)
        {
            int startPos = pos;

            for (int i = startPos; i < str.Length; ++i)
            {
                if (str[i] == '\r' || str[i] == '\n' || str[i] == ResourceDefine.FIELD_SEPARATOR)
                {
                    pos = i;
                    return str.Substring(startPos, i - startPos);
                }
            }

            pos = str.Length;
            return string.Empty;
        }

        int ReadABAttrInt(string str, ref int pos)
        {
            int startPos = pos;

            for (int i = startPos; i < str.Length; ++i)
            {
                if (str[i] == '\r' || str[i] == '\n' || str[i] == ResourceDefine.FIELD_SEPARATOR)
                {
                    pos = i;
                    string intStr = str.Substring(startPos, i - startPos);
                    int result;
                    if (int.TryParse(intStr, out result))
                    {
                        return result;
                    }

                    return 0;
                }
            }

            pos = str.Length;
            return 0;
        }

        string[] ReadABAttrStringArray(string str, ref int pos)
        {
            if (str[pos] == '\r' || str[pos] == '\n')
            {
                return null;
            }

            int lastItemPos = pos;
            m_TempStrList.Clear();

            for (int i = pos; i < str.Length; ++i)
            {
                if (str[i] == '\r' || str[i] == '\n')
                {
                    if (i != lastItemPos)
                    {
                        m_TempStrList.Add(str.Substring(lastItemPos, i - lastItemPos));
                    }

                    pos = i;
                    return m_TempStrList.ToArray();
                }

                if (str[i] == ResourceDefine.FIELD_SEPARATOR)
                {
                    if (i != lastItemPos)
                    {
                        m_TempStrList.Add(str.Substring(lastItemPos, i - lastItemPos));
                    }

                    lastItemPos = i + 1;
                }
            }

            pos = str.Length;
            return null;
        }

        void SkipLine(string str, ref int pos)
        {
            for (int i = pos; i < str.Length; ++i)
            {
                if (str[i] == '\r' || str[i] == '\n')
                {
                    pos = i;
                    return;
                }
            }

            pos = str.Length;
        }

        string GetAssetBundleName(List<string> abNameList, string indexStr)
        {
            int index;
            bool isIndexValid = int.TryParse(indexStr, out index);
            if (!isIndexValid)
            {
                return indexStr;
            }

            bool isOutOfRange = index < 0 || index >= abNameList.Count;
            if (isOutOfRange)
            {
                STLogger.LogErrorF(ResourceDefine.LOG_DB_INDEX_OUT_OF_RANGE, indexStr);
                m_HasParseError = true;
                return string.Empty;
            }

            return abNameList[index];
        }
    }
}
