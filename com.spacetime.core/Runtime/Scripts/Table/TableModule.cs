using System;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core.Table
{
    /// <summary>
    /// 数据表模块，负责登记表的文本与二进制解析回调，并按帧预算分帧加载配置文件。
    /// <para>
    /// 表逻辑路径固定为 <c>config/表名.txt</c> 或 <c>config/表名.bytes</c>，由 FileMgr 解析外存或包内路径。
    /// 使用 <c>USE_TABLE_BYTES</c> 或 <c>FORCE_TABLE_BYTES_FILE</c> 宏时读取二进制文件，否则读取文本文件。
    /// </para>
    /// </summary>
    public partial class TableModule : ILogicModule
    {
        /// <summary>创建模块并登记为全局实例。</summary>
        public TableModule()
        {
            s_Instance = this;
        }

        /// <summary>
        /// 登记一张数据表。重复登记同名表时覆盖旧回调，并把该表标记为未加载。
        /// </summary>
        /// <param name="tableName">表名，与配置文件同名。</param>
        /// <param name="textParser">文本表解析回调，可为 null。</param>
        /// <param name="binaryParser">二进制表解析回调，可为 null。</param>
        /// <param name="isOptional">为 <c>true</c> 时加载失败只记录警告，不中断批次。</param>
        public void RegisterTable(string tableName, Run<string> textParser,
            Run<DataStreamReader, int> binaryParser, bool isOptional = false)
        {
            bool isNameEmpty = string.IsNullOrEmpty(tableName);
            if (isNameEmpty)
            {
                STLogger.LogError("TableModule.RegisterTable 收到空表名，已忽略。");
                return;
            }

            bool hasParser = textParser != null || binaryParser != null;
            if (!hasParser)
            {
                STLogger.LogErrorF("TableModule.RegisterTable 没有提供解析回调：{0}", tableName);
                return;
            }

            TableRegisterInfo info;
            bool isRegistered = m_TableMap.TryGetValue(tableName, out info);
            if (!isRegistered)
            {
                info = new TableRegisterInfo();
                info.tableName = tableName;
                m_TableOrder.Add(tableName);
                m_TableMap[tableName] = info;
            }

            info.textParser = textParser;
            info.binaryParser = binaryParser;
            info.isOptional = isOptional;
            info.isLoaded = false;
        }

        /// <summary>
        /// 加载全部尚未加载的登记表。已经在加载中时重复调用会被忽略。
        /// </summary>
        public void LoadAll()
        {
            if (m_IsLoading)
            {
                STLogger.LogWarning("TableModule.LoadAll 正在加载中，重复调用被忽略。");
                return;
            }

            ResetBatchState();

            for (int i = 0; i < m_TableOrder.Count; i++)
            {
                string tableName = m_TableOrder[i];
                TableRegisterInfo info = m_TableMap[tableName];
                bool isLoaded = info.isLoaded;
                if (isLoaded)
                {
                    continue;
                }

                EnqueueTable(info);
            }

            bool hasPendingTable = m_TotalCount > 0;
            m_IsLoading = hasPendingTable;
            m_CurrentTableName = string.Empty;
            if (!hasPendingTable)
            {
                m_Progress = 1f;
            }
        }

        /// <summary>
        /// 将所有已登记表标记为未加载并重新入队，用于资源热更后的配置重载。
        /// </summary>
        public void ReloadAll()
        {
            if (m_IsLoading)
            {
                STLogger.LogWarning("TableModule.ReloadAll 正在加载中，重复调用被忽略。");
                return;
            }

            ResetBatchState();
            for (int i = 0; i < m_TableOrder.Count; i++)
            {
                string tableName = m_TableOrder[i];
                TableRegisterInfo info = m_TableMap[tableName];
                info.isLoaded = false;
                EnqueueTable(info);
            }

            bool hasPendingTable = m_TotalCount > 0;
            m_IsLoading = hasPendingTable;
            m_CurrentTableName = string.Empty;
            if (!hasPendingTable)
            {
                m_Progress = 1f;
            }
        }

        /// <summary>
        /// 加载单张表。表已经加载或已在队列中时不会重复入队。
        /// </summary>
        /// <param name="tableName">已登记的表名。</param>
        /// <returns>表已登记且无需立即重复加载时返回 true。</returns>
        public bool LoadTable(string tableName)
        {
            TableRegisterInfo info;
            bool isRegistered = TryGetTableInfo(tableName, out info);
            if (!isRegistered)
            {
                STLogger.LogWarningF("TableModule.LoadTable 未登记表：{0}", tableName);
                return false;
            }

            bool isLoaded = info.isLoaded;
            if (isLoaded)
            {
                return true;
            }

            EnsureLoadingState();
            EnqueueTable(info);
            return true;
        }

        /// <summary>
        /// 重新加载单张表，下一次逐帧更新时按分帧规则执行。
        /// </summary>
        /// <param name="tableName">已登记的表名。</param>
        /// <returns>表已登记时返回 true。</returns>
        public bool ReloadTable(string tableName)
        {
            TableRegisterInfo info;
            bool isRegistered = TryGetTableInfo(tableName, out info);
            if (!isRegistered)
            {
                STLogger.LogWarningF("TableModule.ReloadTable 未登记表：{0}", tableName);
                return false;
            }

            info.isLoaded = false;
            EnsureLoadingState();
            EnqueueTable(info);
            return true;
        }

        /// <summary>
        /// 查询表是否已经成功加载。
        /// </summary>
        /// <param name="tableName">表名。</param>
        /// <returns>表已加载时返回 true。</returns>
        public bool IsLoaded(string tableName)
        {
            TableRegisterInfo info;
            bool isRegistered = TryGetTableInfo(tableName, out info);
            bool isLoaded = isRegistered && info.isLoaded;
            return isLoaded;
        }

        /// <summary>
        /// 获取表文件的完整路径，根据编译宏选择文本或二进制后缀。
        /// </summary>
        /// <param name="tableName">表名。</param>
        /// <returns>可直接交给文件读取 API 的完整路径。</returns>
        public string GetTablePath(string tableName)
        {
            string suffix = string.Empty;

#if USE_TABLE_BYTES || FORCE_TABLE_BYTES_FILE
            suffix = ".bytes";
#else
            suffix = ".txt";
#endif

            string relativePath = string.Concat("config/", tableName, suffix);
            string tablePath = FileMgr.GetResPathInPersistentOrStream(relativePath);
            return tablePath;
        }

        /// <summary>模块初始化阶段不加载表，由启动节点统一驱动。</summary>
        public override void DoInit()
        {
        }

        /// <summary>按帧预算处理待加载表，每帧至少处理一张表。</summary>
        public override void DoUpdate()
        {
            bool isIdle = !m_IsLoading;
            if (isIdle)
            {
                return;
            }

            double frameStartTime = Time.realtimeSinceStartupAsDouble;

            while (m_PendingQueue.Count > 0)
            {
                string tableName = m_PendingQueue.Dequeue();
                TableRegisterInfo info;
                bool isRegistered = m_TableMap.TryGetValue(tableName, out info);
                if (!isRegistered)
                {
                    continue;
                }

                info.isQueued = false;
                m_CurrentTableName = tableName;
                bool isSucceeded = LoadTableInternal(info);
                m_CompletedCount++;

                bool hasTotal = m_TotalCount > 0;
                if (hasTotal)
                {
                    m_Progress = (float)m_CompletedCount / m_TotalCount;
                }

                bool isFailed = !isSucceeded;
                if (isFailed)
                {
                    bool isOptional = info.isOptional;
                    if (isOptional)
                    {
                        STLogger.LogWarningF("可选数据表加载失败，已跳过：{0}", info.tableName);
                    }
                    else
                    {
                        m_HasError = true;
                        m_Error = string.Format("数据表加载失败：{0}", info.tableName);
                        m_IsLoading = false;
                        m_Progress = 1f;
                        return;
                    }
                }

                double elapsedMilliseconds = (Time.realtimeSinceStartupAsDouble - frameStartTime) * 1000.0;
                bool isBudgetExceeded = elapsedMilliseconds >= m_FrameBudgetMilliseconds;
                if (isBudgetExceeded)
                {
                    break;
                }
            }

            bool isFinished = m_PendingQueue.Count == 0;
            if (isFinished)
            {
                m_IsLoading = false;
                m_Progress = 1f;
                m_CurrentTableName = string.Empty;
            }
        }

        /// <summary>停止分帧加载并清空注册表。</summary>
        public override void DoClose()
        {
            m_PendingQueue.Clear();
            m_TableMap.Clear();
            m_TableOrder.Clear();
            m_IsLoading = false;
            m_HasError = false;
            m_Error = string.Empty;
            m_TotalCount = 0;
            m_CompletedCount = 0;
            m_Progress = 0f;
            m_CurrentTableName = string.Empty;

            bool isCurrentInstance = s_Instance == this;
            if (isCurrentInstance)
            {
                s_Instance = null;
            }
        }

        /// <summary>清空上一批次的状态，为新的加载批次做准备。</summary>
        void ResetBatchState()
        {
            m_PendingQueue.Clear();
            m_HasError = false;
            m_Error = string.Empty;
            m_TotalCount = 0;
            m_CompletedCount = 0;
            m_Progress = 0f;
            m_CurrentTableName = string.Empty;

            for (int i = 0; i < m_TableOrder.Count; i++)
            {
                TableRegisterInfo info = m_TableMap[m_TableOrder[i]];
                info.isQueued = false;
            }
        }

        /// <summary>空闲状态下启动新批次前重置状态，加载中则保持当前批次累计。</summary>
        void EnsureLoadingState()
        {
            bool isIdle = !m_IsLoading;
            if (!isIdle)
            {
                return;
            }

            m_HasError = false;
            m_Error = string.Empty;
            m_TotalCount = 0;
            m_CompletedCount = 0;
            m_Progress = 0f;
        }

        /// <summary>把表加入待加载队列并更新批次总数。</summary>
        /// <param name="info">待加载表的注册信息。</param>
        void EnqueueTable(TableRegisterInfo info)
        {
            bool isQueued = info.isQueued;
            if (isQueued)
            {
                return;
            }

            info.isQueued = true;
            m_PendingQueue.Enqueue(info.tableName);
            m_TotalCount++;
            m_IsLoading = true;
        }

        /// <summary>按宏选择文本或二进制方式读取并解析单张表。</summary>
        /// <param name="info">待加载表的注册信息。</param>
        /// <returns>加载并解析成功时返回 true。</returns>
        bool LoadTableInternal(TableRegisterInfo info)
        {
            string tablePath = GetTablePath(info.tableName);

            try
            {
#if USE_TABLE_BYTES || FORCE_TABLE_BYTES_FILE
                bool hasBinaryParser = info.binaryParser != null;
                if (!hasBinaryParser)
                {
                    STLogger.LogErrorF("数据表没有提供二进制解析回调：{0}", info.tableName);
                    return false;
                }

                byte[] fileData = TableLoader.LoadBytes(tablePath);
                StblReader stblReader = new StblReader(fileData);
                info.binaryParser(stblReader.reader, stblReader.rowCount);
#else
                bool hasTextParser = info.textParser != null;
                if (!hasTextParser)
                {
                    STLogger.LogErrorF("数据表没有提供文本解析回调：{0}", info.tableName);
                    return false;
                }

                string text = TableLoader.LoadText(tablePath);
                info.textParser(text);
#endif

                info.isLoaded = true;
                return true;
            }
            catch (Exception exception)
            {
                STLogger.LogErrorF("数据表加载异常：{0}，路径：{1}，错误：{2}",
                    info.tableName, tablePath, exception);
                return false;
            }
        }

        /// <summary>按表名查找注册信息。</summary>
        /// <param name="tableName">表名。</param>
        /// <param name="info">找到的注册信息。</param>
        /// <returns>找到时返回 true。</returns>
        bool TryGetTableInfo(string tableName, out TableRegisterInfo info)
        {
            bool isNameEmpty = string.IsNullOrEmpty(tableName);
            if (isNameEmpty)
            {
                info = null;
                return false;
            }

            bool isFound = m_TableMap.TryGetValue(tableName, out info);
            return isFound;
        }
    }
}
