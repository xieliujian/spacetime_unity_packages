using ST.Core.Logging;
using ST.Core.ResourceHotUpdate;
using UnityEngine;

namespace ST.Core.Launch
{
    /// <summary>热更资源包启动时加载 ShaderBundle 并执行 Shader 预热。</summary>
    public sealed class CompileShaderNode : LaunchNode
    {
        /// <summary>创建着色器预编译节点。</summary>
        public CompileShaderNode() : base(LaunchDefine.k_CompileShader)
        {
        }

        /// <summary>按热更启用状态加载 Shader 分组并执行预热。</summary>
        protected override void OnStart()
        {
            bool shouldWarmup = ShouldWarmup();
            if (!shouldWarmup)
            {
                Complete();
                return;
            }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            ResourceModule resourceModule = ResourceModule.instance;
            bool hasResourceModule = resourceModule != null;
            if (!hasResourceModule)
            {
                Fail("Shader 预热失败：ResourceModule 未初始化");
                return;
            }

            LaunchModule launchModule = LaunchModule.S;
            ResourceHotUpdateSnapshot snapshot = launchModule.resourceUpdateSnapshot;
            bool hasUpdated = snapshot.outcome == ResourceHotUpdateOutcome.Updated;
            if (hasUpdated)
            {
                // ResourceModule 重载会卸载旧 Bundle，UI 默认 Shader 必须重新绑定到新包。
                ST.Core.UI.UIDefaultShader.Reset();
                ST.Core.UI.UIDefaultShader.Register(resourceModule);
            }

            bool warmed = ShaderWarmupRunner.TryWarmup(
                bundleName => LoadShaderBundleAssets(resourceModule, bundleName),
                Shader.WarmupAllShaders,
                out ShaderWarmupResult result,
                out string error);
            if (!warmed)
            {
                Fail(error);
                return;
            }

            STLogger.LogInfoF(
                "[ResourceHotUpdate] Shader 预热完成 Bundles={0}，Collections={1}",
                result.loadedBundleCount,
                result.warmedVariantCollectionCount);
#endif

            Complete();
        }

        /// <summary>仅在正式热更启动成功完成时执行 Shader 预热。</summary>
        /// <returns>Update 快照处于成功终态时返回 true。</returns>
        static bool ShouldWarmup()
        {
            LaunchModule launchModule = LaunchModule.S;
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
