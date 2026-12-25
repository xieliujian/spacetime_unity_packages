using ST.Core.Logging;
using ST.Core.ResourceHotUpdate;
using UnityEngine;

namespace ST.Core.Launch
{
    /// <summary>热更资源包启动时加载 ShaderBundle 并执行 Shader 预热；WebGL 仅注册 UI 默认 Shader。</summary>
    public sealed class CompileShaderNode : LaunchNode
    {

#if (UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR

        /// <summary>当前移动端热更启动模块，用于上报 Shader 预热阶段。</summary>
        LaunchModule m_LaunchModule;

        /// <summary>预热前解析到的资源模块。</summary>
        ResourceModule m_ResourceModule;

        /// <summary>是否已发布编译阶段并等待下一帧开始同步预热。</summary>
        bool m_IsWarmupPrepared;

        /// <summary>首帧是否已完成更新后的默认 Shader 重新绑定。</summary>
        bool m_HasPreparedResources;

        /// <summary>当前跨帧预热步骤的序号；前 N 步为 Bundle，最后一步为全量预热。</summary>
        int m_StepIndex;

        /// <summary>跨帧预热共享的累计结果。</summary>
        ShaderWarmupResult m_WarmupResult;

#endif

        /// <summary>创建着色器预编译节点。</summary>
        public CompileShaderNode() : base(LaunchDefine.k_CompileShader)
        {
        }

