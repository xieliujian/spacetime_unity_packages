using ST.Core;
using ST.Core.Logging;
using System;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Launch
{
    /// <summary>
    /// 启动模块定义部分，集中存放运行状态与对外状态属性。
    /// </summary>
    public sealed partial class LaunchModule
    {
        /// <summary>最近创建的启动模块实例。</summary>
        static LaunchModule s_Instance;

        /// <summary>打开登录界面事件。</summary>
        readonly RunEvent m_OpenLoginPanelEvent = new RunEvent();

        /// <summary>资源更新状态快照变更事件。</summary>
        readonly RunEvent<ResourceHotUpdateSnapshot> m_ResourceUpdateSnapshotChangedEvent =
            new RunEvent<ResourceHotUpdateSnapshot>();

        /// <summary>项目启动层注入的资源热更提供器。</summary>
        IResourceHotUpdateRuntimeProvider m_ResourceHotUpdateRuntimeProvider;

        /// <summary>模块初始化前是否已经为资源热更安装权威外存策略。</summary>
        bool m_IsResourceHotUpdateResolvePolicyPrepared;

        /// <summary>标准启动树中的资源更新节点。</summary>
        UpdateNode m_ResourceUpdateNode;

        /// <summary>最近一次转发的资源更新快照。</summary>
        ResourceHotUpdateSnapshot m_ResourceUpdateSnapshot;

        /// <summary>登录界面是否已经真正显示，供打开登录界面节点结束等待。</summary>
        bool m_IsLoginPanelOpened;

        /// <summary>标准启动根顺序节点；Launch 之前为 null。</summary>
        LaunchNode m_RootNode;

        /// <summary>启动流程当前所处的生命周期状态。</summary>
        LaunchNodeState m_State;

        /// <summary>启动失败信息；无错误时为空字符串。</summary>
        string m_Error = string.Empty;

        /// <summary>根节点失败是否已经写入日志，避免每帧重复记录。</summary>
        bool m_IsFailureLogged;

        /// <summary>最近创建的启动模块实例；未创建时为 null。</summary>
        public static LaunchModule S
        {
            get
            {
                return s_Instance;
            }
        }

        /// <summary>打开登录界面事件。</summary>
        public RunEvent openLoginPanelEvent
        {
            get
            {
                return m_OpenLoginPanelEvent;
            }
        }

        /// <summary>资源更新状态快照变更事件。</summary>
        public RunEvent<ResourceHotUpdateSnapshot> resourceUpdateSnapshotChangedEvent
        {
            get { return m_ResourceUpdateSnapshotChangedEvent; }
        }

        /// <summary>最近一次资源更新状态快照。</summary>
        public ResourceHotUpdateSnapshot resourceUpdateSnapshot
        {
            get { return m_ResourceUpdateSnapshot; }
        }

        /// <summary>当前正式启动是否启用了资源热更，供启动展示层决定是否显示面板。</summary>
        public bool isResourceHotUpdateEnabled
        {
            get
            {
                IResourceHotUpdateRuntimeProvider provider = m_ResourceHotUpdateRuntimeProvider;
                bool hasProvider = provider != null;
                bool isEnabled = hasProvider && provider.isEnabled;
                return isEnabled;
            }
        }

        /// <summary>
        /// 安装包是否没有内置资源基线，必须在 Update 下载外部资源后才能初始化资源模块与配表。
        /// 微信 Pkg 返回 true；Android、iOS、Editor 和普通 WebGL 返回 false。
        /// </summary>
        public bool requiresExternalResourceBootstrap
        {
            get
            {
                IResourceHotUpdateRuntimeProvider provider = m_ResourceHotUpdateRuntimeProvider;
                bool hasProvider = provider != null;
                bool requiresBootstrap = hasProvider && !provider.hasInternalResourceBaseline;
                return requiresBootstrap;
            }
        }

        /// <summary>是否允许预热 ShaderBundle 中的 ShaderVariantCollection，默认关闭。</summary>
        internal bool enableShaderVariantCollectionWarmup
        {
            get
            {
                IResourceHotUpdateRuntimeProvider provider = m_ResourceHotUpdateRuntimeProvider;
                bool hasOrchestrator = provider != null && provider.orchestrator != null;
                return hasOrchestrator && provider.orchestrator.enableShaderVariantCollectionWarmup;
            }
        }

        /// <summary>登录界面是否已经真正显示。</summary>
        public bool isLoginPanelOpened
        {
            get
            {
                return m_IsLoginPanelOpened;
            }
        }

        /// <summary>对外暴露的当前状态，供调用方轮询启动进度。</summary>
        public LaunchNodeState state
        {
            get
            {
                return m_State;
            }
        }

        /// <summary>对外暴露的失败信息；流程成功或尚未失败时为空字符串。</summary>
        public string error
        {
            get
            {
                return m_Error;
            }
        }

        /// <summary>启动流程是否已经进入成功、失败或停止的终态。</summary>
        public bool isDone
        {
            get
            {
                bool isTerminal = m_State == LaunchNodeState.Succeeded
                                  || m_State == LaunchNodeState.Failed
                                  || m_State == LaunchNodeState.Stopped;
                return isTerminal;
            }
        }

        /// <summary>启动流程是否以成功状态结束。</summary>
        public bool isSucceeded
        {
            get
            {
                return m_State == LaunchNodeState.Succeeded;
            }
        }

        /// <summary>由工程侧在登录界面真正显示后调用，用于让打开登录界面节点结束等待。</summary>
        public void NotifyLoginPanelOpened()
        {
            m_IsLoginPanelOpened = true;
        }

        /// <summary>
        /// 在启动树创建前注入项目构造的资源热更提供器。
        /// </summary>
        /// <param name="provider">资源热更提供器，可为空表示禁用远端更新。</param>
        public void SetResourceHotUpdateRuntimeProvider(IResourceHotUpdateRuntimeProvider provider)
        {
            bool canConfigure = m_State == LaunchNodeState.Ready;
            if (!canConfigure)
            {
                throw new InvalidOperationException("启动流程开始后不能替换资源热更提供器");
            }

            m_ResourceHotUpdateRuntimeProvider = provider;
            UpdateNode.PrepareResourceHotUpdateResolvePolicy(
                provider,
                out ResourceHotUpdateOrchestrator orchestrator,
                out _);
            m_IsResourceHotUpdateResolvePolicyPrepared = true;

            if (orchestrator != null)
            {
                m_ResourceUpdateSnapshot = orchestrator.snapshot;
            }
        }

        /// <summary>在所有逻辑模块初始化前确保外存文件策略已经就绪。</summary>
        internal void PrepareResourceHotUpdateResolvePolicyBeforeModuleInit()
        {
            bool isPrepared = m_IsResourceHotUpdateResolvePolicyPrepared;
            if (isPrepared)
            {
                return;
            }

            UpdateNode.PrepareResourceHotUpdateResolvePolicy(
                m_ResourceHotUpdateRuntimeProvider,
                out _,
                out _);
            m_IsResourceHotUpdateResolvePolicyPrepared = true;
        }

        /// <summary>
        /// 在 Update 节点等待资源更新失败重试时重新执行编排器。
        /// </summary>
        /// <returns>已开始重试时返回 <c>true</c>。</returns>
        public bool RetryResourceHotUpdate()
        {
            bool hasNode = m_ResourceUpdateNode != null;
            bool retried = false;
            if (hasNode)
            {
                retried = m_ResourceUpdateNode.TryRetry();
            }

            return retried;
        }

        /// <summary>把资源热更提供器和快照事件连接到新建的 Update 节点。</summary>
        /// <param name="updateNode">标准启动树创建的更新节点。</param>
        void AttachResourceUpdateNode(UpdateNode updateNode)
        {
            m_ResourceUpdateNode = updateNode;
            updateNode.SetResourceHotUpdateRuntimeProvider(m_ResourceHotUpdateRuntimeProvider);
            updateNode.snapshotChangedEvent.AddListener(ForwardResourceUpdateSnapshot);
            m_ResourceUpdateSnapshot = updateNode.snapshot;
        }

        /// <summary>保存并转发资源更新快照。</summary>
        /// <param name="snapshot">最新资源更新快照。</param>
        void ForwardResourceUpdateSnapshot(ResourceHotUpdateSnapshot snapshot)
        {
            m_ResourceUpdateSnapshot = snapshot;
            m_ResourceUpdateSnapshotChangedEvent.Invoke(snapshot);
        }

        /// <summary>发布资源更新成功后的配置表重载或 Shader 预热阶段。</summary>
        /// <param name="phase">后续启动阶段。</param>
        internal void PublishResourceStartupPhase(ResourceHotUpdatePhase phase)
        {
            ResourceHotUpdateSnapshot snapshot = m_ResourceUpdateSnapshot;
            snapshot.phase = phase;
            snapshot.error = null;
            snapshot.canRetry = false;
            snapshot.stageProgress = phase == ResourceHotUpdatePhase.Completed ? 1f : 0f;
            snapshot.completedSteps = 0;
            snapshot.totalSteps = 0;
            snapshot.currentStepName = string.Empty;
            m_ResourceUpdateSnapshot = snapshot;
            m_ResourceUpdateSnapshotChangedEvent.Invoke(snapshot);
        }

        /// <summary>发布配表解析或 Shader 预热等启动子阶段的细粒度进度。</summary>
        /// <param name="phase">当前启动阶段。</param>
        /// <param name="completedSteps">当前阶段已完成步骤数。</param>
        /// <param name="totalSteps">当前阶段总步骤数。</param>
        /// <param name="progress">当前阶段进度，取值 0 到 1。</param>
        /// <param name="stepName">当前处理的表名或预热步骤名，可为空。</param>
        internal void PublishResourceStartupProgress(
            ResourceHotUpdatePhase phase,
            int completedSteps,
            int totalSteps,
            float progress,
            string stepName)
        {
            float safeProgress = progress;
            if (safeProgress < 0f)
            {
                safeProgress = 0f;
            }
            else if (safeProgress > 1f)
            {
                safeProgress = 1f;
            }

            int safeCompletedSteps = completedSteps;
            if (safeCompletedSteps < 0)
            {
                safeCompletedSteps = 0;
            }

            int safeTotalSteps = totalSteps;
            if (safeTotalSteps < 0)
            {
                safeTotalSteps = 0;
            }

            string safeStepName = stepName;
            if (safeStepName == null)
            {
                safeStepName = string.Empty;
            }

            ResourceHotUpdateSnapshot snapshot = m_ResourceUpdateSnapshot;
            snapshot.phase = phase;
            snapshot.error = null;
            snapshot.canRetry = false;
            snapshot.stageProgress = safeProgress;
            snapshot.completedSteps = safeCompletedSteps;
            snapshot.totalSteps = safeTotalSteps;
            snapshot.currentStepName = safeStepName;
            m_ResourceUpdateSnapshot = snapshot;
            m_ResourceUpdateSnapshotChangedEvent.Invoke(snapshot);
        }

        /// <summary>发布资源启动阶段不可重试的失败快照，供热更面板保留错误状态。</summary>
        /// <param name="errorMessage">失败说明。</param>
        internal void PublishResourceStartupFailure(string errorMessage)
        {
            string message = errorMessage;
            bool hasMessage = !string.IsNullOrWhiteSpace(message);
            if (!hasMessage)
            {
                message = "资源启动阶段失败";
            }

            ResourceHotUpdateError error = new ResourceHotUpdateError(
                ResourceHotUpdateErrorCode.InstallFailed,
                message);
            ResourceHotUpdateSnapshot snapshot = m_ResourceUpdateSnapshot;
            snapshot.phase = ResourceHotUpdatePhase.Failed;
            snapshot.outcome = ResourceHotUpdateOutcome.None;
            snapshot.error = error;
            snapshot.canRetry = false;
            m_ResourceUpdateSnapshot = snapshot;
            m_ResourceUpdateSnapshotChangedEvent.Invoke(snapshot);
        }

        /// <summary>把根节点终态同步到模块状态；失败信息只写入一次日志。</summary>
        void SyncRootState()
        {
            if (m_RootNode == null || !m_RootNode.isDone)
            {
                return;
            }

            m_State = m_RootNode.state;
            m_Error = m_RootNode.error;

            if (m_State != LaunchNodeState.Failed || m_IsFailureLogged)
            {
                return;
            }

            m_IsFailureLogged = true;
            STLogger.LogError(m_Error);
        }
    }
}
