using UnityEngine;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 使用 Unity 实时运行时钟的资源更新时间源。
    /// </summary>
    public sealed class UnityResourceHotUpdateClock : IResourceHotUpdateClock
    {
        /// <summary>当前 Unity 实时运行秒数。</summary>
        public double realtimeSeconds
        {
            get
            {
                double time = Time.realtimeSinceStartupAsDouble;
                return time;
            }
        }
    }
}
