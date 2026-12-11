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
        const float BACKGROUND_BASE_WIDTH = 2340f; // 背景基准宽度
        const float BACKGROUND_BASE_HEIGHT = 1080f; // 背景基准高度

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
        RectTransform m_BackgroundRect; // 背景矩形
        float m_LastBackgroundWidth; // 上次背景宽度
        float m_LastBackgroundHeight; // 上次背景高度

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
            UpdateBackgroundScale();
            StartFadeIn();
        }

        /// <summary>持续检查面板尺寸，按源工程规则缩放背景铺满屏幕。</summary>
        void Update()
        {
            UpdateBackgroundScale();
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
            if (hasBackground)
            {
                m_BackgroundRect = m_Background.rectTransform;
            }

            bool isPrefabIncomplete = !hasBackground || !hasVersionText;
            if (isPrefabIncomplete)
            {
                STLogger.LogError("[Login] ShellPanelNew 预制体缺少 Background 或 VersionText 节点。");
            }
        }

        /// <summary>按宽高比取较大缩放值，保证 2340×1080 背景覆盖整个面板。</summary>
        void UpdateBackgroundScale()
        {
            RectTransform panelRect = transform as RectTransform;
            RectTransform backgroundRect = m_BackgroundRect;
            bool hasPanelRect = panelRect != null;
            bool hasBackgroundRect = backgroundRect != null;
            bool canScale = hasPanelRect && hasBackgroundRect;
            if (!canScale)
            {
                return;
            }

            Rect rect = panelRect.rect;
            float width = rect.width;
            float height = rect.height;
            bool hasValidSize = width > 0f && height > 0f;
            if (!hasValidSize)
            {
                return;
            }

            bool isSameWidth = Mathf.Approximately(width, m_LastBackgroundWidth);
            bool isSameHeight = Mathf.Approximately(height, m_LastBackgroundHeight);
            bool isUnchanged = isSameWidth && isSameHeight;
            if (isUnchanged)
            {
                return;
            }

            float scale = height / BACKGROUND_BASE_HEIGHT;
            bool isWideScreen = width > BACKGROUND_BASE_WIDTH;
            if (isWideScreen)
            {
                scale = width / BACKGROUND_BASE_WIDTH;
            }

            Vector3 scaleVector = new Vector3(scale, scale, 1f);
            backgroundRect.localScale = scaleVector;
            m_LastBackgroundWidth = width;
            m_LastBackgroundHeight = height;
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
