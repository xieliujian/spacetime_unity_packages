namespace ST.Core
{
    /// <summary>UI 交互产生的通用音效信号，供 Core 音频模块订阅。</summary>
    public static class UISoundEvent
    {
        /// <summary>列表开始拖动时触发的音效信号。</summary>
        static readonly RunEvent s_OnScrollDrag = new RunEvent();

        /// <summary>列表开始拖动音效事件。</summary>
        public static RunEvent onScrollDrag
        {
            get { return s_OnScrollDrag; }
        }

        /// <summary>通知已订阅的模块列表发生了可触发滑动音的拖动。</summary>
        public static void NotifyScrollDrag()
        {
            s_OnScrollDrag.Invoke();
        }
    }
}
