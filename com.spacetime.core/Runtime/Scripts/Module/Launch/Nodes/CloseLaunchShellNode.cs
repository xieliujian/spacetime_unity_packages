namespace ST.Core.Launch
{
    /// <summary>关闭启动界面节点，首屏并行组完成后触发闪屏整体淡出并等待其结束。</summary>
    public sealed class CloseLaunchShellNode : LaunchNode
    {
        /// <summary>创建关闭启动界面节点。</summary>
        public CloseLaunchShellNode() : base(LaunchDefine.k_CloseLaunchShell)
        {
        }

        /// <summary>请求整体淡出；模块缺失或闪屏未打开时直接完成。</summary>
        protected override void OnStart()
        {
            SplashModule splashModule = SplashModule.S;
            bool isModuleNull = splashModule == null;
            if (isModuleNull)
            {
                Complete();
                return;
            }

            splashModule.Close();

            bool isClosed = splashModule.isClosed;
            if (isClosed)
            {
                Complete();
            }
        }

        /// <summary>淡出结束后完成节点。</summary>
        protected override void OnUpdate()
        {
            SplashModule splashModule = SplashModule.S;
            bool isClosed = splashModule == null || splashModule.isClosed;
            if (isClosed)
            {
                Complete();
            }
        }
    }
}
