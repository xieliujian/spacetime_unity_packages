using ST.Core.ResourceHotUpdate;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.Launch
{
    /// <summary>启动期间资源热更面板的序列化引用与显示状态字段。</summary>
    public sealed partial class ResourceUpdatePanel : MonoBehaviour
    {
        /// <summary>预制体配置的界面源字体。</summary>
        [SerializeField]
        Font m_Font;

        /// <summary>控制整层面板显示与交互的根画布组。</summary>
        [SerializeField]
        CanvasGroup m_CanvasGroup;

        /// <summary>需要统一应用运行时 TMP 字体的全部文本。</summary>
        [SerializeField]
        TMP_Text[] m_Texts;

        /// <summary>当前阶段提示文本。</summary>
        [SerializeField]
        TMP_Text m_StatusText;

        /// <summary>当前更新进度百分比文本。</summary>
        [SerializeField]
        TMP_Text m_PercentText;

        /// <summary>已校验文件数和下载字节文本。</summary>
        [SerializeField]
        TMP_Text m_ProgressText;

        /// <summary>当前下载速度文本。</summary>
        [SerializeField]
        TMP_Text m_SpeedText;

        /// <summary>左下角客户端与资源版本文本。</summary>
        [SerializeField]
        TMP_Text m_VersionText;

        /// <summary>失败原因文本。</summary>
        [SerializeField]
        TMP_Text m_ErrorText;

        /// <summary>失败信息底板，仅在失败时激活。</summary>
        [SerializeField]
        GameObject m_ErrorRoot;

        /// <summary>使用 Filled Image 表现横向进度。</summary>
        [SerializeField]
        Image m_ProgressFill;

        /// <summary>失败后重新启动更新编排的按钮。</summary>
        [SerializeField]
        Button m_RetryButton;

        /// <summary>当前订阅的启动模块。</summary>
        LaunchModule m_LaunchModule;

        /// <summary>上次显示的已完成文件数。</summary>
        int m_LastCompletedFiles = -1;

        /// <summary>上次显示的已完成字节数。</summary>
        long m_LastCompletedBytes = -1L;

        /// <summary>上次显示的计划文件总数。</summary>
        int m_LastTotalFiles = -1;

        /// <summary>上次显示的计划下载字节总数。</summary>
        long m_LastTotalBytes = -1L;

        /// <summary>上次显示的下载速度，按 0.1 MB/s 取整后保存。</summary>
        int m_LastSpeedTenths = -1;

        /// <summary>上次显示的整数百分比，避免重复格式化文本。</summary>
        int m_LastPercent = -1;

        /// <summary>上次显示的包内资源基线版本。</summary>
        int m_LastVersionPackage = -1;

        /// <summary>上次显示的服务端目标资源版本。</summary>
        int m_LastVersionTarget = -1;

        /// <summary>上次显示的当前生效资源版本。</summary>
        int m_LastVersionActive = -1;

        /// <summary>上次显示的启动子阶段已完成步骤数。</summary>
        int m_LastStageCompleted = -1;

        /// <summary>上次显示的启动子阶段总步骤数。</summary>
        int m_LastStageTotal = -1;

        /// <summary>上次显示的启动子阶段名称。</summary>
        string m_LastStageStepName = string.Empty;

        /// <summary>上次刷新界面文本时使用的语言表版本。</summary>
        int m_LastLanguageVersion = -1;

        /// <summary>当前启动流程的累计显示进度，保证阶段切换时不倒退。</summary>
        float m_DisplayedOverallProgress;

        /// <summary>当前无量化进度阶段的开始时间。</summary>
        float m_ProgressPhaseStartedAt;

        /// <summary>正在计时的无量化进度阶段。</summary>
        ResourceHotUpdatePhase m_ProgressPhase;

        /// <summary>当前是否保存了可供逐帧推进进度的启动快照。</summary>
        bool m_HasProgressSnapshot;

        /// <summary>最近一次开始显示的启动快照。</summary>
        ResourceHotUpdateSnapshot m_ProgressSnapshot;

        /// <summary>当前阶段是否已经写入界面，避免重复快照刷新 TMP 网格。</summary>
        bool m_HasDisplayedPhase;

        /// <summary>上次写入界面的资源更新阶段。</summary>
        ResourceHotUpdatePhase m_LastDisplayedPhase;

        /// <summary>上次显示的入口探测序号。</summary>
        int m_LastDisplayedEntryProbeAttempt;

        /// <summary>上次显示的入口探测是否为本地入口。</summary>
        bool m_LastDisplayedEntryProbeIsLocal;
    }
}
