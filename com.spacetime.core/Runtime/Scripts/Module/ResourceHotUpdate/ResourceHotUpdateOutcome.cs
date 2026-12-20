namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 一次成功编排最终产生的资源更新结论。
    /// </summary>
    public enum ResourceHotUpdateOutcome
    {
        /// <summary>尚未完成或更新失败，没有成功结论。</summary>
        None = 0,

        /// <summary>当前资源已与服务端目标清单一致。</summary>
        UpToDate = 1,

        /// <summary>本轮完成了资源清理、安装或两者同时发生。</summary>
        Updated = 2,
    }
}
