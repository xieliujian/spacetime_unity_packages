namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 由项目配置组装完成、供启动节点消费的资源热更提供器。
    /// </summary>
    public sealed class ResourceHotUpdateRuntimeProvider : IResourceHotUpdateRuntimeProvider
    {
        /// <summary>当前配置和编译平台是否启用资源热更。</summary>
        readonly bool m_IsEnabled;

        /// <summary>安装包内是否带有可立即读取的资源基线。</summary>
        readonly bool m_HasInternalResourceBaseline;

        /// <summary>成功组装后的资源更新编排器。</summary>
        readonly ResourceHotUpdateOrchestrator m_Orchestrator;

        /// <summary>配置、包内清单或依赖组装失败时的说明。</summary>
        readonly string m_Error;

        /// <summary>当前配置和编译平台是否启用资源热更。</summary>
        public bool isEnabled
        {
            get { return m_IsEnabled; }
        }

        /// <summary>安装包内是否带有可立即读取的资源基线。</summary>
        public bool hasInternalResourceBaseline
        {
            get { return m_HasInternalResourceBaseline; }
        }

        /// <summary>成功组装后的资源更新编排器。</summary>
        public ResourceHotUpdateOrchestrator orchestrator
        {
            get { return m_Orchestrator; }
        }

        /// <summary>组装失败时的明确错误；成功或禁用时为空字符串。</summary>
        public string error
        {
            get { return m_Error; }
        }

        /// <summary>保存组装结果；调用方负责保证成功状态时编排器非空。</summary>
        /// <param name="isEnabled">是否启用资源热更。</param>
        /// <param name="orchestrator">资源更新编排器，可为空。</param>
        /// <param name="hasInternalResourceBaseline">安装包内是否带有可立即读取的资源基线。</param>
        /// <param name="error">组装错误，可为空。</param>
        internal ResourceHotUpdateRuntimeProvider(
            bool isEnabled,
            ResourceHotUpdateOrchestrator orchestrator,
            bool hasInternalResourceBaseline,
            string error)
        {
            m_IsEnabled = isEnabled;
            m_Orchestrator = orchestrator;
            m_HasInternalResourceBaseline = hasInternalResourceBaseline;
            string safeError = error;
            if (safeError == null)
            {
                safeError = string.Empty;
            }

            m_Error = safeError;
        }
    }
}
