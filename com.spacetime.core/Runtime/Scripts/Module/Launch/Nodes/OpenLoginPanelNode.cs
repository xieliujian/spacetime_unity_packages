namespace ST.Core.Launch
{
    /// <summary>登录界面打开节点，向工程侧派发打开登录界面事件。</summary>
    public sealed class OpenLoginPanelNode : LaunchNode
    {
        /// <summary>创建登录界面打开节点。</summary>
        public OpenLoginPanelNode() : base(LaunchDefine.k_OpenLoginPanel)
        {
        }

        /// <summary>派发登录界面打开事件后完成节点。</summary>
        protected override void OnStart()
        {
            LaunchModule launchModule = LaunchModule.S;
            bool hasLaunchModule = launchModule != null;
            if (hasLaunchModule)
            {
                launchModule.openLoginPanelEvent.Invoke();
            }

            Complete();
        }
    }
}
