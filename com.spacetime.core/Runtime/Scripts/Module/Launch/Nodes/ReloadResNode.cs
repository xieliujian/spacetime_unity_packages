using ST.Core.Logging;
using ST.Core.ResourceHotUpdate;
using ST.Core.Table;

namespace ST.Core.Launch
{
    /// <summary>
    /// 在资源更新成功后重载 AssetBundle 加载器与已登记配表。
    /// </summary>
    public sealed class ReloadResNode : LaunchNode
    {
        /// <summary>最近一次启动模块，供重载状态和失败事件上报。</summary>
        LaunchModule m_LaunchModule;

        /// <summary>本节点是否正在向热更面板报告重载阶段。</summary>
        bool m_IsReportingStatus;

        /// <summary>本节点开始处理时的 Unity 运行时间（毫秒）。</summary>
        double m_StartRuntimeMs;

        /// <summary>创建资源重载节点。</summary>
        public ReloadResNode() : base(LaunchDefine.k_ReloadRes)
        {
        }

        /// <summary>在资源更新或微信首次外部资源引导时重建加载器并触发配表加载。</summary>
        protected override void OnStart()
        {
            m_StartRuntimeMs = UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d;
            LaunchModule launchModule = LaunchModule.S;
            m_LaunchModule = launchModule;
            m_IsReportingStatus = CanReportStartupStatus(launchModule);
            ResourceModule resourceModule = ResourceModule.instance;
            bool hasResourceModule = resourceModule != null;
            bool needsExternalBootstrap = false;
            if (hasResourceModule)
            {
                bool hasExistingError = resourceModule.hasInitError;
                if (hasExistingError)
                {
                    FailWithStatus(resourceModule.initError);
                    return;
                }

                needsExternalBootstrap = resourceModule.isAwaitingExternalResourceBootstrap;
            }

            bool hasChanges = HasResourceChanges(launchModule);
            bool shouldInitializeResources = hasChanges || needsExternalBootstrap;
            if (!shouldInitializeResources)
            {
                Complete();
                return;
            }

            STLogger.LogInfoF(
                "[Launch] ReloadRes 开始处理资源：Updated={0}，ExternalBootstrap={1}，Unity运行={2:F0}ms",
                hasChanges, needsExternalBootstrap, m_StartRuntimeMs);

            if (m_IsReportingStatus)
            {
                m_LaunchModule.PublishResourceStartupPhase(ResourceHotUpdatePhase.ReloadingResources);
            }

            if (hasResourceModule)
            {
                resourceModule.DoClose();
                resourceModule.DoInit();
                bool hasReloadError = resourceModule.hasInitError;
                if (hasReloadError)
                {
                    FailWithStatus(resourceModule.initError);
                    return;
                }
            }

            AudioModule audioModule = AudioModule.S;
            bool hasAudioModule = audioModule != null;
            if (hasAudioModule)
            {
                STLogger.LogInfo("[Launch] ReloadRes 通知音频模块加载更新后的 UI 银行。");
                audioModule.ReloadUIBanks();
            }

            TableModule tableModule = TableModule.S;
            bool hasTables = tableModule != null && tableModule.registeredTableCount > 0;
            if (!hasTables)
            {
                CompleteWithStatus();
                return;
            }

            bool isTableLoading = tableModule.isLoading;
            if (isTableLoading)
            {
                FailWithStatus("数据表仍在加载，无法启动热更重载");
                return;
            }

            tableModule.ReloadAll();
            PublishTableProgress(tableModule);
            CheckTableResult(tableModule);
        }

        /// <summary>等待分帧配表重载完成并检查错误。</summary>
        protected override void OnUpdate()
        {
            TableModule tableModule = TableModule.S;
            bool hasTableModule = tableModule != null;
            if (!hasTableModule)
            {
                FailWithStatus("数据表模块在重载期间丢失");
                return;
            }

            bool isTableLoading = tableModule.isLoading;
            if (isTableLoading)
            {
                PublishTableProgress(tableModule);
            }

            CheckTableResult(tableModule);
        }

