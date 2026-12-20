using System;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 资源热更编排测试使用的可推进时钟。
    /// </summary>
    public sealed class FakeResourceHotUpdateClock : IResourceHotUpdateClock
    {
        /// <summary>当前测试时间秒数。</summary>
        double m_Time;

        /// <summary>每次读取时钟时自动推进的秒数，默认不自动推进。</summary>
        double m_StepOnEachReadSeconds;

        /// <summary>当前测试时间秒数。</summary>
        public double realtimeSeconds
        {
            get
            {
                double currentTime = m_Time;
                m_Time += m_StepOnEachReadSeconds;
                return currentTime;
            }
        }

        /// <summary>
        /// 设置每次读取时钟时自动推进的秒数，供同步协程测试验证速度。
        /// </summary>
        /// <param name="seconds">每次读取推进秒数。</param>
        public void SetStepOnEachRead(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            m_StepOnEachReadSeconds = seconds;
        }

        /// <summary>
        /// 向前推进测试时间。
        /// </summary>
        /// <param name="seconds">推进秒数。</param>
        public void Advance(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            m_Time += seconds;
        }
    }
}
