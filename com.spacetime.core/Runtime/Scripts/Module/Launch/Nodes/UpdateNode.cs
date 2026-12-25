using System;
using System.Collections;
using System.Collections.Generic;
using ST.Core.Logging;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Launch
{
    /// <summary>
    /// 在启动流程中驱动资源热更编排器，并在成功后注册 FileMgr 外存解析策略。
    /// </summary>
    public sealed class UpdateNode : LaunchNode
    {
        /// <summary>项目启动层注入的资源热更提供器。</summary>
        IResourceHotUpdateRuntimeProvider m_Provider;

        /// <summary>当前启用的资源更新编排器。</summary>
        ResourceHotUpdateOrchestrator m_Orchestrator;

        /// <summary>启动前恢复外存清单失败时保存的配置错误。</summary>
        ResourceHotUpdateError m_PreparationError;

        /// <summary>按嵌套顺序保存待推进的枚举器栈。</summary>
        readonly Stack<IEnumerator> m_CoroutineStack = new Stack<IEnumerator>();

        /// <summary>编排器状态快照事件。</summary>
        readonly RunEvent<ResourceHotUpdateSnapshot> m_SnapshotChangedEvent =
            new RunEvent<ResourceHotUpdateSnapshot>();

        /// <summary>最近一次收到的资源更新快照。</summary>
        ResourceHotUpdateSnapshot m_Snapshot;

        /// <summary>当前编排是否已经回调终态。</summary>
        bool m_CallbackReceived;

        /// <summary>最近一次编排回调是否成功。</summary>
        bool m_CallbackSuccess;

        /// <summary>是否停在失败快照并等待外部重试。</summary>
        bool m_WaitingRetry;

        /// <summary>当前资源更新状态快照。</summary>
        public ResourceHotUpdateSnapshot snapshot
        {
            get { return m_Snapshot; }
        }

        /// <summary>资源更新状态快照变更事件。</summary>
        public RunEvent<ResourceHotUpdateSnapshot> snapshotChangedEvent
        {
            get { return m_SnapshotChangedEvent; }
        }

        /// <summary>创建资源更新启动节点。</summary>
        public UpdateNode() : base(LaunchDefine.k_Update)
        {
        }

        /// <summary>
        /// 注入项目层构造的资源热更提供器；只允许在节点启动前设置。
        /// </summary>
        /// <param name="provider">资源热更提供器，可为空表示关闭。</param>
        public void SetResourceHotUpdateRuntimeProvider(IResourceHotUpdateRuntimeProvider provider)
        {
            if (this.state != LaunchNodeState.Ready)
            {
                throw new InvalidOperationException("资源更新节点启动后不能替换提供器");
            }

            m_Provider = provider;
            PrepareResourceHotUpdateResolvePolicy(
                provider,
                out ResourceHotUpdateOrchestrator providerOrchestrator,
                out m_PreparationError);

            if (providerOrchestrator != null)
            {
                m_Snapshot = providerOrchestrator.snapshot;
            }
        }

        /// <summary>
        /// 在失败终态后重新运行编排器；成功后节点自动结束并允许启动树继续。
        /// </summary>
        /// <returns>已开始重试时返回 <c>true</c>。</returns>
        public bool TryRetry()
        {
            bool canRetry = this.state == LaunchNodeState.Running && m_WaitingRetry &&
                m_Orchestrator != null && m_Orchestrator.snapshot.canRetry;
            if (!canRetry)
            {
                return false;
            }

            m_WaitingRetry = false;
            StartCoroutine(m_Orchestrator.Retry(OnOrchestratorCompleted));
            return true;
        }

        /// <summary>根据提供器启用状态启动编排器或直接完成本地启动。</summary>
        protected override void OnStart()
        {
            bool hasProvider = m_Provider != null;
            bool isProvidedEnabled = hasProvider && m_Provider.isEnabled;
            if (!isProvidedEnabled)
            {
                InstallEmptyAuthoritativePolicy();
                Complete();
                return;
            }

            bool hasPreparationError = m_PreparationError != null;
            if (hasPreparationError)
            {
                PublishFailure(m_PreparationError, "资源更新准备失败");
                return;
            }

            m_Orchestrator = m_Provider.orchestrator;
            if (m_Orchestrator == null)
            {
                string errorMessage = "资源热更已启用但未提供编排器";
                ResourceHotUpdateError error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    errorMessage);
                PublishFailure(error, errorMessage);
                return;
            }

            m_Snapshot = m_Orchestrator.snapshot;
            m_Orchestrator.snapshotChangedEvent.AddListener(OnSnapshotChanged);
            StartCoroutine(m_Orchestrator.Run(OnOrchestratorCompleted));
        }

        /// <summary>运行期间逐帧推进嵌套协程。</summary>
        protected override void OnUpdate()
        {
            bool shouldStep = !m_WaitingRetry && m_CoroutineStack.Count > 0;
            if (shouldStep)
            {
                StepCoroutine();
            }
        }

        /// <summary>停止时取消快照订阅并释放所有活动下载协程。</summary>
        protected override void OnStop()
        {
            UnsubscribeSnapshot();
            DisposeCoroutine();
        }

        /// <summary>在模块初始化前解析提供器并安装安全的外存策略。</summary>
        /// <param name="provider">项目提供器，可为空。</param>
        /// <param name="orchestrator">提供器中可供 Update 使用的编排器。</param>
        /// <param name="error">启用配置或外存恢复失败时的错误。</param>
        internal static void PrepareResourceHotUpdateResolvePolicy(
            IResourceHotUpdateRuntimeProvider provider,
            out ResourceHotUpdateOrchestrator orchestrator,
            out ResourceHotUpdateError error)
        {
            orchestrator = null;
            error = null;
            if (provider != null)
            {
                orchestrator = provider.orchestrator;
            }

            bool isEnabled = provider != null && provider.isEnabled;
            if (!isEnabled)
            {
                InstallEmptyAuthoritativePolicy();
                return;
            }

            if (orchestrator == null)
            {
                string providerError = provider.error;
                bool hasProviderError = !string.IsNullOrWhiteSpace(providerError);
                string errorMessage = "资源热更已启用但未提供编排器";
                if (hasProviderError)
                {
                    errorMessage = providerError;
                }

                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    errorMessage);
                InstallEmptyAuthoritativePolicy();
                return;
            }

            bool prepared = orchestrator.TryPrepareResolvePolicy(out error);
            if (prepared)
            {
                FileMgr.SetResolvePolicy(orchestrator.resolvePolicy);
            }
            else
            {
                InstallEmptyAuthoritativePolicy();
            }
        }

        /// <summary>配置或恢复失败时注入空权威策略，防止首次加载读取未校验外存残留。</summary>
        static void InstallEmptyAuthoritativePolicy()
        {
            ResourceHotUpdateResolvePolicy safePolicy = new ResourceHotUpdateResolvePolicy();
            ResourceFileList emptyFiles = new ResourceFileList();
            safePolicy.SetExternalFileList(emptyFiles);
            FileMgr.SetResolvePolicy(safePolicy);
        }

        /// <summary>创建一次运行或重试的嵌套协程栈。</summary>
        /// <param name="root">根枚举器。</param>
        void StartCoroutine(IEnumerator root)
        {
            DisposeCoroutine();
            m_CallbackReceived = false;
            m_CallbackSuccess = false;
            m_CoroutineStack.Push(root);
            StepCoroutine();
        }

        /// <summary>按 Unity 嵌套协程规则推进栈，遇到 yield null 或普通等待对象时结束本帧。</summary>
        void StepCoroutine()
        {
            try
            {
                while (m_CoroutineStack.Count > 0)
                {
                    IEnumerator current = m_CoroutineStack.Peek();
                    bool hasNext = current.MoveNext();
                    if (!hasNext)
                    {
                        m_CoroutineStack.Pop();
                        continue;
                    }

                    IEnumerator nested = current.Current as IEnumerator;
                    if (nested != null)
                    {
                        m_CoroutineStack.Push(nested);
                        continue;
                    }

                    return;
                }

                OnCoroutineFinished();
            }
            catch (Exception exception)
            {
                HandleCoroutineException(exception);
            }
        }

        /// <summary>收敛嵌套协程异常，释放下载栈并保持节点失败终态。</summary>
        /// <param name="exception">嵌套协程抛出的异常。</param>
        void HandleCoroutineException(Exception exception)
        {
            m_WaitingRetry = false;
            UnsubscribeSnapshot();
            DisposeCoroutine();
            bool isRunningNode = this.state == LaunchNodeState.Running;
            if (isRunningNode)
            {
                string errorMessage = "资源更新协程异常：" + exception.Message;
                ResourceHotUpdateError error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InstallFailed,
                    errorMessage);
                PublishFailure(error, errorMessage);
            }
        }

        /// <summary>处理编排器最终回调，成功时注册解析策略，失败时保持运行以等待重试。</summary>
        void OnCoroutineFinished()
        {
            bool hasCallback = m_CallbackReceived;
            if (!hasCallback)
            {
                UnsubscribeSnapshot();
                string noCallbackErrorMessage = "资源更新协程结束但未返回结果";
                ResourceHotUpdateError noCallbackError = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    noCallbackErrorMessage);
                PublishFailure(noCallbackError, noCallbackErrorMessage);
                return;
            }

            if (m_CallbackSuccess)
            {
                m_WaitingRetry = false;
                FileMgr.SetResolvePolicy(m_Orchestrator.resolvePolicy);
                UnsubscribeSnapshot();
                ResourceHotUpdateSnapshot completedSnapshot = m_Snapshot;
                STLogger.LogInfoF(
                    "[ResourceHotUpdate] 更新完成 Outcome={0}，版本={1}->{2}，文件={3}/{4}，字节={5}/{6}，Update耗时={7:F0}ms，Unity运行={8:F0}ms",
                    completedSnapshot.outcome,
                    completedSnapshot.activeVersion,
                    completedSnapshot.targetVersion,
                    completedSnapshot.completedFiles,
                    completedSnapshot.totalFiles,
                    completedSnapshot.completedBytes,
                    completedSnapshot.totalBytes,
                    completedSnapshot.elapsedSeconds * 1000d,
                    UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d);
                Complete();
                return;
            }

            bool canRetry = m_Orchestrator != null && m_Orchestrator.snapshot.canRetry;
            if (canRetry)
            {
                m_WaitingRetry = true;
                return;
            }

            ResourceHotUpdateError error = m_Snapshot.error;
            string errorMessage = "资源更新失败且不可重试";
            if (error != null)
            {
                errorMessage = error.message;
            }

            UnsubscribeSnapshot();
            PublishFailure(error, errorMessage);
        }

        /// <summary>向启动展示层发布准备或运行阶段的不可重试失败快照，再结束节点。</summary>
        /// <param name="error">已有的资源更新错误，可为空。</param>
        /// <param name="fallbackMessage">错误为空或缺少说明时使用的失败文本。</param>
        void PublishFailure(ResourceHotUpdateError error, string fallbackMessage)
        {
            string message = fallbackMessage;
            ResourceHotUpdateError snapshotError = error;
            bool hasError = snapshotError != null;
            if (hasError)
            {
                bool hasMessage = !string.IsNullOrEmpty(snapshotError.message);
                if (hasMessage)
                {
                    message = snapshotError.message;
                }
            }
            else
            {
                snapshotError = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InstallFailed,
                    message);
            }

            ResourceHotUpdateSnapshot snapshot = m_Snapshot;
            snapshot.phase = ResourceHotUpdatePhase.Failed;
            snapshot.outcome = ResourceHotUpdateOutcome.None;
            snapshot.error = snapshotError;
            snapshot.canRetry = false;
            m_Snapshot = snapshot;
            m_SnapshotChangedEvent.Invoke(snapshot);
            STLogger.LogErrorF("[ResourceHotUpdate] 更新失败：{0}", message);
            Fail(message);
        }

        /// <summary>接编排器完成回调。</summary>
        /// <param name="success">编排是否成功。</param>
        /// <param name="snapshot">终态快照。</param>
        void OnOrchestratorCompleted(bool success, ResourceHotUpdateSnapshot snapshot)
        {
            m_CallbackReceived = true;
            m_CallbackSuccess = success;
            m_Snapshot = snapshot;
        }

        /// <summary>转发编排器状态快照。</summary>
        /// <param name="snapshot">最新状态快照。</param>
        void OnSnapshotChanged(ResourceHotUpdateSnapshot snapshot)
        {
            m_Snapshot = snapshot;
            m_SnapshotChangedEvent.Invoke(snapshot);
        }

        /// <summary>取消订阅编排器状态事件。</summary>
        void UnsubscribeSnapshot()
        {
            bool hasOrchestrator = m_Orchestrator != null;
            if (hasOrchestrator)
            {
                m_Orchestrator.snapshotChangedEvent.RemoveListener(OnSnapshotChanged);
            }
        }

        /// <summary>释放嵌套协程栈并从顶层触发各枚举器 finally。</summary>
        void DisposeCoroutine()
        {
            while (m_CoroutineStack.Count > 0)
            {
                IEnumerator current = m_CoroutineStack.Pop();
                IDisposable disposable = current as IDisposable;
                if (disposable != null)
                {
                    try
                    {
                        disposable.Dispose();
                    }
                    catch (Exception)
                    {
                        // 停止阶段继续释放其余层，保留首个业务异常。
                    }
                }
            }
        }
    }
}
