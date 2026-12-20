using System.Collections.Generic;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 三份清单比较后的可执行计划，复用容器以减少每轮更新分配。
    /// </summary>
    public sealed class ResourceUpdatePlan
    {
        /// <summary>需要下载或替换的资源记录，使用传输大小统计流量。</summary>
        readonly List<ResourceFileInfo> m_DownloadFiles;

        /// <summary>需要从外存删除的逻辑路径，用于清理失效或回退包内文件。</summary>
        readonly List<string> m_CleanupFiles;

        /// <summary>服务端存在且无需下载的资源记录，包含包内或外存有效来源。</summary>
        readonly List<ResourceFileInfo> m_UnchangedFiles;

        /// <summary>需要下载或替换的资源记录只读视图。</summary>
        public IReadOnlyList<ResourceFileInfo> downloadFiles
        {
            get { return m_DownloadFiles; }
        }

        /// <summary>需要清理的外存逻辑路径只读视图。</summary>
        public IReadOnlyList<string> cleanupFiles
        {
            get { return m_CleanupFiles; }
        }

        /// <summary>无需下载的服务端文件只读视图。</summary>
        public IReadOnlyList<ResourceFileInfo> unchangedFiles
        {
            get { return m_UnchangedFiles; }
        }

        /// <summary>本轮计划是否包含任意下载或清理工作。</summary>
        public bool hasChanges
        {
            get
            {
                bool hasWork = m_DownloadFiles.Count > 0 || m_CleanupFiles.Count > 0;
                return hasWork;
            }
        }

        /// <summary>本轮待下载对象的传输字节总数。</summary>
        public long downloadTotalBytes
        {
            get
            {
                long totalBytes = 0;
                for (int index = 0; index < m_DownloadFiles.Count; ++index)
                {
                    totalBytes += m_DownloadFiles[index].fileSize;
                }

                return totalBytes;
            }
        }

        /// <summary>
        /// 创建可复用的空更新计划。
        /// </summary>
        public ResourceUpdatePlan()
        {
            m_DownloadFiles = new List<ResourceFileInfo>();
            m_CleanupFiles = new List<string>();
            m_UnchangedFiles = new List<ResourceFileInfo>();
        }

        /// <summary>
        /// 清空上一轮结果，同时保留容器已分配的容量。
        /// </summary>
        public void Reset()
        {
            m_DownloadFiles.Clear();
            m_CleanupFiles.Clear();
            m_UnchangedFiles.Clear();
        }

        /// <summary>
        /// 记录一个需要下载的资源。
        /// </summary>
        /// <param name="fileInfo">服务端资源记录。</param>
        internal void AddDownload(ResourceFileInfo fileInfo)
        {
            m_DownloadFiles.Add(fileInfo);
        }

        /// <summary>
        /// 记录一个需要清理的外存逻辑路径。
        /// </summary>
        /// <param name="fileName">失效的外存逻辑路径。</param>
        internal void AddCleanup(string fileName)
        {
            m_CleanupFiles.Add(fileName);
        }

        /// <summary>
        /// 记录一个无需下载的服务端资源。
        /// </summary>
        /// <param name="fileInfo">服务端资源记录。</param>
        internal void AddUnchanged(ResourceFileInfo fileInfo)
        {
            m_UnchangedFiles.Add(fileInfo);
        }

        /// <summary>
        /// 将三类输出按逻辑路径稳定排序，保证相同输入生成相同计划顺序。
        /// </summary>
        internal void SortForDeterminism()
        {
            m_DownloadFiles.Sort(CompareFileInfoNames);
            m_UnchangedFiles.Sort(CompareFileInfoNames);
            m_CleanupFiles.Sort(System.StringComparer.Ordinal);
        }

        /// <summary>
        /// 按资源逻辑路径比较两条记录。
        /// </summary>
        /// <param name="left">左侧记录。</param>
        /// <param name="right">右侧记录。</param>
        /// <returns>逻辑路径顺序比较结果。</returns>
        static int CompareFileInfoNames(ResourceFileInfo left, ResourceFileInfo right)
        {
            int result = System.StringComparer.Ordinal.Compare(left.name, right.name);
            return result;
        }
    }
}
