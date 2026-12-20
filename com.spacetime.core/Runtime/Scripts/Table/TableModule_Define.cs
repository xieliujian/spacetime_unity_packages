using System.Collections.Generic;

namespace ST.Core.Table
{
    /// <summary>
    /// 数据表模块成员定义部分，集中存放全局实例、注册信息与分帧加载状态。
    /// </summary>
    public partial class TableModule
    {
        /// <summary>默认每帧加载预算，单位毫秒。</summary>
        const float DEFAULT_FRAME_BUDGET_MILLISECONDS = 8f;

        /// <summary>当前实例的全局引用，由构造函数赋值。</summary>
        static TableModule s_Instance;

        /// <summary>按表名索引的注册信息，表名比较忽略大小写。</summary>
        readonly Dictionary<string, TableRegisterInfo> m_TableMap =
            new Dictionary<string, TableRegisterInfo>(
                CommonDefine.s_ListConst_32,
                System.StringComparer.OrdinalIgnoreCase);

        /// <summary>按注册顺序排列的表名，保证加载顺序稳定。</summary>
        readonly List<string> m_TableOrder = new List<string>(CommonDefine.s_ListConst_32);

        /// <summary>等待加载的表名队列。</summary>
        readonly Queue<string> m_PendingQueue = new Queue<string>(CommonDefine.s_ListConst_32);

        /// <summary>当前是否处于加载批次中。</summary>
        bool m_IsLoading;

        /// <summary>当前批次是否出现必选表加载失败。</summary>
        bool m_HasError;

        /// <summary>失败信息，无错误时为空字符串。</summary>
        string m_Error = string.Empty;

        /// <summary>当前批次登记的表总数。</summary>
        int m_TotalCount;

        /// <summary>当前批次已处理的表数量。</summary>
        int m_CompletedCount;

        /// <summary>当前批次进度，取值 0 到 1。</summary>
        float m_Progress;

        /// <summary>当前正在解析的数据表名；空闲时为空字符串。</summary>
        string m_CurrentTableName = string.Empty;

        /// <summary>每帧用于表加载的时间预算，单位毫秒。</summary>
        float m_FrameBudgetMilliseconds = DEFAULT_FRAME_BUDGET_MILLISECONDS;

        /// <summary>数据表模块的全局实例。</summary>
        public static TableModule S
        {
            get
            {
                return s_Instance;
            }
        }

        /// <summary>当前是否正在加载数据表。</summary>
        public bool isLoading
        {
            get
            {
                return m_IsLoading;
            }
        }

        /// <summary>当前批次是否出现必选表加载失败。</summary>
        public bool hasError
        {
            get
            {
                return m_HasError;
            }
        }

        /// <summary>当前批次的失败信息，无错误时为空字符串。</summary>
        public string error
        {
            get
            {
                return m_Error;
            }
        }

        /// <summary>当前批次进度，取值 0 到 1。</summary>
        public float progress
        {
            get
            {
                return m_Progress;
            }
        }

        /// <summary>当前批次登记的表总数。</summary>
        public int totalTableCount
        {
            get
            {
                return m_TotalCount;
            }
        }

        /// <summary>当前批次已处理的表数量。</summary>
        public int completedTableCount
        {
            get
            {
                return m_CompletedCount;
            }
        }

        /// <summary>当前正在解析的数据表名；顶部更新读取，空闲时为空字符串。</summary>
        public string currentTableName
        {
            get
            {
                return m_CurrentTableName;
            }
        }

        /// <summary>已注册表的数量。</summary>
        public int registeredTableCount
        {
            get
            {
                return m_TableMap.Count;
            }
        }

        /// <summary>每帧用于表加载的时间预算，单位毫秒，最小值为 0.5 毫秒。</summary>
        public float frameBudgetMilliseconds
        {
            get
            {
                return m_FrameBudgetMilliseconds;
            }
            set
            {
                float safeValue = value;
                bool isTooSmall = safeValue < 0.5f;
                if (isTooSmall)
                {
                    safeValue = 0.5f;
                }

                m_FrameBudgetMilliseconds = safeValue;
            }
        }

        /// <summary>
        /// 单张数据表的注册信息，保存表名、解析回调与加载状态。
        /// </summary>
        class TableRegisterInfo
        {
            /// <summary>表名，与配置文件同名。</summary>
            public string tableName;

            /// <summary>文本表解析回调。</summary>
            public Run<string> textParser;

            /// <summary>STBL 二进制表解析回调，参数为行读取器与行数。</summary>
            public Run<DataStreamReader, int> binaryParser;

            /// <summary>为 <c>true</c> 时加载失败只记录警告，不中断批次。</summary>
            public bool isOptional;

            /// <summary>是否已经成功加载。</summary>
            public bool isLoaded;

            /// <summary>是否已经在待加载队列中。</summary>
            public bool isQueued;
        }
    }
}
