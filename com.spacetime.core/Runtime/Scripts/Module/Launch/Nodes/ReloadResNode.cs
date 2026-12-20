using ST.Core.ResourceHotUpdate;
using ST.Core.Table;

namespace ST.Core.Launch
{
    /// <summary>
    /// 在资源更新成功后重载 AssetBundle 加载器与已登记配表。
    /// </summary>
    public sealed class ReloadResNode : LaunchNode
    {
        /// <summary>创建资源重载节点。</summary>
        public ReloadResNode() : base(LaunchDefine.k_ReloadRes)
        {
        }

        /// <summary>仅在确实更新资源时重建加载器并触发配表重载。</summary>
        protected override void OnStart()
        {
            ResourceModule resourceModule = ResourceModule.instance;
            bool hasResourceModule = resourceModule != null;
            if (hasResourceModule)
            {
                bool hasExistingError = resourceModule.hasInitError;
                if (hasExistingError)
                {
                    Fail(resourceModule.initError);
                    return;
                }
            }

            bool hasChanges = HasResourceChanges();
            if (!hasChanges)
            {
                Complete();
                return;
            }

            if (hasResourceModule)
            {
                resourceModule.DoClose();
                resourceModule.DoInit();
                bool hasReloadError = resourceModule.hasInitError;
                if (hasReloadError)
                {
                    Fail(resourceModule.initError);
                    return;
                }
            }

            TableModule tableModule = TableModule.S;
            bool hasTables = tableModule != null && tableModule.registeredTableCount > 0;
            if (!hasTables)
            {
                Complete();
                return;
            }

            bool isTableLoading = tableModule.isLoading;
            if (isTableLoading)
            {
                Fail("数据表仍在加载，无法启动热更重载");
                return;
            }

            tableModule.ReloadAll();
            CheckTableResult(tableModule);
        }

        /// <summary>等待分帧配表重载完成并检查错误。</summary>
        protected override void OnUpdate()
        {
            TableModule tableModule = TableModule.S;
            bool hasTableModule = tableModule != null;
            if (!hasTableModule)
            {
                Fail("数据表模块在重载期间丢失");
                return;
            }

            CheckTableResult(tableModule);
        }

        /// <summary>判断本轮资源更新是否需要刷新加载缓存。</summary>
        /// <returns>快照结论为 Updated 时返回 <c>true</c>。</returns>
        static bool HasResourceChanges()
        {
            LaunchModule launchModule = LaunchModule.S;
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
                Fail(tableModule.error);
                return;
            }

            Complete();
        }
    }
}
