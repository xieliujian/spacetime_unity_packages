using ST.Core.Logging;
using ST.Core.ResourceHotUpdate;
using UnityEngine;

namespace ST.Core.Launch
{
    /// <summary>热更资源包启动时加载 ShaderBundle 并执行 Shader 预热。</summary>
    public sealed class CompileShaderNode : LaunchNode
    {

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR

        /// <summary>当前移动端热更启动模块，用于上报 Shader 预热阶段。</summary>
        LaunchModule m_LaunchModule;

        /// <summary>预热前解析到的资源模块。</summary>
        ResourceModule m_ResourceModule;

        /// <summary>是否已发布编译阶段并等待下一帧开始同步预热。</summary>
        bool m_IsWarmupPrepared;

#endif

        /// <summary>创建着色器预编译节点。</summary>
        public CompileShaderNode() : base(LaunchDefine.k_CompileShader)
        {
        }

        /// <summary>按热更启用状态加载 Shader 分组并执行预热。</summary>
        protected override void OnStart()
        {

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR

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

            m_ResourceModule = resourceModule;
            m_LaunchModule.PublishResourceStartupPhase(ResourceHotUpdatePhase.CompilingShaders);
            m_IsWarmupPrepared = true;

#else

            Complete();

#endif
        }

        /// <summary>在下一帧执行 Shader 预热，使面板先完成“正在预热”阶段刷新。</summary>
        protected override void OnUpdate()
        {

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR

            bool isPrepared = m_IsWarmupPrepared;
            if (!isPrepared)
            {
                return;
            }

            m_IsWarmupPrepared = false;
            ResourceHotUpdateSnapshot snapshot = m_LaunchModule.resourceUpdateSnapshot;
            bool hasUpdated = snapshot.outcome == ResourceHotUpdateOutcome.Updated;
            if (hasUpdated)
            {
                // ResourceModule 重载会卸载旧 Bundle，UI 默认 Shader 必须重新绑定到新包。
                ST.Core.UI.UIDefaultShader.Reset();
                ST.Core.UI.UIDefaultShader.Register(m_ResourceModule);
            }

            bool warmed = ShaderWarmupRunner.TryWarmup(
                bundleName => LoadShaderBundleAssets(m_ResourceModule, bundleName),
                Shader.WarmupAllShaders,
                out ShaderWarmupResult result,
                out string error);
            if (!warmed)
            {
                FailWithStatus(error);
                return;
            }

            STLogger.LogInfoF(
                "[ResourceHotUpdate] Shader 预热完成 Bundles={0}，Collections={1}",
                result.loadedBundleCount,
                result.warmedVariantCollectionCount);
            m_LaunchModule.PublishResourceStartupPhase(ResourceHotUpdatePhase.Completed);
            Complete();

#else

            Complete();

#endif
        }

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

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR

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

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR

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
