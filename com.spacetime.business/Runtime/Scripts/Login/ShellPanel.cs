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

        RawImage m_Background; // 背景图
        TextMeshProUGUI m_VersionText; // 版本号
        CanvasGroup m_CanvasGroup; // 根节点透明度
        Coroutine m_FadeRoutine; // 淡入协程
        Coroutine m_ZoomRoutine; // 背景缩放协程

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

        /// <summary>开始背景缩放动画。</summary>
        public void Play()
        {
            bool isRunning = m_ZoomRoutine != null;
            if (isRunning)
            {
                return;
            }

            m_ZoomRoutine = StartCoroutine(PlayZoom());
        }

        /// <summary>暂停背景缩放动画。</summary>
        public void Pause()
        {
            bool isRunning = m_ZoomRoutine != null;
            if (!isRunning)
            {
                return;
            }

            StopCoroutine(m_ZoomRoutine);
            m_ZoomRoutine = null;
            bool hasBackground = m_Background != null;
            if (hasBackground)
            {
                m_Background.rectTransform.localScale = Vector3.one;
            }
        }

        /// <summary>恢复背景缩放动画。</summary>
        public void Resume()
        {
            Play();
        }

        /// <summary>面板创建时构建背景与版本号。</summary>
        protected override void OnCreate()
        {
            LoginUIUtility.SetFont(m_Font);
            BuildUI();
        }

        /// <summary>面板打开时开始动画并清空背景层版本号。</summary>
        /// <param name="args">打开参数。</param>
        protected override void OnOpen(object[] args)
        {
            SetVersionText(string.Empty);
            Play();
            StartFadeIn();
        }

        /// <summary>面板关闭时停止动画。</summary>
        protected override void OnClose()
        {
            Pause();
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
            m_ZoomRoutine = null;
        }

        /// <summary>创建全屏背景与版本号。</summary>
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

            bool hasTexture = m_BackgroundTexture != null;
            if (hasTexture)
            {
                m_Background = CreateRawImage(m_BackgroundTexture);
                AspectRatioFitter fitter = m_Background.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = m_BackgroundTexture.width / (float)m_BackgroundTexture.height;
            }
            else
            {
                STLogger.LogWarning("[Login] ShellPanelNew 预制体没有配置登录背景贴图。");
                CreateFallbackBackground();
            }

            Image fade = LoginUIUtility.CreateImage("BottomFade", transform,
                new Color(0f, 0f, 0f, 1f), LoginUIUtility.GetVerticalFadeSprite(), Image.Type.Simple);
            RectTransform fadeRect = fade.rectTransform;
            fadeRect.anchorMin = new Vector2(0f, 0f);
            fadeRect.anchorMax = new Vector2(1f, 0.42f);
            fadeRect.offsetMin = Vector2.zero;
            fadeRect.offsetMax = Vector2.zero;

            m_VersionText = LoginUIUtility.CreateText("VersionText", transform, string.Empty,
                LoginUITheme.NORMAL_FONT_SIZE, LoginUITheme.TEXT_SECONDARY, TextAnchor.LowerLeft);
            RectTransform versionRect = m_VersionText.rectTransform;
            versionRect.anchorMin = new Vector2(0f, 0f);
            versionRect.anchorMax = new Vector2(0f, 0f);
            versionRect.pivot = new Vector2(0f, 0f);
            versionRect.anchoredPosition = new Vector2(40f, 30f);
            versionRect.sizeDelta = new Vector2(420f, 36f);
        }

        /// <summary>创建铺满根节点的 RawImage。</summary>
        /// <param name="texture">背景贴图。</param>
        /// <returns>背景 RawImage。</returns>
        RawImage CreateRawImage(Texture2D texture)
        {
            RectTransform rect = LoginUIUtility.CreateRect("Background", transform);
            LoginUIUtility.Stretch(rect);
            RawImage rawImage = rect.gameObject.AddComponent<RawImage>();
            rawImage.texture = texture;
            rawImage.color = Color.white;
            rawImage.raycastTarget = false;
            return rawImage;
        }

        /// <summary>背景缺失时创建深蓝纯色背景。</summary>
        void CreateFallbackBackground()
        {
            Image background = LoginUIUtility.CreateImage("Background", transform,
                new Color(0.06f, 0.12f, 0.22f, 1f), LoginUIUtility.GetWhiteSprite(), Image.Type.Simple);
            LoginUIUtility.Stretch(background.rectTransform);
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

        /// <summary>背景持续缩放。</summary>
        IEnumerator PlayZoom()
        {
            while (true)
            {
                bool hasBackground = m_Background != null;
                if (hasBackground)
                {
                    float time = Time.unscaledTime / LoginDefine.BACKGROUND_ZOOM_DURATION;
                    float ratio = Mathf.PingPong(time, 1f);
                    float scaleValue = Mathf.Lerp(1f, LoginDefine.BACKGROUND_ZOOM_SCALE, ratio);
                    Vector3 scale = new Vector3(scaleValue, scaleValue, 1f);
                    m_Background.rectTransform.localScale = scale;
                }

                yield return null;
            }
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