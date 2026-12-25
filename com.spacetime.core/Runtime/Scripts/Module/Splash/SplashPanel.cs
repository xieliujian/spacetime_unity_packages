using System.Collections;
using System.Collections.Generic;
using System.IO;
using ST.Core.Logging;
using ST.Core.Native;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.Launch
{
    /// <summary>
    /// 闪屏面板，首张贴图启动时直接显示，随后按预制体上的顺序逐张切换，最后一张停在屏幕上等待整体淡出。
    /// <para>
    /// 贴图不进入图集；WebGL 同步读取微信代码包内的 PNG 解码，其它平台从 StreamingAssets 读取。
    /// </para>
    /// </summary>
    public class SplashPanel : MonoBehaviour
    {
        /// <summary>铺底背景，整体淡出时与前景一起变透明。</summary>
        [SerializeField]
        RawImage m_RawImageBg;

        /// <summary>承载闪屏贴图的前景。</summary>
        [SerializeField]
        RawImage m_RawImageLogo;

        /// <summary>闪屏贴图文件名，按播放顺序排列。</summary>
        [SerializeField]
        string[] m_LogoPaths = new string[0];

        /// <summary>每张贴图的停留时长，索引与贴图一一对应。</summary>
        [SerializeField]
        float[] m_LogoTimes = new float[0];

        /// <summary>运行时解码出来的贴图，索引与贴图配置保持一致，缺失位置为 null。</summary>
        readonly List<Texture2D> m_LogoTextures = new List<Texture2D>(4);

        /// <summary>运行时从 PNG 字节解码并需要销毁的贴图。</summary>
        readonly List<Texture2D> m_OwnedTextures = new List<Texture2D>(4);

        /// <summary>微信小游戏代码包内闪屏贴图目录。</summary>
        const string WECHAT_SPLASH_PACKAGE_DIR = "wx-game-kit/images/";

        /// <summary>播放协程句柄。</summary>
        Coroutine m_PlayRoutine;

        /// <summary>整体淡出协程句柄。</summary>
        Coroutine m_CloseRoutine;

        /// <summary>最后一张是否已经播放完毕。</summary>
        bool m_IsPlayFinished;

        /// <summary>是否已经整体淡出完成。</summary>
        bool m_IsClosed;

        /// <summary>本次闪屏开始播放时的 Unity 运行时间（毫秒），用于统计真实闪屏耗时。</summary>
        double m_ShowStartTimeMs;

        /// <summary>最后一张是否已经播放完毕。</summary>
        public bool isPlayFinished
        {
            get
            {
                return m_IsPlayFinished;
            }
        }

        /// <summary>是否已经整体淡出完成。</summary>
        public bool isClosed
        {
            get
            {
                return m_IsClosed;
            }
        }

        /// <summary>开始时初始化贴图缓存，解码失败的文件只记录警告。</summary>
        void Awake()
        {
            ApplyFullScreenRect();
            InitTextures();
        }

        /// <summary>实例化后强制铺满父节点，避免预制体在根 Canvas 下被序列化成 0 尺寸。</summary>
        void ApplyFullScreenRect()
        {
            RectTransform rect = transform as RectTransform;
            bool isRectNull = rect == null;
            if (isRectNull)
            {
                return;
            }

            rect.localScale = Vector3.one;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        /// <summary>面板销毁时释放运行时创建的贴图。</summary>
        void OnDestroy()
        {
            for (int i = 0; i < m_OwnedTextures.Count; ++i)
            {
                Texture2D texture = m_OwnedTextures[i];
                bool isTextureNull = texture == null;
                if (isTextureNull)
                {
                    continue;
                }

                Destroy(texture);
            }

            m_OwnedTextures.Clear();
            m_LogoTextures.Clear();
        }

        /// <summary>从头开始播放闪屏序列。</summary>
        public void StartShow()
        {
            m_IsPlayFinished = false;
            m_IsClosed = false;
            m_ShowStartTimeMs = Time.realtimeSinceStartupAsDouble * 1000d;

            bool hasBackground = m_RawImageBg != null;
            if (hasBackground)
            {
                m_RawImageBg.color = new Color(1f, 1f, 1f, 1f);
            }

            bool hasLogo = m_RawImageLogo != null;
            if (hasLogo)
            {
                m_RawImageLogo.color = new Color(1f, 1f, 1f, 1f);
            }

            bool hasTexture = m_LogoTextures.Count > 0;
            if (!hasTexture)
            {
                STLogger.LogInfoF("[Splash] 没有可用闪屏贴图，跳过游戏内闪屏，Unity运行={0:F0}ms",
                    Time.realtimeSinceStartupAsDouble * 1000d);
                m_IsPlayFinished = true;
                m_IsClosed = true;
                StartCoroutine(NotifyNativeSplashReadyAfterFrame());
                return;
            }

            m_PlayRoutine = StartCoroutine(PlayAll());
            StartCoroutine(NotifyNativeSplashReadyAfterFrame());
        }

        /// <summary>请求整体淡出，播放中调用会中断当前序列。</summary>
        public void StartClose()
        {
            bool isCloseStarted = m_IsClosed || m_CloseRoutine != null;
            if (isCloseStarted)
            {
                return;
            }

            bool isPlayRunning = m_PlayRoutine != null;
            if (isPlayRunning)
            {
                StopCoroutine(m_PlayRoutine);
                m_PlayRoutine = null;
            }

            m_IsPlayFinished = true;
            m_CloseRoutine = StartCoroutine(PlayClose());
        }

        /// <summary>首张贴图立即显示，其余贴图按顺序淡入停留，最后一张保持可见直到整体淡出。</summary>
        IEnumerator PlayAll()
        {
            int textureCount = m_LogoTextures.Count;
            int firstIndex = -1;
            int lastIndex = -1;
            for (int i = 0; i < textureCount; ++i)
            {
                Texture2D texture = m_LogoTextures[i];
                bool isTextureNull = texture == null;
                if (isTextureNull)
                {
                    continue;
                }

                bool isFirstValidTexture = firstIndex < 0;
                if (isFirstValidTexture)
                {
                    firstIndex = i;
                }

                lastIndex = i;
            }

            bool hasVisibleTexture = firstIndex >= 0;
            if (!hasVisibleTexture)
            {
                STLogger.LogInfoF("[Splash] 闪屏贴图均不可用，跳过游戏内闪屏，Unity运行={0:F0}ms",
                    Time.realtimeSinceStartupAsDouble * 1000d);
                m_PlayRoutine = null;
                m_IsPlayFinished = true;
                yield break;
            }

            STLogger.LogInfoF("[Splash] 开始播放游戏内闪屏：{0} 张", lastIndex - firstIndex + 1);

            for (int i = firstIndex; i <= lastIndex; ++i)
            {
                Texture2D texture = m_LogoTextures[i];
                bool isTextureNull = texture == null;
                if (isTextureNull)
                {
                    continue;
                }

                m_RawImageLogo.texture = texture;
                m_RawImageLogo.SetNativeSize();
                STLogger.LogInfoF("[Splash] 显示闪屏贴图：{0}", m_LogoPaths[i]);

                bool isFirstVisibleTexture = (i == firstIndex);
                if (isFirstVisibleTexture)
                {
                    m_RawImageLogo.color = new Color(1f, 1f, 1f, 1f);
                }
                else
                {
                    yield return FadeAlpha(m_RawImageLogo, 0f, 1f, SplashDefine.k_FadeTime);
                }

                yield return new WaitForSecondsRealtime(GetHoldTime(i));

                bool isLastVisibleTexture = (i == lastIndex);
                if (isLastVisibleTexture)
                {
                    continue;
                }

                yield return FadeAlpha(m_RawImageLogo, 1f, 0f, SplashDefine.k_FadeTime);
            }

            m_PlayRoutine = null;
            m_IsPlayFinished = true;
            double revealElapsedMs = Time.realtimeSinceStartupAsDouble * 1000d - m_ShowStartTimeMs;
            STLogger.LogInfoF(
                "[Splash] 两段闪屏播放完成，耗时={0:F0}ms，Unity运行={1:F0}ms",
                revealElapsedMs,
                Time.realtimeSinceStartupAsDouble * 1000d);
        }

        /// <summary>等当前帧完成渲染后再通知原生层移除启动遮罩。</summary>
        IEnumerator NotifyNativeSplashReadyAfterFrame()
        {
            yield return null;
            NativeModule.NotifySplashReady();
        }

        /// <summary>把前景与背景一起淡出，完成后关闭对象。</summary>
        IEnumerator PlayClose()
        {
            bool hasLogo = m_RawImageLogo != null;
            if (hasLogo)
            {
                float logoAlpha = m_RawImageLogo.color.a;
                yield return FadeAlpha(m_RawImageLogo, logoAlpha, 0f, SplashDefine.k_FadeTime);
            }

            bool hasBackground = m_RawImageBg != null;
            if (hasBackground)
            {
                float backgroundAlpha = m_RawImageBg.color.a;
                yield return FadeAlpha(m_RawImageBg, backgroundAlpha, 0f, SplashDefine.k_FadeTime);
            }

            m_CloseRoutine = null;
            m_IsClosed = true;
            STLogger.LogInfoF("[Splash] 闪屏整体淡出完成，Unity运行={0:F0}ms",
                Time.realtimeSinceStartupAsDouble * 1000d);

            gameObject.SetActive(false);
        }

        /// <summary>在给定时间内把目标图的透明度调整到指定值。</summary>
        IEnumerator FadeAlpha(RawImage image, float fromAlpha, float toAlpha, float duration)
        {
            bool isImageNull = image == null;
            if (isImageNull)
            {
                yield break;
            }

            Color color = image.color;
            color.a = fromAlpha;
            image.color = color;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float ratio = Mathf.Clamp01(elapsed / duration);
                color.a = Mathf.Lerp(fromAlpha, toAlpha, ratio);
                image.color = color;
                yield return null;
            }

            color.a = toAlpha;
            image.color = color;
        }

        /// <summary>逐个解码配置里的贴图，缺失或解码失败的位置保留 null。</summary>
        void InitTextures()
        {
            m_LogoTextures.Clear();
            m_OwnedTextures.Clear();
            int embeddedCount = 0;
            int runtimeCount = 0;

            for (int i = 0; i < m_LogoPaths.Length; ++i)
            {
                string fileName = m_LogoPaths[i];
                Texture2D texture = null;
#if UNITY_WEBGL && !UNITY_EDITOR
                try
                {
                    // 微信小游戏不向 C# 暴露可同步读取的 StreamingAssets 路径；
                    // 构建器已把源图写入代码包 wx-game-kit/images，这里经 jslib 同步取字节后解码，
                    // 不修改通用预制体或 Resources，Android/iOS 保持原有 StreamingAssets/原生读取流程。
                    byte[] packageContent = WeChatNative.ReadPackageFile(WECHAT_SPLASH_PACKAGE_DIR + fileName);
                    texture = DecodeTexture(packageContent);
                    bool hasPackageTexture = texture != null;
                    if (hasPackageTexture)
                    {
                        embeddedCount++;
                        m_OwnedTextures.Add(texture);
                        STLogger.LogInfoF("[Splash] 使用微信包内闪屏贴图：{0}（{1} 字节）",
                            fileName, packageContent.Length);
                    }
                }
                catch (IOException exception)
                {
                    STLogger.LogInfoF("[Splash] 读取微信包内闪屏贴图失败：{0}，{1}",
                        fileName, exception.Message);
                }
#endif
                if (texture == null)
                {
                    texture = LoadTexture(fileName);
                    bool hasRuntimeTexture = texture != null;
                    if (hasRuntimeTexture)
                    {
                        m_OwnedTextures.Add(texture);
                        runtimeCount++;
                    }
                }

                bool isTextureNull = texture == null;
                if (isTextureNull)
                {
                    STLogger.LogWarningF("[Splash] 闪屏贴图缺失或无法解码：{0}", fileName);
                }

                m_LogoTextures.Add(texture);
            }

            STLogger.LogInfoF("[Splash] 闪屏贴图载入完成：微信包内 {0}，外部 {1}，配置总数 {2}",
                embeddedCount, runtimeCount, m_LogoPaths.Length);

            bool hasTexture = m_LogoTextures.Count > 0;
            if (!hasTexture)
            {
                STLogger.LogWarning("[Splash] 没有配置闪屏贴图，启动流程将跳过闪屏");
            }
        }

        /// <summary>读取贴图字节并解码成运行时贴图。</summary>
        static Texture2D LoadTexture(string fileName)
        {
            byte[] content = LoadTextureContent(fileName);
            return DecodeTexture(content);
        }

        /// <summary>把 PNG 字节解码为运行时贴图，内容为空或解码失败时返回 null。</summary>
        static Texture2D DecodeTexture(byte[] content)
        {
            bool isContentEmpty = content == null;
            if (isContentEmpty)
            {
                return null;
            }

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool isLoaded = texture.LoadImage(content);
            if (!isLoaded)
            {
                Destroy(texture);
                return null;
            }

            return texture;
        }

        /// <summary>读取贴图字节，Android 走原生库同步读 APK，其余平台读 StreamingAssets 文件。</summary>
        static byte[] LoadTextureContent(string fileName)
        {
            bool isNameEmpty = string.IsNullOrEmpty(fileName);
            if (isNameEmpty)
            {
                return null;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            byte[] androidContent = AssetFileHandler.ReadAllBytes(fileName);
            bool hasAndroidContent = androidContent != null;
            if (hasAndroidContent)
            {
                return androidContent;
            }
#endif

            string path = ResolveTexturePath(fileName);
            bool isPathEmpty = string.IsNullOrEmpty(path);
            if (isPathEmpty)
            {
                return null;
            }

            bool isFileExists = File.Exists(path);
            if (!isFileExists)
            {
                return null;
            }

            byte[] content = File.ReadAllBytes(path);
            return content;
        }

        /// <summary>解析贴图路径，先读 StreamingAssets，再用资源包根目录兜底。</summary>
        static string ResolveTexturePath(string fileName)
        {
            string streamingRoot = Application.streamingAssetsPath;
            string streamingPath = Path.Combine(streamingRoot, fileName);
            bool isStreamingExists = File.Exists(streamingPath);
            if (isStreamingExists)
            {
                return streamingPath;
            }

            string bundleRoot = FilePath.streamingAssetsPath;
            string bundlePath = Path.Combine(bundleRoot, fileName);
            bool isBundleExists = File.Exists(bundlePath);
            if (isBundleExists)
            {
                return bundlePath;
            }

            return streamingPath;
        }

        /// <summary>读取指定索引的停留时长，未配置时使用默认值。</summary>
        float GetHoldTime(int index)
        {
            bool isIndexOutOfRange = index < 0 || index >= m_LogoTimes.Length;
            if (isIndexOutOfRange)
            {
                return SplashDefine.k_DefaultHoldTime;
            }

            float holdTime = m_LogoTimes[index];
            bool isHoldTimeInvalid = holdTime <= 0f;
            if (isHoldTimeInvalid)
            {
                return SplashDefine.k_DefaultHoldTime;
            }

            return holdTime;
        }
    }
}
