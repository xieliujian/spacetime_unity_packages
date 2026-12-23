using System;
using System.Globalization;
using ST.Core.ResourceHotUpdate;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.Launch
{
    /// <summary>资源热更面板的下载进度、阶段进度、状态文案与视觉刷新部分。</summary>
    public sealed partial class ResourceUpdatePanel
    {
        /// <summary>把资源热更快照映射为阶段、进度、错误和重试状态。</summary>
        /// <param name="snapshot">最新快照。</param>
        void RefreshSnapshot(ResourceHotUpdateSnapshot snapshot)
        {
            RefreshVersionText(snapshot);
            ResourceHotUpdatePhase phase = snapshot.phase;
            bool isIdle = phase == ResourceHotUpdatePhase.Idle;
            if (isIdle)
            {
                m_HasProgressSnapshot = false;
                SetPanelVisible(false);
                return;
            }

            bool isCompleted = phase == ResourceHotUpdatePhase.Completed;
            if (isCompleted)
            {
                m_HasProgressSnapshot = false;
                SetPanelVisible(false);
                return;
            }

            bool isFailed = phase == ResourceHotUpdatePhase.Failed;
            if (isFailed)
            {
                m_HasProgressSnapshot = false;
                string errorMessage = "资源更新失败";
                ResourceHotUpdateError error = snapshot.error;
                bool hasError = error != null;
                if (hasError)
                {
                    bool hasMessage = !string.IsNullOrEmpty(error.message);
                    if (hasMessage)
                    {
                        errorMessage = error.message;
                    }
                }

                ShowFailure(errorMessage, snapshot.canRetry);
                return;
            }

            SetPanelVisible(true);
            SetErrorRootVisible(false);
            SetRetryVisible(false);
            m_ProgressSnapshot = snapshot;
            m_HasProgressSnapshot = true;
            ApplyProgress(snapshot);
            ApplyStatus(snapshot);
            m_LastLanguageVersion = LanguageTextTable.version;
            ClearErrorText();
        }

        /// <summary>显示客户端版本与整数资源版本，不使用参考工程的配置小数后缀。</summary>
        /// <param name="snapshot">最新资源更新快照。</param>
        void RefreshVersionText(ResourceHotUpdateSnapshot snapshot)
        {
            int targetVersion = snapshot.targetVersion;
            int activeVersion = snapshot.activeVersion;
            bool isVersionChanged = targetVersion != m_LastVersionTarget || activeVersion != m_LastVersionActive;
            if (!isVersionChanged)
            {
                return;
            }

            m_LastVersionTarget = targetVersion;
            m_LastVersionActive = activeVersion;
            TMP_Text versionText = m_VersionText;
            bool hasVersionText = versionText != null;
            if (!hasVersionText)
            {
                return;
            }

            string appVersion = Application.version;
            bool isAppVersionEmpty = string.IsNullOrEmpty(appVersion);
            string versionLabel = "v0.0.0";
            if (!isAppVersionEmpty)
            {
                versionLabel = string.Format("v{0}", appVersion);
            }

            bool hasActiveVersion = activeVersion > 0;
            bool hasTargetVersion = targetVersion > 0;
            bool hasVersionRange = hasTargetVersion && hasActiveVersion;
            if (hasVersionRange)
            {
                versionText.text = string.Format("{0}  r{1}-{2}", versionLabel, activeVersion, targetVersion);
                return;
            }

            if (hasActiveVersion)
            {
                versionText.text = string.Format("{0}  r{1}", versionLabel, activeVersion);
                return;
            }

            versionText.text = versionLabel;
        }

        /// <summary>显示失败摘要并按快照能力启用重试按钮。</summary>
        /// <param name="message">失败说明。</param>
        /// <param name="canRetry">是否可重新启动编排。</param>
        void ShowFailure(string message, bool canRetry)
        {
            SetPanelVisible(true);
            SetErrorRootVisible(true);
            bool hasStatusText = m_StatusText != null;
            if (hasStatusText)
            {
                m_StatusText.text = LanguageTextTable.Get("UI_Update_Failed", "资源更新失败");
            }

            bool hasErrorText = m_ErrorText != null;
            if (hasErrorText)
            {
                m_ErrorText.text = message;
            }

            SetRetryVisible(canRetry);
        }

        /// <summary>更新进度条和按需刷新的字节、文件及速度文本。</summary>
        /// <param name="snapshot">最新快照。</param>
        void ApplyProgress(ResourceHotUpdateSnapshot snapshot)
        {
            UpdatePhaseTimer(snapshot.phase);
            float overallProgress = CalculateOverallProgress(snapshot);
            ApplyProgressVisual(Mathf.Max(m_DisplayedOverallProgress, overallProgress));

            ResourceHotUpdatePhase phase = snapshot.phase;
            bool isTablePhase = phase == ResourceHotUpdatePhase.LoadingTables;
            bool isShaderPhase = phase == ResourceHotUpdatePhase.CompilingShaders;
            bool isStageProgressPhase = isTablePhase || isShaderPhase;
            if (isStageProgressPhase)
            {
                ApplyStageProgress(snapshot);
                return;
            }

            ApplyDownloadProgress(snapshot);
        }

        /// <summary>刷新下载阶段的进度条、文件字节统计与下载速度。</summary>
        /// <param name="snapshot">最新资源更新快照。</param>
        void ApplyDownloadProgress(ResourceHotUpdateSnapshot snapshot)
        {
            int languageVersion = LanguageTextTable.version;
            bool isLanguageChanged = languageVersion != m_LastLanguageVersion;
            int completedFiles = snapshot.completedFiles;
            int totalFiles = snapshot.totalFiles;
            long completedBytes = snapshot.completedBytes;
            long totalBytes = snapshot.totalBytes;
            double speedMegabytes = snapshot.downloadSpeed / (1024d * 1024d);
            int speedTenths = (int)System.Math.Round(
                speedMegabytes * 10d,
                System.MidpointRounding.AwayFromZero);
            bool isProgressChanged = completedFiles != m_LastCompletedFiles ||
                totalFiles != m_LastTotalFiles ||
                completedBytes != m_LastCompletedBytes ||
                totalBytes != m_LastTotalBytes ||
                isLanguageChanged;
            if (isProgressChanged)
            {
                m_LastCompletedFiles = completedFiles;
                m_LastTotalFiles = totalFiles;
                m_LastCompletedBytes = completedBytes;
                m_LastTotalBytes = totalBytes;
                bool hasProgressText = m_ProgressText != null;
                if (hasProgressText)
                {
                    double completedMegabytes = completedBytes / (1024d * 1024d);
                    double totalMegabytes = totalBytes / (1024d * 1024d);
                    string progressFormat = LanguageTextTable.Get(
                        "UI_Update_DownloadProgress",
                        "{0} / {1} 个文件   {2:0.0} / {3:0.0} MB");
                    m_ProgressText.text = string.Format(
                        CultureInfo.InvariantCulture,
                        progressFormat,
                        completedFiles,
                        totalFiles,
                        completedMegabytes,
                        totalMegabytes);
                }
            }

            bool isSpeedChanged = speedTenths != m_LastSpeedTenths || isLanguageChanged;
            if (!isSpeedChanged)
            {
                return;
            }

            m_LastSpeedTenths = speedTenths;
            bool hasSpeedText = m_SpeedText != null;
            if (hasSpeedText)
            {
                string speedFormat = LanguageTextTable.Get("UI_Update_Speed", "{0:0.0} MB/s");
                m_SpeedText.text = string.Format(
                    CultureInfo.InvariantCulture,
                    speedFormat,
                    speedMegabytes);
            }
        }

        /// <summary>刷新配表解析或 Shader 预热阶段的步骤进度。</summary>
        /// <param name="snapshot">最新资源更新快照。</param>
        void ApplyStageProgress(ResourceHotUpdateSnapshot snapshot)
        {
            bool isLanguageChanged = LanguageTextTable.version != m_LastLanguageVersion;
            int completedSteps = snapshot.completedSteps;
            int totalSteps = snapshot.totalSteps;

            string stepName = snapshot.currentStepName;
            if (stepName == null)
            {
                stepName = string.Empty;
            }

            bool isTextChanged = completedSteps != m_LastStageCompleted ||
                totalSteps != m_LastStageTotal ||
                !string.Equals(stepName, m_LastStageStepName, StringComparison.Ordinal) ||
                isLanguageChanged;
            if (isTextChanged)
            {
                m_LastStageCompleted = completedSteps;
                m_LastStageTotal = totalSteps;
                m_LastStageStepName = stepName;
                bool hasProgressText = m_ProgressText != null;
                if (hasProgressText)
                {
                    ResourceHotUpdatePhase phase = snapshot.phase;
                    bool isTablePhase = phase == ResourceHotUpdatePhase.LoadingTables;
                    string templateKey = "UI_Update_ShaderProgress";
                    string fallback = "{0} / {1} 个预热步骤";
                    if (isTablePhase)
                    {
                        templateKey = "UI_Update_TableProgress";
                        fallback = "{0} / {1} 张表";
                    }

                    string template = LanguageTextTable.Get(templateKey, fallback);
                    string progressText = string.Format(CultureInfo.InvariantCulture, template,
                        completedSteps, totalSteps);
                    bool hasStepName = !string.IsNullOrEmpty(stepName);
                    if (isTablePhase && hasStepName)
                    {
                        string currentTemplate = LanguageTextTable.Get(
                            "UI_Update_TableCurrent",
                            "正在解析：{0}");
                        string currentText = string.Format(CultureInfo.InvariantCulture, currentTemplate, stepName);
                        progressText = string.Concat(progressText, "   ", currentText);
                    }

                    m_ProgressText.text = progressText;
                }

                bool hasSpeedText = m_SpeedText != null;
                if (hasSpeedText)
                {
                    m_SpeedText.text = string.Empty;
                }
            }
        }

        /// <summary>同步进度条填充和百分比文本。</summary>
        /// <param name="progress">0 到 1 的进度值。</param>
        void ApplyProgressVisual(float progress)
        {
            progress = Mathf.Clamp01(progress);
            m_DisplayedOverallProgress = Mathf.Max(m_DisplayedOverallProgress, progress);
            Image progressFill = m_ProgressFill;
            bool hasProgressFill = progressFill != null;
            if (hasProgressFill)
            {
                progressFill.fillAmount = progress;
            }

            int percent = Mathf.RoundToInt(progress * 100f);
            bool isPercentChanged = percent != m_LastPercent;
            if (isPercentChanged)
            {
                m_LastPercent = percent;
                bool hasPercentText = m_PercentText != null;
                if (hasPercentText)
                {
                    m_PercentText.text = string.Format(
                        CultureInfo.InvariantCulture,
                        "{0}%",
                        percent);
                }
            }
        }

        /// <summary>按更新阶段切换中文状态提示。</summary>
        /// <param name="snapshot">当前启动快照。</param>
        void ApplyStatus(ResourceHotUpdateSnapshot snapshot)
        {
            bool hasStatusText = m_StatusText != null;
            if (!hasStatusText)
            {
                return;
            }

            ResourceHotUpdatePhase phase = snapshot.phase;
            bool isEntryProbe = phase == ResourceHotUpdatePhase.DownloadingEntry &&
                snapshot.entryProbeAttempt > 0 && snapshot.entryProbeTotal > 1;
            bool isSameProbe = !isEntryProbe ||
                snapshot.entryProbeAttempt == m_LastDisplayedEntryProbeAttempt &&
                snapshot.entryProbeIsLocal == m_LastDisplayedEntryProbeIsLocal;
            bool isSamePhase = m_HasDisplayedPhase && phase == m_LastDisplayedPhase && isSameProbe;
            bool isLanguageChanged = LanguageTextTable.version != m_LastLanguageVersion;
            if (isSamePhase && !isLanguageChanged)
            {
                return;
            }

            m_HasDisplayedPhase = true;
            m_LastDisplayedPhase = phase;
            if (isEntryProbe)
            {
                m_LastDisplayedEntryProbeAttempt = snapshot.entryProbeAttempt;
                m_LastDisplayedEntryProbeIsLocal = snapshot.entryProbeIsLocal;
                string key = snapshot.entryProbeIsLocal
                    ? "UI_Update_ProbeLocal"
                    : "UI_Update_ProbeFallback";
                string fallback = snapshot.entryProbeIsLocal
                    ? "正在检查本地入口（{0}/{1}）"
                    : "本地入口不可用，正在尝试备用入口（{0}/{1}）";
                string probeFormat = LanguageTextTable.Get(key, fallback);
                m_StatusText.text = string.Format(
                    CultureInfo.InvariantCulture,
                    probeFormat,
                    snapshot.entryProbeAttempt,
                    snapshot.entryProbeTotal);
                return;
            }

            m_StatusText.text = GetPhaseText(phase);
        }

        /// <summary>转换资源热更阶段为玩家可读状态文本。</summary>
        /// <param name="phase">资源热更阶段。</param>
        /// <returns>中文状态文本。</returns>
        static string GetPhaseText(ResourceHotUpdatePhase phase)
        {
            string key = "UI_Update_Idle";
            string fallback = "等待检查资源";
            switch (phase)
            {
                case ResourceHotUpdatePhase.Idle:
                    key = "UI_Update_Idle";
                    fallback = "等待检查资源";
                    break;
                case ResourceHotUpdatePhase.DownloadingEntry:
                    key = "UI_Update_CheckVersion";
                    fallback = "正在检查资源版本";
                    break;
                case ResourceHotUpdatePhase.DownloadingManifest:
                    key = "UI_Update_GetManifest";
                    fallback = "正在获取资源清单";
                    break;
                case ResourceHotUpdatePhase.PreparingLocalFiles:
                    key = "UI_Update_Prepare";
                    fallback = "正在比较本地资源";
                    break;
                case ResourceHotUpdatePhase.CleaningFiles:
                    key = "UI_Update_Clean";
                    fallback = "正在清理旧资源";
                    break;
                case ResourceHotUpdatePhase.DownloadingFiles:
                    key = "UI_Update_Download";
                    fallback = "正在下载资源";
                    break;
                case ResourceHotUpdatePhase.VerifyingFiles:
                    key = "UI_Update_Verify";
                    fallback = "正在校验下载资源";
                    break;
                case ResourceHotUpdatePhase.InstallingFiles:
                    key = "UI_Update_Install";
                    fallback = "正在安装资源";
                    break;
                case ResourceHotUpdatePhase.WaitingRetry:
                    key = "UI_Update_WaitRetry";
                    fallback = "网络异常，稍后重试";
                    break;
                case ResourceHotUpdatePhase.Finalizing:
                    key = "UI_Update_Finalize";
                    fallback = "正在完成资源更新";
                    break;
                case ResourceHotUpdatePhase.ReloadingResources:
                    key = "UI_Update_ReloadRes";
                    fallback = "正在重载资源";
                    break;
                case ResourceHotUpdatePhase.LoadingTables:
                    key = "UI_Update_TableParse";
                    fallback = "正在解析配置表";
                    break;
                case ResourceHotUpdatePhase.CompilingShaders:
                    key = "UI_Update_ShaderCompile";
                    fallback = "正在预热着色器";
                    break;
                case ResourceHotUpdatePhase.Completed:
                    key = "UI_Update_Complete";
                    fallback = "资源更新完成";
                    break;
                case ResourceHotUpdatePhase.Failed:
                    key = "UI_Update_Failed";
                    fallback = "资源更新失败";
                    break;
            }

            string text = LanguageTextTable.Get(key, fallback);
            return text;
        }
    }
}
