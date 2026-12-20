using System;
using System.Collections.Generic;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 包内、外存或服务端资源文件记录集合，保持文件名唯一并提供无分配查找。
    /// </summary>
    public sealed class ResourceFileList
    {
        /// <summary>按写入顺序保存的记录；服务端清单保持解析顺序，外存清单在整理后按路径排序。</summary>
        readonly List<ResourceFileInfo> m_Files;

        /// <summary>按逻辑路径索引的记录表，用于差异计算和 FileMgr 解析。</summary>
        readonly Dictionary<string, ResourceFileInfo> m_FilesByName;

        /// <summary>集合中的资源记录总数。</summary>
        public int count
        {
            get { return m_Files.Count; }
        }

        /// <summary>只读记录视图，不复制底层容器。</summary>
        public IReadOnlyList<ResourceFileInfo> files
        {
            get { return m_Files; }
        }

        /// <summary>
        /// 创建空文件记录集合。
        /// </summary>
        internal ResourceFileList()
        {
            m_Files = new List<ResourceFileInfo>();
            m_FilesByName = new Dictionary<string, ResourceFileInfo>(StringComparer.Ordinal);
        }

        /// <summary>
        /// 按逻辑路径查询资源记录。
        /// </summary>
        /// <param name="fileName">已校验的逻辑相对路径。</param>
        /// <param name="fileInfo">命中时返回记录；未命中时为 null。</param>
        /// <returns>存在同名记录时返回 <c>true</c>。</returns>
        public bool TryGet(string fileName, out ResourceFileInfo fileInfo)
        {
            if (fileName == null)
            {
                fileInfo = null;
                return false;
            }

            bool hasFile = m_FilesByName.TryGetValue(fileName, out fileInfo);
            return hasFile;
        }

        /// <summary>
        /// 判断集合中是否存在指定逻辑路径。
        /// </summary>
        /// <param name="fileName">逻辑相对路径。</param>
        /// <returns>存在记录时返回 <c>true</c>。</returns>
        public bool Contains(string fileName)
        {
            if (fileName == null)
            {
                return false;
            }

            bool containsFile = m_FilesByName.ContainsKey(fileName);
            return containsFile;
        }

        /// <summary>
        /// 追加解析器生成的记录；调用方负责事先进行唯一性校验。
        /// </summary>
        /// <param name="fileInfo">待追加记录。</param>
        internal void AddParsed(ResourceFileInfo fileInfo)
        {
            m_FilesByName.Add(fileInfo.name, fileInfo);
            m_Files.Add(fileInfo);
        }

        /// <summary>
        /// 用后出现的记录替换同名记录，供外存追加日志按最后一条生效恢复。
        /// </summary>
        /// <param name="fileInfo">最新记录。</param>
        internal void Upsert(ResourceFileInfo fileInfo)
        {
            bool hasOldFile = m_FilesByName.TryGetValue(fileInfo.name, out ResourceFileInfo oldFile);
            if (!hasOldFile)
            {
                m_FilesByName.Add(fileInfo.name, fileInfo);
                m_Files.Add(fileInfo);
                return;
            }

            m_FilesByName[fileInfo.name] = fileInfo;
            int oldIndex = m_Files.IndexOf(oldFile);
            m_Files[oldIndex] = fileInfo;
        }

        /// <summary>
        /// 从集合中移除指定逻辑路径，不影响磁盘文件。
        /// </summary>
        /// <param name="fileName">待移除的逻辑路径。</param>
        /// <returns>实际移除记录时返回 <c>true</c>。</returns>
        internal bool Remove(string fileName)
        {
            bool hasFile = m_FilesByName.TryGetValue(fileName, out ResourceFileInfo oldFile);
            if (!hasFile)
            {
                return false;
            }

            m_FilesByName.Remove(fileName);
            m_Files.Remove(oldFile);
            return true;
        }

        /// <summary>
        /// 清空集合，供恢复后重新整理外存清单使用。
        /// </summary>
        internal void Clear()
        {
            m_FilesByName.Clear();
            m_Files.Clear();
        }
    }
}
