using ST.Core.Logging;
using UnityEngine;

namespace ST.Core.Launch
{
    /// <summary>登录界面打开节点，派发打开事件并等待登录界面真正显示，避免闪屏消失后出现空屏。</summary>
    public sealed class OpenLoginPanelNode : LaunchNode
    {
        /// <summary>等待登录界面显示的最长秒数；超时后继续启动流程，避免流程永久卡住。</summary>
        const float k_WaitTimeout = 20f;

        /// <summary>开始等待的时间点，使用非缩放时间，暂停游戏时也能正常计时。</summary>
        float m_WaitStartTime;

        /// <summary>创建登录界面打开节点。</summary>
        public OpenLoginPanelNode() : base(LaunchDefine.k_OpenLoginPanel)
        {
        }

        /// <summary>派发打开登录界面事件；界面已经显示时直接完成节点。</summary>
        protected override void OnStart()
        {
            LaunchModule launchModule = LaunchModule.S;
            bool hasLaunchModule = launchModule != null;
            if (!hasLaunchModule)
            {
                Complete();
                return;
            }

            bool isPanelOpened = launchModule.isLoginPanelOpened;
            if (isPanelOpened)
            {
                Complete();
                return;
            }

            m_WaitStartTime = Time.unscaledTime;
            launchModule.openLoginPanelEvent.Invoke();
        }

        /// <summary>登录界面显示后完成节点；等待超时记录警告并继续启动流程。</summary>
        protected override void OnUpdate()
        {
            LaunchModule launchModule = LaunchModule.S;
            bool hasLaunchModule = launchModule != null;
            bool isPanelOpened = hasLaunchModule && launchModule.isLoginPanelOpened;
            if (isPanelOpened)
            {
                Complete();
                return;
            }

            float waitTime = Time.unscaledTime - m_WaitStartTime;
            bool isTimeout = waitTime >= k_WaitTimeout;
            if (!isTimeout)
            {
                return;
            }

            STLogger.LogWarningF("[Launch] 等待登录界面显示超过 {0} 秒，继续启动流程。", k_WaitTimeout);
            Complete();
        }
    }
}
