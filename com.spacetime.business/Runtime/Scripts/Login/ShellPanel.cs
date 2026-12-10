using System.Collections;
using ST.Core.Logging;
using ST.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Business.Login
{
    /// <summary>
    /// 登录背景面板，对应参考工程 ShellPanelNew。
    /// <para>预制体由 UIModule 从 UI Bundle 加载，运行时负责背景、底部压暗与版本号。</para>
    /// </summary>
    public class ShellPanel : AbstractPanel
    {
        [SerializeField]
        Texture2D m_BackgroundTexture; // 登录背景贴图

        [SerializeField]
        Font m_Font; // 版本号字体

        [SerializeField]
        RawImage m_Background; // 背景图，预制体里已铺满全屏

        [SerializeField]
        TextMeshProUGUI m_VersionText; // 版本号，预制体里已放好

        CanvasGroup m_CanvasGroup; // 根节点透明度
        Coroutine m_FadeRoutine; // 淡入协程

        /// <summary>设置左下角版本号。</summary>
        /// <param name="text">版本号文本。</param>
        public void SetVersionText(string text)
        {
            bool hasText = m_VersionText != null;
            if (!hasText)
            {
                return;
            }

            m_VersionText.text = text;
            bool isTextEmpty = string.IsNullOrEmpty(text);
            m_VersionText.gameObject.SetActive(!isTextEmpty);
        }

        /// <summary>面板创建时构建背景与版本号。</summary>
        protected override void OnCreate()
        {
            LoginUIUtility.SetFont(m_Font);
            BuildUI();
        }

        /// <summary>面板打开时清空背景层版本号并开始淡入。</summary>
        /// <param name="args">打开参数。</param>
        protected override void OnOpen(object[] args)
        {
            SetVersionText(string.Empty);
            StartFadeIn();
        }

        /// <summary>面板关闭时停止淡入。</summary>
        protected override void OnClose()
        {
            bool isFadeRunning = m_FadeRoutine != null;
            if (isFadeRunning)
            {
                StopCoroutine(m_FadeRoutine);
                m_FadeRoutine = null;
            }
        }

        /// <summary>面板销毁时停止全部协程。</summary>
        protected override void OnDispose()
        {
            StopAllCoroutines();
            m_FadeRoutine = null;
        }

        /// <summary>检查预制体上已经摆好的背景与版本号引用，预制体不再运行时创建界面。</summary>
        void BuildUI()
        {
            Canvas panelCanvas = canvas;
            bool hasCanvas = panelCanvas != null;
            if (hasCanvas)
            {
                panelCanvas.overrideSorting = true;
            }

            m_CanvasGroup = gameObject.GetComponent<CanvasGroup>();
            bool isCanvasGroupNull = m_CanvasGroup == null;
            if (isCanvasGroupNull)
            {
                m_CanvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            bool hasBackground = m_Background != null;
            bool hasVersionText = m_VersionText != null;
            bool isPrefabIncomplete = !hasBackground || !hasVersionText;
            if (isPrefabIncomplete)
            {
                STLogger.LogError("[Login] ShellPanelNew 预制体缺少 Background 或 VersionText 节点。");
            }
        }

        /// <summary>根节点淡入。</summary>
        void StartFadeIn()
        {
            bool isRunning = m_FadeRoutine != null;
            if (isRunning)
            {
                StopCoroutine(m_FadeRoutine);
            }

            m_FadeRoutine = StartCoroutine(FadeIn());
        }

        /// <summary>CanvasGroup 透明度渐变。</summary>
        IEnumerator FadeIn()
        {
            float elapsed = 0f;
            float duration = LoginDefine.PANEL_FADE_DURATION;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float ratio = Mathf.Clamp01(elapsed / duration);
                m_CanvasGroup.alpha = ratio;
                yield return null;
            }

            m_CanvasGroup.alpha = 1f;
            m_FadeRoutine = null;
        }
    }
}
