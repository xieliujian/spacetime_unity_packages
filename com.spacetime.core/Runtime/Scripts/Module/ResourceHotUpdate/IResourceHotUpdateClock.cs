namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 为速度统计和重试等待提供可替换的单调时间源。
    /// </summary>
    public interface IResourceHotUpdateClock
    {
        /// <summary>当前单调时间秒数。</summary>
        double realtimeSeconds { get; }
    }
}
