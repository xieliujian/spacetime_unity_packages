using ST.Core.Logging;
using ST.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.Launch
{
    /// <summary>资源热更面板的显隐、重试、字体绑定与序列化引用校验部分。</summary>
    public sealed partial class ResourceUpdatePanel
    {
        /// <summary>设置面板透明度、交互和射线阻挡状态。</summary>
        /// <param name="isVisible">是否显示面板。</param>
        void SetPanelVisible(bool isVisible)
        {
            bool hasCanvasGroup = m_CanvasGroup != null;
            if (!hasCanvasGroup)
            {
                return;
            }

            m_CanvasGroup.alpha = isVisible ? 1f : 0f;
            m_CanvasGroup.interactable = isVisible;
            m_CanvasGroup.blocksRaycasts = isVisible;

            bool shouldHideRetry = !isVisible;
            if (shouldHideRetry)
            {
                SetRetryVisible(false);
                SetErrorRootVisible(false);
            }
        }

        /// <summary>控制失败信息底板及其内部文本、重试按钮的显隐。</summary>
        /// <param name="isVisible">是否显示失败区域。</param>
        void SetErrorRootVisible(bool isVisible)
        {
            GameObject errorRoot = m_ErrorRoot;
            bool hasErrorRoot = errorRoot != null;
            if (!hasErrorRoot)
            {
                return;
            }

            bool isSameState = errorRoot.activeSelf == isVisible;
            if (isSameState)
            {
                return;
            }

            errorRoot.SetActive(isVisible);
        }

        /// <summary>按当前快照是否允许重试控制按钮显示和交互。</summary>
        /// <param name="canRetry">失败状态是否允许重新启动更新。</param>
        void SetRetryVisible(bool canRetry)
        {
            bool hasRetryButton = m_RetryButton != null;
            if (!hasRetryButton)
            {
                return;
            }

            m_RetryButton.gameObject.SetActive(canRetry);
            m_RetryButton.interactable = canRetry;
        }

        /// <summary>点击重试后调用 Core 公开重试入口，不访问编排器内部。</summary>
        void OnRetryClicked()
        {
            LaunchModule launchModule = m_LaunchModule;
            bool hasLaunchModule = launchModule != null;
            if (!hasLaunchModule)
            {
                return;
            }

            SetRetryVisible(false);
            SetErrorRootVisible(false);
            ClearErrorText();
            m_HasDisplayedPhase = false;
            bool hasStatusText = m_StatusText != null;
            if (hasStatusText)
            {
                m_StatusText.text = LanguageTextTable.Get("UI_Update_Retry", "正在重试资源更新");
            }

            bool retried = launchModule.RetryResourceHotUpdate();
            if (!retried)
            {
                RefreshFromModule();
                return;
            }
        }

        /// <summary>清理上次失败原因，避免重试期间仍展示旧错误。</summary>
        void ClearErrorText()
        {
            TMP_Text errorText = m_ErrorText;
            bool hasErrorText = errorText != null;
            if (!hasErrorText)
            {
                return;
            }

            bool hasContent = !string.IsNullOrEmpty(errorText.text);
            if (hasContent)
            {
                errorText.text = string.Empty;
            }
        }

        /// <summary>把预制体配置的源字体转换为统一 TMP 字体并绑定到全部文本。</summary>
        void ApplyFonts()
        {
            Font sourceFont = m_Font;
            bool hasSourceFont = sourceFont != null;
            if (!hasSourceFont)
            {
                STLogger.LogError("[ResourceUpdatePanel] 预制体未解析到中文字体 fzhjt.ttf。");
                return;
            }

            TMPFontUtility.SetFont(sourceFont);
            TMP_FontAsset font = TMPFontUtility.GetTmpFont();
            bool hasFont = font != null;
            if (!hasFont)
            {
                return;
            }

            Material fontMaterial = font.material;
            bool hasFontMaterial = fontMaterial != null;
            if (!hasFontMaterial)
            {
                STLogger.LogError("[ResourceUpdatePanel] 运行时 TMP 字体缺少默认材质。");
            }

            bool hasTexts = m_Texts != null;
            if (!hasTexts)
            {
                return;
            }

            for (int i = 0; i < m_Texts.Length; ++i)
            {
                TMP_Text text = m_Texts[i];
                bool hasText = text != null;
                if (!hasText)
                {
                    continue;
                }

                text.font = font;
                if (hasFontMaterial)
                {
                    text.fontSharedMaterial = fontMaterial;
                }
            }
        }

        /// <summary>清除静态预览数据，避免真实启动在首个快照前展示虚假进度。</summary>
        void ResetProgressPreview()
        {
            Image progressFill = m_ProgressFill;
            bool hasProgressFill = progressFill != null;
            if (hasProgressFill)
            {
                progressFill.fillAmount = 0f;
            }

            bool hasPercentText = m_PercentText != null;
            if (hasPercentText)
            {
                m_PercentText.text = "0%";
            }

            bool hasProgressText = m_ProgressText != null;
            if (hasProgressText)
            {
                m_ProgressText.text = "0 / 0 个文件   0.0 / 0.0 MB";
            }

            bool hasSpeedText = m_SpeedText != null;
            if (hasSpeedText)
            {
                m_SpeedText.text = "0.0 MB/s";
            }
        }

        /// <summary>检查静态 prefab 的必需序列化引用，缺失时输出可定位的错误日志。</summary>
        void ValidateRequiredBindings()
        {
            LogMissingBinding(m_Font, "m_Font");
            LogMissingBinding(m_CanvasGroup, "m_CanvasGroup");
            LogMissingBinding(m_StatusText, "m_StatusText");
            LogMissingBinding(m_PercentText, "m_PercentText");
            LogMissingBinding(m_ProgressText, "m_ProgressText");
            LogMissingBinding(m_SpeedText, "m_SpeedText");
            LogMissingBinding(m_ErrorText, "m_ErrorText");
            LogMissingBinding(m_ErrorRoot, "m_ErrorRoot");
            LogMissingBinding(m_ProgressFill, "m_ProgressFill");
            LogMissingBinding(m_RetryButton, "m_RetryButton");

            bool hasTextArray = m_Texts != null;
            int textCount = 0;
            if (hasTextArray)
            {
                textCount = m_Texts.Length;
            }

            bool hasTexts = textCount > 0;
            if (!hasTexts)
            {
                STLogger.LogError("[ResourceUpdatePanel] 预制体缺少 m_Texts 文本引用。");
            }
        }

        /// <summary>记录指定必需引用缺失的错误，便于发现 prefab 绑定损坏。</summary>
        /// <param name="value">待检查的序列化引用。</param>
        /// <param name="fieldName">序列化字段名。</param>
        static void LogMissingBinding(UnityEngine.Object value, string fieldName)
        {
            bool isMissing = value == null;
            if (isMissing)
            {
                STLogger.LogErrorF("[ResourceUpdatePanel] 预制体缺少必需引用：{0}", fieldName);
            }
        }
    }
}
