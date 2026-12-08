namespace ST.Core
{
    /// <summary>音频层，决定播放时的音量倍率。</summary>
    public enum AudioLayer
    {
        Default = 0, // 通用音效
        UI = 1, // 界面音效
    }

    /// <summary>通用音效编号，与参考工程的 AudioID 保持一致。</summary>
    public enum AudioID
    {
        None = 0,
        CommonTabClick = 201, // 通用页签切换
        CommonClose = 202, // 通用返回
        CommonOperateSucc = 204, // 通用操作成功
        CommonOperate = 206, // 通用按钮点击
        CommonSelect = 226, // 通用点选
        UISlidCommon = 270, // 通用滑动
    }

    /// <summary>
    /// 音频定义，集中存放银行文件、事件路径与音量配置键。
    /// </summary>
    public static class AudioDefine
    {
        // 路径定义
        public const string k_BankDir = "audio"; // BuildRes 下的银行目录
        public const string k_UIBank = "UI_01.bank"; // UI 音效银行
        public const string k_UIStringsBank = "UI_01.strings.bank"; // UI 银行字符串表

        // 事件定义
        public const string k_EventUIClick = "event:/sfx/ui/UI_01/se_ui_click"; // 通用按钮点击
        public const string k_EventUIBack = "event:/sfx/ui/UI_01/se_ui_back"; // 通用返回
        public const string k_EventUIClickCommon = "event:/sfx/ui/UI_01/se_ui_click_common"; // 通用点选
        public const string k_EventUISuccess = "event:/sfx/ui/UI_01/se_ui_success"; // 通用操作成功
        public const string k_EventUISlid = "event:/sfx/ui/UI_01/se_ui_slid"; // 通用滑动

        // 存档键
        public const string k_PrefMasterVolume = "audio.master.volume"; // 总音量
        public const string k_PrefDefaultVolume = "audio.default.volume"; // 默认层音量
        public const string k_PrefUIVolume = "audio.ui.volume"; // UI 层音量

        /// <summary>把音效编号解析成 FMOD 事件路径，未配置时返回空字符串。</summary>
        /// <param name="audioID">音效编号。</param>
        /// <returns>FMOD 事件路径。</returns>
        public static string GetEventPath(AudioID audioID)
        {
            string eventPath = string.Empty;
            switch (audioID)
            {
                case AudioID.CommonTabClick:
                    eventPath = k_EventUIClick;
                    break;
                case AudioID.CommonOperate:
                    eventPath = k_EventUIClick;
                    break;
                case AudioID.CommonClose:
                    eventPath = k_EventUIBack;
                    break;
                case AudioID.CommonOperateSucc:
                    eventPath = k_EventUISuccess;
                    break;
                case AudioID.CommonSelect:
                    eventPath = k_EventUIClickCommon;
                    break;
                case AudioID.UISlidCommon:
                    eventPath = k_EventUISlid;
                    break;
                default:
                    eventPath = string.Empty;
                    break;
            }

            return eventPath;
        }
    }
}
