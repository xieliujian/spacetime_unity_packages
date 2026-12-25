namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 项目启动层向 LaunchModule 注入资源热更能力的窄接口。
    /// </summary>
    public interface IResourceHotUpdateRuntimeProvider
    {
        /// <summary>当前编译平台和构建策略是否启用远端资源热更。</summary>
        bool isEnabled { get; }

        /// <summary>安装包内是否带有可立即读取的资源基线；微信 Pkg 等全量远程加载平台为 false。</summary>
        bool hasInternalResourceBaseline { get; }

        /// <summary>已完成入口、平台适配器和包内清单配置的资源更新编排器。</summary>
        ResourceHotUpdateOrchestrator orchestrator { get; }

        /// <summary>提供器组装失败时的具体错误；成功或禁用时为空字符串。</summary>
        string error { get; }
    }
}
