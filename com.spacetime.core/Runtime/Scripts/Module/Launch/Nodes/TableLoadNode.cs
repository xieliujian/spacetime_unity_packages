using ST.Core.ResourceHotUpdate;
using ST.Core.Table;

namespace ST.Core.Launch
{
    /// <summary>
    /// 数据表加载节点，启动 <see cref="TableModule"/> 的分帧加载并等待完成。
    /// </summary>
    public sealed class TableLoadNode : LaunchNode
    {
        /// <summary>用于上报配表解析进度的启动模块。</summary>
        LaunchModule m_LaunchModule;

        /// <summary>当前节点是否向热更启动面板上报进度。</summary>
        bool m_IsReportingProgress;

        /// <summary>创建数据表加载节点。</summary>
        public TableLoadNode() : base(LaunchDefine.k_TableLoad)
        {
        }

        /// <summary>启动数据表加载；没有登记表时直接完成。</summary>
        protected override void OnStart()
        {
            ResourceModule resourceModule = ResourceModule.instance;
            bool isAwaitingExternalBootstrap = resourceModule != null &&
                resourceModule.isAwaitingExternalResourceBootstrap;
            if (isAwaitingExternalBootstrap)
            {
                // 微信 Pkg 包内没有配表基线，由 Update 下载后的 ReloadResNode 首次加载。
                Complete();
                return;
            }

            TableModule tableModule = TableModule.S;
            bool hasTableModule = tableModule != null;
            if (!hasTableModule)
            {
                Fail("TableModule 未注册，无法加载数据表。");
                return;
            }

            m_LaunchModule = LaunchModule.S;
            bool hasLaunchModule = m_LaunchModule != null;
            m_IsReportingProgress = hasLaunchModule && m_LaunchModule.isResourceHotUpdateEnabled;
            tableModule.LoadAll();
            PublishTableProgress(tableModule);
            CheckLoadResult(tableModule);
        }

        /// <summary>逐帧检查加载状态，加载结束后完成或失败。</summary>
        protected override void OnUpdate()
        {
            TableModule tableModule = TableModule.S;
            bool hasTableModule = tableModule != null;
            if (!hasTableModule)
            {
                PublishFailure("TableModule 未注册，无法加载数据表。");
                Fail("TableModule 未注册，无法加载数据表。");
                return;
            }

            bool isStillLoading = tableModule.isLoading;
            if (isStillLoading)
            {
                PublishTableProgress(tableModule);
                return;
            }

            CheckLoadResult(tableModule);
        }

        /// <summary>根据表模块状态结束节点。</summary>
        /// <param name="tableModule">当前数据表模块。</param>
        void CheckLoadResult(TableModule tableModule)
        {
            bool isStillLoading = tableModule.isLoading;
            if (isStillLoading)
            {
                PublishTableProgress(tableModule);
                return;
            }

            bool hasError = tableModule.hasError;
            if (hasError)
            {
                PublishFailure(tableModule.error);
                Fail(tableModule.error);
                return;
            }

            bool hasLaunchModule = m_LaunchModule != null;
            bool shouldReportCompleted = m_IsReportingProgress && hasLaunchModule;
            if (shouldReportCompleted)
            {
                m_LaunchModule.PublishResourceStartupPhase(ResourceHotUpdatePhase.Completed);
            }

            Complete();
        }

        /// <summary>把数据表模块当前解析数量转发给启动展示层。</summary>
        /// <param name="tableModule">正在加载的数据表模块。</param>
        void PublishTableProgress(TableModule tableModule)
        {
            bool hasLaunchModule = m_LaunchModule != null;
            bool shouldReport = m_IsReportingProgress && hasLaunchModule;
            if (!shouldReport)
            {
                return;
            }

            int completed = tableModule.completedTableCount;
            int total = tableModule.totalTableCount;
            float progress = tableModule.progress;
            string currentTableName = tableModule.currentTableName;
            m_LaunchModule.PublishResourceStartupProgress(
                ResourceHotUpdatePhase.LoadingTables,
                completed,
                total,
                progress,
                currentTableName);
        }

        /// <summary>配表加载失败时向启动展示层发布不可重试错误。</summary>
        /// <param name="errorMessage">失败说明。</param>
        void PublishFailure(string errorMessage)
        {
            bool hasLaunchModule = m_LaunchModule != null;
            bool shouldReport = m_IsReportingProgress && hasLaunchModule;
            if (!shouldReport)
            {
                return;
            }

            m_LaunchModule.PublishResourceStartupFailure(errorMessage);
        }
    }
}
