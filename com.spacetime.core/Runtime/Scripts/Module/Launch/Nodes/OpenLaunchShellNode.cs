namespace ST.Core.Launch
{
    /// <summary>打开启动界面节点，负责拉起闪屏并等待最后一张播放完毕。</summary>
    public sealed class OpenLaunchShellNode : LaunchNode
    {
        /// <summary>创建打开启动界面节点。</summary>
        public OpenLaunchShellNode() : base(LaunchDefine.k_OpenLaunchShell)
        {
        }

        /// <summary>打开闪屏；模块缺失时直接完成，保证启动流程不被阻塞。</summary>
        protected override void OnStart()
        {
            SplashModule splashModule = SplashModule.S;
            bool isModuleNull = splashModule == null;
            if (isModuleNull)
            {
                Complete();
                return;
            }

            splashModule.Open();
        }

        /// <summary>最后一张播完后完成节点，画面保持到关闭节点执行。</summary>
        protected override void OnUpdate()
        {
            SplashModule splashModule = SplashModule.S;
            bool isPlayFinished = splashModule == null || splashModule.isPlayFinished;
            if (isPlayFinished)
            {
                bool hasSplashModule = splashModule != null;
                if (hasSplashModule)
                {
                    splashModule.OpenLoadingShell();
                }

                Complete();
            }
        }
    }
}
