using ST.Core.ResourceHotUpdate;
using UnityEngine;

namespace ST.Core.Launch
{
    /// <summary>资源热更面板的无量化阶段计时、总进度计算与动画推进部分。</summary>
    public sealed partial class ResourceUpdatePanel
    {
        /// <summary>记录进入无量化进度阶段的时间，便于逐帧推进显示百分比。</summary>
        /// <param name="phase">当前启动阶段。</param>
        void UpdatePhaseTimer(ResourceHotUpdatePhase phase)
        {
            if (phase == m_ProgressPhase)
            {
                return;
            }

            m_ProgressPhase = phase;
            m_ProgressPhaseStartedAt = Time.unscaledTime;
        }

        /// <summary>入口、清单等无字节反馈阶段持续推进显示进度，但不会越过本阶段上限。</summary>
        void UpdateAnimatedProgress()
        {
            if (!m_HasProgressSnapshot)
            {
                return;
            }

            ResourceHotUpdateSnapshot snapshot = m_ProgressSnapshot;
            if (!IsTimedProgressPhase(snapshot.phase))
            {
                return;
            }

            UpdatePhaseTimer(snapshot.phase);
            float progress = CalculateOverallProgress(snapshot);
            if (progress <= m_DisplayedOverallProgress)
            {
                return;
            }

            ApplyProgressVisual(progress);
        }

        /// <summary>判断当前阶段是否没有可用于计算进度的数量信息。</summary>
        /// <param name="phase">启动阶段。</param>
        /// <returns>需要按时间推进显示进度时返回 true。</returns>
        static bool IsTimedProgressPhase(ResourceHotUpdatePhase phase)
        {
            switch (phase)
            {
                case ResourceHotUpdatePhase.DownloadingEntry:
                case ResourceHotUpdatePhase.DownloadingManifest:
                case ResourceHotUpdatePhase.PreparingLocalFiles:
                case ResourceHotUpdatePhase.CleaningFiles:
                case ResourceHotUpdatePhase.Finalizing:
                case ResourceHotUpdatePhase.ReloadingResources:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>把各启动阶段映射为连续的总进度区间，避免每个阶段都从 0% 重新开始。</summary>
        /// <param name="snapshot">当前启动快照。</param>
        /// <returns>0 到 1 之间的累计显示进度。</returns>
        float CalculateOverallProgress(ResourceHotUpdateSnapshot snapshot)
        {
            ResourceHotUpdatePhase phase = snapshot.phase;
            float minimum;
            float maximum;
            float ratio;
            switch (phase)
            {
                case ResourceHotUpdatePhase.LoadingTables:
                    minimum = 0f;
                    maximum = 0.10f;
                    ratio = snapshot.stageProgress;
                    break;
                case ResourceHotUpdatePhase.DownloadingEntry:
                    minimum = 0.10f;
                    maximum = 0.18f;
                    ratio = CalculateTimedPhaseRatio(minimum, maximum);
                    break;
                case ResourceHotUpdatePhase.DownloadingManifest:
                    minimum = 0.18f;
                    maximum = 0.25f;
                    ratio = CalculateTimedPhaseRatio(minimum, maximum);
                    break;
                case ResourceHotUpdatePhase.PreparingLocalFiles:
                    minimum = 0.25f;
                    maximum = 0.30f;
                    ratio = CalculateTimedPhaseRatio(minimum, maximum);
                    break;
                case ResourceHotUpdatePhase.CleaningFiles:
                    minimum = 0.30f;
                    maximum = 0.35f;
                    ratio = CalculateTimedPhaseRatio(minimum, maximum);
                    break;
                case ResourceHotUpdatePhase.DownloadingFiles:
                case ResourceHotUpdatePhase.VerifyingFiles:
                case ResourceHotUpdatePhase.InstallingFiles:
                    minimum = 0.35f;
                    maximum = 0.88f;
                    ratio = CalculateTransferRatio(snapshot);
                    break;
                case ResourceHotUpdatePhase.Finalizing:
                    minimum = 0.88f;
                    maximum = 0.92f;
                    ratio = CalculateTimedPhaseRatio(minimum, maximum);
                    break;
                case ResourceHotUpdatePhase.ReloadingResources:
                    minimum = 0.92f;
                    maximum = 0.96f;
                    ratio = CalculateTimedPhaseRatio(minimum, maximum);
                    break;
                case ResourceHotUpdatePhase.CompilingShaders:
                    minimum = 0.96f;
                    maximum = 1f;
                    ratio = snapshot.stageProgress;
                    break;
                default:
                    return m_DisplayedOverallProgress;
            }

            ratio = Mathf.Clamp01(ratio);
            return Mathf.Lerp(minimum, maximum, ratio);
        }

        /// <summary>按约定速度把无量化阶段推进到上限之前，完成后由下一真实阶段接管。</summary>
        /// <param name="minimum">阶段起始进度。</param>
        /// <param name="maximum">阶段结束进度。</param>
        /// <returns>阶段内部比例。</returns>
        float CalculateTimedPhaseRatio(float minimum, float maximum)
        {
            const float PROGRESS_PER_SECOND = 0.06f;
            float span = Mathf.Max(0.001f, maximum - minimum - 0.005f);
            float duration = span / PROGRESS_PER_SECOND;
            float elapsed = Mathf.Max(0f, Time.unscaledTime - m_ProgressPhaseStartedAt);
            return Mathf.Clamp01(elapsed / duration);
        }

        /// <summary>使用已提交字节和活动文件已接收字节计算平滑下载比例。</summary>
        /// <param name="snapshot">当前启动快照。</param>
        /// <returns>下载阶段比例。</returns>
        static float CalculateTransferRatio(ResourceHotUpdateSnapshot snapshot)
        {
            long totalBytes = snapshot.totalBytes;
            if (totalBytes > 0)
            {
                long displayedBytes = snapshot.completedBytes + snapshot.currentFileBytes;
                if (displayedBytes > totalBytes)
                {
                    displayedBytes = totalBytes;
                }

                return (float)displayedBytes / totalBytes;
            }

            int totalFiles = snapshot.totalFiles;
            if (totalFiles > 0)
            {
                return (float)snapshot.completedFiles / totalFiles;
            }

            return 0f;
        }
    }
}