        /// <summary>把配表重载的当前表名、数量和进度转发给启动展示层。</summary>
        /// <param name="tableModule">正在重载的数据表模块。</param>
        void PublishTableProgress(TableModule tableModule)
        {
            bool hasLaunchModule = m_LaunchModule != null;
            bool shouldReport = m_IsReportingStatus && hasLaunchModule;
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

        /// <summary>判断本轮资源更新是否需要刷新加载缓存。</summary>
        /// <returns>快照结论为 Updated 时返回 <c>true</c>。</returns>
        static bool HasResourceChanges(LaunchModule launchModule)
        {
            bool hasLaunchModule = launchModule != null;
            ResourceHotUpdateOutcome outcome = ResourceHotUpdateOutcome.None;
            if (hasLaunchModule)
            {
                outcome = launchModule.resourceUpdateSnapshot.outcome;
            }

            bool hasChanges = outcome == ResourceHotUpdateOutcome.Updated;
            return hasChanges;
        }

        /// <summary>配表批次结束后根据结果完成或失败。</summary>
        /// <param name="tableModule">当前数据表模块。</param>
        void CheckTableResult(TableModule tableModule)
        {
            bool isLoading = tableModule.isLoading;
            if (isLoading)
            {
                return;
            }

            bool hasError = tableModule.hasError;
            if (hasError)
            {
                FailWithStatus(tableModule.error);
                return;
            }

            CompleteWithStatus();
        }

        /// <summary>判断启动快照是否处于可向面板报告重载阶段的成功结论。</summary>
        /// <param name="launchModule">当前启动模块。</param>
        /// <returns>存在已完成且可继续显示的更新结论时返回 true。</returns>
        static bool CanReportStartupStatus(LaunchModule launchModule)
        {
            bool hasLaunchModule = launchModule != null;
            if (!hasLaunchModule)
            {
                return false;
            }

            ResourceHotUpdateSnapshot snapshot = launchModule.resourceUpdateSnapshot;
            bool isCompleted = snapshot.phase == ResourceHotUpdatePhase.Completed;
            bool hasUpdated = snapshot.outcome == ResourceHotUpdateOutcome.Updated;
            bool hasUpToDate = snapshot.outcome == ResourceHotUpdateOutcome.UpToDate;
            bool hasOutcome = hasUpdated || hasUpToDate;
            bool canReport = isCompleted && hasOutcome;
            return canReport;
        }

        /// <summary>结束重载状态，恢复成功阶段并完成启动节点。</summary>
        void CompleteWithStatus()
        {
            double elapsedMs = UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d - m_StartRuntimeMs;
            STLogger.LogInfoF("[Launch] ReloadRes 完成，耗时={0:F0}ms，Unity运行={1:F0}ms",
                elapsedMs, UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d);
            bool hasReport = m_IsReportingStatus && m_LaunchModule != null;
            if (hasReport)
            {
                m_IsReportingStatus = false;
                m_LaunchModule.PublishResourceStartupPhase(ResourceHotUpdatePhase.Completed);
            }

            Complete();
        }

        /// <summary>重载失败时先向面板发布错误，再结束启动节点。</summary>
        /// <param name="errorMessage">重载失败说明。</param>
        void FailWithStatus(string errorMessage)
        {
            double elapsedMs = UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d - m_StartRuntimeMs;
            STLogger.LogErrorF("[Launch] ReloadRes 失败：{0}，耗时={1:F0}ms，Unity运行={2:F0}ms",
                errorMessage, elapsedMs, UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d);
            bool hasLaunchModule = m_LaunchModule != null;
            bool shouldReport = m_IsReportingStatus && hasLaunchModule;
            if (shouldReport)
            {
                m_IsReportingStatus = false;
                m_LaunchModule.PublishResourceStartupFailure(errorMessage);
            }

            Fail(errorMessage);
        }
    }
}
