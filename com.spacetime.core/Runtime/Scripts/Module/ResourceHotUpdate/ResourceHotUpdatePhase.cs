namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 多文件资源更新编排的稳定运行阶段。
    /// </summary>
    public enum ResourceHotUpdatePhase
    {
        /// <summary>尚未启动更新。</summary>
        Idle = 0,

        /// <summary>正在下载并解析版本入口。</summary>
        DownloadingEntry = 1,

        /// <summary>正在下载并解析服务端完整清单。</summary>
        DownloadingManifest = 2,

        /// <summary>正在加载、恢复并比较本地清单。</summary>
        PreparingLocalFiles = 3,

        /// <summary>正在清理失效外存文件。</summary>
        CleaningFiles = 4,

        /// <summary>正在下载待更新资源对象。</summary>
        DownloadingFiles = 5,

        /// <summary>正在校验下载、解压并核验资源内容。</summary>
        VerifyingFiles = 6,

        /// <summary>正在暂存并提交已校验资源。</summary>
        InstallingFiles = 7,

        /// <summary>单文件失败后等待下一次自动重试。</summary>
        WaitingRetry = 8,

        /// <summary>正在稳定整理外存清单并切换解析策略。</summary>
        Finalizing = 9,

        /// <summary>本轮更新或版本检查已成功完成。</summary>
        Completed = 10,

        /// <summary>本轮更新失败，可按状态快照决定是否重试。</summary>
        Failed = 11,

        /// <summary>更新成功后的启动阶段正在重载资源加载器和配置表。</summary>
        ReloadingResources = 12,

        /// <summary>更新成功后的启动阶段正在预热 Shader。</summary>
        CompilingShaders = 13,

        /// <summary>更新前后正在解析配置表。</summary>
        LoadingTables = 14,
    }
}