        /// <summary>按热更启用状态加载 Shader 分组并执行预热。</summary>
        protected override void OnStart()
        {

#if (UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR

            LaunchModule launchModule = LaunchModule.S;
            m_LaunchModule = launchModule;
            bool shouldWarmup = ShouldWarmup(launchModule);
            if (!shouldWarmup)
            {
                Complete();
                return;
            }

            ResourceModule resourceModule = ResourceModule.instance;
            bool hasResourceModule = resourceModule != null;
            if (!hasResourceModule)
            {
                FailWithStatus("Shader 预热失败：ResourceModule 未初始化");
                return;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            // WebGL/微信小游戏执行 Shader.WarmupAllShaders 会同步阻塞 10~50 秒，远高于移动端；
            // 保持与 Android/iOS 的启动体验一致，跳过全量 Shader 预热与其余 Bundle 预加载，
            // 仅在 Update 完成后注册登录/UI 首屏必需的默认 Shader 与 ImageEffect Shader。
            double registerStartMs = Time.realtimeSinceStartupAsDouble * 1000d;
            if (HasUpdatedOutcome(launchModule))
            {
                ST.Core.UI.UIDefaultShader.Reset();
            }

            ST.Core.UI.UIDefaultShader.Register(resourceModule);
            double registerElapsedMs = Time.realtimeSinceStartupAsDouble * 1000d - registerStartMs;
            STLogger.LogInfoF(
                "[ResourceHotUpdate] 微信小游戏跳过 Shader warmup，仅注册 UI Shader，耗时={0:F0}ms，Unity运行={1:F0}ms",
                registerElapsedMs,
                Time.realtimeSinceStartupAsDouble * 1000d);
            STLogger.LogInfoF(
                "[Launch] CompileShader 开始发布启动完成阶段，Unity运行={0:F0}ms",
                Time.realtimeSinceStartupAsDouble * 1000d);
            m_LaunchModule.PublishResourceStartupPhase(ResourceHotUpdatePhase.Completed);
            STLogger.LogInfoF(
                "[Launch] CompileShader 已发布启动完成阶段，准备完成节点，Unity运行={0:F0}ms",
                Time.realtimeSinceStartupAsDouble * 1000d);
            Complete();
            return;
#endif

            m_ResourceModule = resourceModule;
            m_StepIndex = 0;
            m_WarmupResult = new ShaderWarmupResult();
            int totalSteps = ShaderWarmupRunner.bundleCount + 1;
            string firstStepName = ShaderWarmupRunner.GetBundleName(0);
            m_LaunchModule.PublishResourceStartupProgress(
                ResourceHotUpdatePhase.CompilingShaders,
                0,
                totalSteps,
                0f,
                firstStepName);
            m_IsWarmupPrepared = true;
            m_HasPreparedResources = false;

#else

            Complete();

#endif
        }

        /// <summary>在下一帧执行 Shader 预热，使面板先完成“正在预热”阶段刷新。</summary>
        protected override void OnUpdate()
        {

#if (UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR

            bool isPrepared = m_IsWarmupPrepared;
            if (!isPrepared)
            {
                return;
            }

            bool hasPreparedResources = m_HasPreparedResources;
            if (!hasPreparedResources)
            {
                bool hasUpdatedOutcome = HasUpdatedOutcome(m_LaunchModule);
                if (hasUpdatedOutcome)
                {
                    // ResourceModule 重载会卸载旧 Bundle，UI 默认 Shader 必须重新绑定到新包。
                    ST.Core.UI.UIDefaultShader.Reset();
                }

                // 微信 Pkg 首启在 Update 后才初始化资源模块，UpToDate 时也要补注册 UI 默认 Shader；
                // Android/iOS 已在 UIModule.DoInit 注册时由 Register 自行跳过。
                ST.Core.UI.UIDefaultShader.Register(m_ResourceModule);

                m_HasPreparedResources = true;
            }

            bool isStepFinished = UpdateWarmupStep();
            if (!isStepFinished)
            {
                return;
            }

            m_IsWarmupPrepared = false;
            STLogger.LogInfoF(
                "[ResourceHotUpdate] Shader 预热完成 Bundles={0}，Collections={1}",
                m_WarmupResult.loadedBundleCount,
                m_WarmupResult.warmedVariantCollectionCount);
            m_LaunchModule.PublishResourceStartupPhase(ResourceHotUpdatePhase.Completed);
            Complete();

#else

            Complete();

#endif
        }

#if (UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR

        /// <summary>读取启动快照判断本轮是否发生过资源更新。</summary>
        /// <param name="launchModule">当前启动模块。</param>
        /// <returns>更新结论为 Updated 时返回 true。</returns>
        static bool HasUpdatedOutcome(LaunchModule launchModule)
        {
            ResourceHotUpdateSnapshot snapshot = launchModule.resourceUpdateSnapshot;
            bool hasUpdated = snapshot.outcome == ResourceHotUpdateOutcome.Updated;
            return hasUpdated;
        }

        /// <summary>执行一个跨帧预热步骤并发布阶段进度，全量预热完成后的下一帧返回 true。</summary>
        /// <returns>可以收尾完成节点时返回 true。</returns>
        bool UpdateWarmupStep()
        {
            int bundleCount = ShaderWarmupRunner.bundleCount;
            int totalSteps = bundleCount + 1;
            bool hasRemainingBundle = m_StepIndex < bundleCount;
            if (hasRemainingBundle)
            {
                int currentBundleIndex = m_StepIndex;
                string bundleName = ShaderWarmupRunner.GetBundleName(currentBundleIndex);
                bool warmed = ShaderWarmupRunner.TryWarmBundle(
                    name => LoadShaderBundleAssets(m_ResourceModule, name),
                    currentBundleIndex,
                    m_LaunchModule != null && m_LaunchModule.enableShaderVariantCollectionWarmup,
                    ref m_WarmupResult,
                    out string error);
                if (!warmed)
                {
                    FailWithStatus(error);
                    return false;
                }

                m_StepIndex++;
                float progress = (float)m_StepIndex / totalSteps;
                m_LaunchModule.PublishResourceStartupProgress(
                    ResourceHotUpdatePhase.CompilingShaders,
                    m_StepIndex,
                    totalSteps,
                    progress,
                    bundleName);
                return false;
            }

            bool needsFullWarmup = m_StepIndex == bundleCount;
            if (needsFullWarmup)
            {
                bool warmedAll = ShaderWarmupRunner.TryWarmupAllShaders(
                    Shader.WarmupAllShaders,
                    ref m_WarmupResult,
                    out string error);
                if (!warmedAll)
                {
                    FailWithStatus(error);
                    return false;
                }

                m_StepIndex++;
                m_LaunchModule.PublishResourceStartupProgress(
                    ResourceHotUpdatePhase.CompilingShaders,
                    m_StepIndex,
                    totalSteps,
                    1f,
                    "full_warmup");
                return false;
            }

            return true;
        }

#endif

        /// <summary>仅在正式热更启动成功完成时执行 Shader 预热。</summary>
        /// <param name="launchModule">当前启动模块。</param>
        /// <returns>Update 快照处于成功终态时返回 true。</returns>
        static bool ShouldWarmup(LaunchModule launchModule)
        {
            bool hasLaunchModule = launchModule != null;
            if (!hasLaunchModule)
            {
                return false;
            }

            ResourceHotUpdateSnapshot snapshot = launchModule.resourceUpdateSnapshot;
            bool hasCompleted = snapshot.phase == ResourceHotUpdatePhase.Completed;
            bool hasOutcome = snapshot.outcome == ResourceHotUpdateOutcome.Updated ||
                snapshot.outcome == ResourceHotUpdateOutcome.UpToDate;
            bool shouldWarmup = hasCompleted && hasOutcome;
            return shouldWarmup;
        }

#if (UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR

        /// <summary>Shader 预热失败时向面板发布错误并结束节点。</summary>
        /// <param name="errorMessage">预热失败说明。</param>
        void FailWithStatus(string errorMessage)
        {
            bool hasLaunchModule = m_LaunchModule != null;
            if (hasLaunchModule)
            {
                m_LaunchModule.PublishResourceStartupFailure(errorMessage);
            }

            Fail(errorMessage);
        }

#endif

#if (UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR

        /// <summary>从资源模块加载指定 ShaderBundle 的全部资源。</summary>
        /// <param name="resourceModule">已初始化的资源模块。</param>
        /// <param name="bundleName">ShaderBundle 逻辑名称。</param>
        /// <returns>加载到的资源数组，失败时可为 null。</returns>
        static object[] LoadShaderBundleAssets(ResourceModule resourceModule, string bundleName)
        {
            object[] assets = resourceModule.LoadAllResourceSync(bundleName, string.Empty, string.Empty);
            return assets;
        }

#endif
    }
}
