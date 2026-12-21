using ST.Core.ResourceHotUpdate;
using UnityEngine;

namespace ST.Core.Launch
{
    /// <summary>LaunchShell 阶段资源热更进度、错误与重试面板。</summary>
    public sealed partial class ResourceUpdatePanel
    {
        /// <summary>初始化运行时 TMP 字体并注册重试按钮。</summary>
        void Awake()
        {
            ValidateRequiredBindings();
            ResetProgressPreview();
            // 预制体以可见状态保存供编辑器预览，运行时在首帧前先隐藏。
            SetPanelVisible(false);
            ApplyFonts();
            bool hasRetryButton = m_RetryButton != null;
            if (hasRetryButton)
            {
                m_RetryButton.onClick.AddListener(OnRetryClicked);
            }
        }

        /// <summary>启用时绑定启动模块并立即刷新当前状态。</summary>
        void OnEnable()
        {
            BindLaunchModule();
            RefreshFromModule();
        }

        /// <summary>逐帧检查全局启动模块是否被替换，确保后续快照仍能送达面板。</summary>
        void Update()
        {
            LaunchModule currentLaunchModule = LaunchModule.S;
            bool isLaunchModuleChanged = !ReferenceEquals(m_LaunchModule, currentLaunchModule);
            if (isLaunchModuleChanged)
            {
                BindLaunchModule();
                RefreshFromModule();
                return;
            }

            UpdateAnimatedProgress();
        }

        /// <summary>禁用时取消启动状态订阅。</summary>
        void OnDisable()
        {
            Unsubscribe();
        }

        /// <summary>销毁时移除按钮事件和快照订阅。</summary>
        void OnDestroy()
        {
            Unsubscribe();
            bool hasRetryButton = m_RetryButton != null;
            if (hasRetryButton)
            {
                m_RetryButton.onClick.RemoveListener(OnRetryClicked);
            }
        }

        /// <summary>绑定当前全局启动模块并订阅快照变化。</summary>
        void BindLaunchModule()
        {
            LaunchModule launchModule = LaunchModule.S;
            bool isSameModule = ReferenceEquals(m_LaunchModule, launchModule);
            if (isSameModule)
            {
                return;
            }

            Unsubscribe();
            m_LaunchModule = launchModule;
            bool hasLaunchModule = m_LaunchModule != null;
            if (hasLaunchModule)
            {
                m_LaunchModule.resourceUpdateSnapshotChangedEvent.AddListener(OnSnapshotChanged);
            }
        }

        /// <summary>取消当前启动模块的快照订阅。</summary>
        void Unsubscribe()
        {
            LaunchModule launchModule = m_LaunchModule;
            m_LaunchModule = null;
            bool hasLaunchModule = launchModule != null;
            if (hasLaunchModule)
            {
                launchModule.resourceUpdateSnapshotChangedEvent.RemoveListener(OnSnapshotChanged);
            }
        }

        /// <summary>启动模块发布新快照时刷新界面。</summary>
        /// <param name="snapshot">最新资源热更快照。</param>
        void OnSnapshotChanged(ResourceHotUpdateSnapshot snapshot)
        {
            RefreshSnapshot(snapshot);
        }

        /// <summary>读取启动模块最近一次资源更新快照并刷新面板显示。</summary>
        void RefreshFromModule()
        {
            LaunchModule launchModule = m_LaunchModule;
            bool hasLaunchModule = launchModule != null;
            if (!hasLaunchModule)
            {
                SetPanelVisible(false);
                return;
            }

            RefreshSnapshot(launchModule.resourceUpdateSnapshot);
        }
    }
}
