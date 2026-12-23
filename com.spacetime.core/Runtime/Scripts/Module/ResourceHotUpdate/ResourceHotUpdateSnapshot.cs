namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 供启动展示层读取的不可变资源更新状态快照。
    /// </summary>
    public struct ResourceHotUpdateSnapshot
    {
        /// <summary>当前稳定运行阶段。</summary>
        public ResourceHotUpdatePhase phase { get; internal set; }

        /// <summary>更新编排结论；编排运行中或失败时为 None，成功后供后续启动阶段沿用。</summary>
        public ResourceHotUpdateOutcome outcome { get; internal set; }

        /// <summary>安装包携带或项目层注入的资源基线版本。</summary>
        public int packageVersion { get; internal set; }

        /// <summary>当前进程认可的生效版本；启动时从成功状态恢复且不低于包内基线。</summary>
        public int activeVersion { get; internal set; }

        /// <summary>服务端入口声明的目标版本；入口解析前为 0。</summary>
        public int targetVersion { get; internal set; }

        /// <summary>当前正在探测的入口序号，从 1 开始；未探测时为 0。</summary>
        public int entryProbeAttempt { get; internal set; }

        /// <summary>本轮按顺序探测的入口总数。</summary>
        public int entryProbeTotal { get; internal set; }

        /// <summary>当前探测的入口是否为本地局域网入口。</summary>
        public bool entryProbeIsLocal { get; internal set; }

        /// <summary>本轮计划需要下载的总文件数。</summary>
        public int totalFiles { get; internal set; }

        /// <summary>已经完整校验并提交成功的文件数。</summary>
        public int completedFiles { get; internal set; }

        /// <summary>本轮计划需要下载的传输字节总数。</summary>
        public long totalBytes { get; internal set; }

        /// <summary>已经完整校验并提交成功的传输字节数。</summary>
        public long completedBytes { get; internal set; }

        /// <summary>所有活动文件当前已下载字节总数，不计入完成进度。</summary>
        public long currentFileBytes { get; internal set; }

        /// <summary>当前正在并发下载或校验的活动文件数量。</summary>
        public int activeFileCount { get; internal set; }

        /// <summary>按已验证完成字节和经过时间计算的更新速度，单位为字节每秒。</summary>
        public double downloadSpeed { get; internal set; }

        /// <summary>从本轮开始到当前快照的经过秒数。</summary>
        public double elapsedSeconds { get; internal set; }

        /// <summary>当前下载、校验或失败的逻辑文件路径；无当前文件时为空字符串。</summary>
        public string currentFileName { get; internal set; }

        /// <summary>当前编排累计执行的自动重试次数。</summary>
        public int retryCount { get; internal set; }

        /// <summary>最近一次失败信息；无错误时为 null。</summary>
        public ResourceHotUpdateError error { get; internal set; }

        /// <summary>当前失败是否允许调用 Retry。</summary>
        public bool canRetry { get; internal set; }

        /// <summary>当前计划是否包含至少一项下载或清理工作。</summary>
        public bool hasChanges { get; internal set; }

        /// <summary>当前启动子阶段进度，取值 0 到 1；用于配表解析和 Shader 预热等非下载阶段。</summary>
        public float stageProgress { get; internal set; }

        /// <summary>当前启动子阶段已完成的步骤数。</summary>
        public int completedSteps { get; internal set; }

        /// <summary>当前启动子阶段的总步骤数。</summary>
        public int totalSteps { get; internal set; }

        /// <summary>当前启动子阶段正在处理的表名或预热步骤名。</summary>
        public string currentStepName { get; internal set; }
    }
}
