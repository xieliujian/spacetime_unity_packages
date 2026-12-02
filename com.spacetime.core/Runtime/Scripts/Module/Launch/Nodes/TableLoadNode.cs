using ST.Core.Table;

namespace ST.Core.Launch
{
    /// <summary>
    /// 数据表加载节点，启动 <see cref="TableModule"/> 的分帧加载并等待完成。
    /// </summary>
    public sealed class TableLoadNode : LaunchNode
    {
        /// <summary>创建数据表加载节点。</summary>
        public TableLoadNode() : base(LaunchDefine.k_TableLoad)
        {
        }

        /// <summary>启动数据表加载；没有登记表时直接完成。</summary>
        protected override void OnStart()
        {
            TableModule tableModule = TableModule.S;
            bool hasTableModule = tableModule != null;
            if (!hasTableModule)
            {
                Fail("TableModule 未注册，无法加载数据表。");
                return;
            }

            tableModule.LoadAll();
            CheckLoadResult(tableModule);
        }

        /// <summary>逐帧检查加载状态，加载结束后完成或失败。</summary>
        protected override void OnUpdate()
        {
            TableModule tableModule = TableModule.S;
            bool hasTableModule = tableModule != null;
            if (!hasTableModule)
            {
                Fail("TableModule 未注册，无法加载数据表。");
                return;
            }

            bool isStillLoading = tableModule.isLoading;
            if (isStillLoading)
            {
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