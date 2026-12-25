using ST.Core.Launch;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 启动节点测试使用的资源热更运行提供器。
    /// </summary>
    public sealed class FakeResourceHotUpdateRuntimeProvider : IResourceHotUpdateRuntimeProvider
    {
        /// <summary>是否启用远端资源热更。</summary>
        readonly bool m_Enabled;

        /// <summary>测试提供的编排器。</summary>
        readonly ResourceHotUpdateOrchestrator m_Orchestrator;

        /// <summary>安装包内是否带有可立即读取的资源基线。</summary>
        readonly bool m_HasInternalResourceBaseline;

        /// <summary>是否启用远端资源热更。</summary>
        public bool isEnabled
        {
            get { return m_Enabled; }
        }

        /// <summary>安装包内是否带有可立即读取的资源基线。</summary>
        public bool hasInternalResourceBaseline
        {
            get { return m_HasInternalResourceBaseline; }
        }

        /// <summary>测试提供的编排器。</summary>
        public ResourceHotUpdateOrchestrator orchestrator
        {
            get { return m_Orchestrator; }
        }

        /// <summary>测试提供器没有配置错误。</summary>
        public string error
        {
            get { return string.Empty; }
        }

        /// <summary>
        /// 创建测试提供器。
        /// </summary>
        /// <param name="enabled">是否启用。</param>
        /// <param name="orchestrator">编排器，可为空。</param>
        /// <param name="hasInternalResourceBaseline">安装包内是否带有可立即读取的资源基线，默认 true。</param>
        public FakeResourceHotUpdateRuntimeProvider(
            bool enabled,
            ResourceHotUpdateOrchestrator orchestrator,
            bool hasInternalResourceBaseline = true)
        {
            m_Enabled = enabled;
            m_Orchestrator = orchestrator;
            m_HasInternalResourceBaseline = hasInternalResourceBaseline;
        }
    }
}
