using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UI;

namespace ST.Business.GM
{
    /// <summary>精简调试信息面板，显示运行性能概况并提供 GM 面板入口。</summary>
    public class ShellDebugInfoPanel : MonoBehaviour
    {
        /// <summary>性能信息刷新间隔。</summary>
        const float REFRESH_INTERVAL = 0.5f;

        /// <summary>调试信息文本。</summary>
        [SerializeField]
        Text m_ContentText;

        /// <summary>打开 GM 面板的按钮。</summary>
        [SerializeField]
        Button m_GmButton;

        /// <summary>复用的文本拼接缓冲。</summary>
        readonly StringBuilder m_ContentBuilder = new StringBuilder(256);

        /// <summary>当前帧率。</summary>
        float m_Fps;

        /// <summary>帧率采样计时。</summary>
        float m_FpsTimer;

        /// <summary>帧率采样帧数。</summary>
        int m_FpsFrameCount;

        /// <summary>初始化 GM 按钮监听。</summary>
        void Awake()
        {
            bool hasGmButton = m_GmButton != null;
            if (hasGmButton)
            {
                m_GmButton.onClick.AddListener(OnClickGm);
            }
        }

        /// <summary>面板启用时立即刷新一次内容。</summary>
        void OnEnable()
        {
            RefreshContent();
        }

        /// <summary>销毁时移除 GM 按钮监听。</summary>
        void OnDestroy()
        {
            bool hasGmButton = m_GmButton != null;
            if (hasGmButton)
            {
                m_GmButton.onClick.RemoveListener(OnClickGm);
            }
        }

        /// <summary>采样帧率并按固定间隔刷新调试信息。</summary>
        void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            bool isDeltaTimeInvalid = deltaTime <= 0f;
            if (isDeltaTimeInvalid)
            {
                return;
            }

            m_FpsFrameCount++;
            m_FpsTimer += deltaTime;

            bool isTimeToRefresh = m_FpsTimer >= REFRESH_INTERVAL;
            if (!isTimeToRefresh)
            {
                return;
            }

            m_Fps = m_FpsFrameCount / m_FpsTimer;
            m_FpsTimer = 0f;
            m_FpsFrameCount = 0;
            RefreshContent();
        }

        /// <summary>刷新 FPS、GC 与内存信息。</summary>
        void RefreshContent()
        {
            bool hasContentText = m_ContentText != null;
            if (!hasContentText)
            {
                return;
            }

            long monoUsedBytes = Profiler.GetMonoUsedSizeLong();
            long monoHeapBytes = Profiler.GetMonoHeapSizeLong();
            float monoUsedMb = monoUsedBytes / (1024f * 1024f);
            float monoHeapMb = monoHeapBytes / (1024f * 1024f);
            int gcCount = System.GC.CollectionCount(0);

            m_ContentBuilder.Clear();
            m_ContentBuilder.AppendFormat("FPS: {0:F1}\n", m_Fps);
            m_ContentBuilder.AppendFormat("GC: {0}\n", gcCount);
            m_ContentBuilder.AppendFormat("MO: {0:F1} / {1:F1} MB\n", monoUsedMb, monoHeapMb);
            m_ContentBuilder.AppendFormat("SC: {0} x {1}\n", Screen.width, Screen.height);
            m_ContentBuilder.AppendFormat("PL: {0}\n", Application.platform);
            m_ContentBuilder.AppendFormat("VER: {0}", Application.version);

            m_ContentText.text = m_ContentBuilder.ToString();
        }

        /// <summary>打开现有 GM 面板。</summary>
        void OnClickGm()
        {
            GMModule module = GMModule.S;
            bool isModuleNull = module == null;
            if (isModuleNull)
            {
                return;
            }

            module.OpenGMBox();
        }
    }
}
