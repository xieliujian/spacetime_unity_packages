using UnityEngine;
using UnityEngine.Profiling;

namespace ST.Business.GM
{
    /// <summary>调试信息面板刷新部分，输出运行性能与平台信息。</summary>
    public partial class ShellDebugInfoPanel
    {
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
            int gcCount = System.GC.CollectionCount(0) + System.GC.CollectionCount(1) + System.GC.CollectionCount(2);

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
