using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Business.GM
{
    /// <summary>调试信息面板成员定义，集中存放显示字段与采样状态。</summary>
    public partial class ShellDebugInfoPanel
    {
        /// <summary>性能信息刷新间隔。</summary>
        const float REFRESH_INTERVAL = 0.5f;

        /// <summary>调试信息文本。</summary>
        [SerializeField]
        TextMeshProUGUI m_ContentText;

        /// <summary>覆盖整个面板的隐藏按钮，点击后打开 GM 面板。</summary>
        [SerializeField]
        Button m_OpenButton;

        /// <summary>可拖动的面板根节点。</summary>
        [SerializeField]
        RectTransform m_PanelRoot;

        /// <summary>面板所在画布，用于换算拖动位移。</summary>
        Canvas m_Canvas;

        /// <summary>复用的文本拼接缓冲。</summary>
        readonly StringBuilder m_ContentBuilder = new StringBuilder(256);

        /// <summary>当前帧率。</summary>
        float m_Fps;

        /// <summary>帧率采样计时。</summary>
        float m_FpsTimer;

        /// <summary>帧率采样帧数。</summary>
        int m_FpsFrameCount;
    }
}
