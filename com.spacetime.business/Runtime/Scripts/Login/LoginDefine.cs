namespace ST.Business.Login
{
    /// <summary>
    /// 登录模块常量定义，集中存放资源路径、持久化键与界面标识，避免散落在模块和面板中。
    /// </summary>
    public static class LoginDefine
    {
        // UI Bundle 路径
#if UNITY_EDITOR
        public const string PANEL_PATH = "UI/prefab/"; // 编辑器面板目录
        public const string SERVER_CONFIG_PATH = "UI/Internal/Login/"; // 编辑区区服配置目录
#else
        public const string PANEL_PATH = "ui/prefab/"; // 运行时面板 Bundle 目录
        public const string SERVER_CONFIG_PATH = "ui/internal/login/"; // 运行时区服配置 Bundle 目录
#endif
        public const string SHELL_PANEL_FILENAME = "ShellPanelNew"; // 登录背景预制体名
        public const string LOGIN_PANEL_FILENAME = "LoginFormalPanel"; // 登录表单预制体名
        public const string SERVER_CONFIG_FILENAME = "login_servers"; // 区服配置文件名

        // UI ID
        public const int SHELL_UI_ID = 9100; // 登录背景面板 UIData ID
        public const int LOGIN_UI_ID = 9101; // 登录表单面板 UIData ID

        // 持久化键
        public const string ACCOUNT_KEY = "ST.Login.Account"; // 最近使用的账号
        public const string SERVER_ID_KEY = "ST.Login.ServerId"; // 上次选择的区服 ID
        public const string AGREEMENT_KEY = "ST.Login.Agreement"; // 用户协议勾选状态

        // 默认文案
        public const string DEFAULT_GAME_TITLE = "时空游戏"; // 默认游戏标题
        public const string DEFAULT_ACCOUNT = "lr3617"; // 默认演示账号
        public const string DEFAULT_LEGAL_TEXT = "健康游戏忠告：抵制不良游戏，拒绝盗版游戏。注意自我保护，谨防受骗上当。\n" +
            "适度游戏益脑，沉迷游戏伤身。合理安排时间，享受健康生活。"; // 默认健康游戏提示
        public const string DEFAULT_NOTICE_TITLE = "公告"; // 默认公告标题
        public const string DEFAULT_NOTICE_CONTENT = "欢迎来到时空游戏。\n\n区服列表可在 login_servers.json 中配置。"; // 默认公告内容
        public const string DEFAULT_PROTOCOL_TITLE = "游戏用户协议"; // 默认用户协议标题
        public const string DEFAULT_PROTOCOL_CONTENT = "欢迎使用本游戏。使用本游戏即表示您已阅读并同意用户协议。"; // 默认用户协议内容
        public const string DEFAULT_PRIVACY_TITLE = "隐私保护指引"; // 默认隐私指引标题
        public const string DEFAULT_PRIVACY_CONTENT = "我们会在必要范围内处理您的账号与设备信息，用于登录和账号安全。"; // 默认隐私指引内容

        // 交互节奏
        public const float TOAST_DURATION = 2.2f; // 浮动提示显示时长
        public const float PREVIEW_LOGIN_DELAY = 0.8f; // 演示登录等待时长
        public const float PANEL_FADE_DURATION = 0.25f; // 登录面板淡入时长
        public const float BACKGROUND_ZOOM_DURATION = 12f; // 背景缓慢缩放周期
        public const float BACKGROUND_ZOOM_SCALE = 1.04f; // 背景最大缩放比例

        // 布局尺寸
        public const int LOGIN_CONTENT_WIDTH = 520; // 登录主内容宽度
        public const int SERVER_ROW_HEIGHT = 72; // 区服行高度
    }

    /// <summary>区服负载状态。</summary>
    public enum LoginServerLoadState : byte
    {
        Smooth = 0, // 流畅
        Busy = 1, // 繁忙
        Maintenance = 2, // 维护中
    }

    /// <summary>点击开始游戏后的处理结果。</summary>
    public enum LoginEnterResult : byte
    {
        Started = 0, // 已开始登录
        AlreadyRunning = 1, // 登录请求正在处理中
        NoServer = 2, // 尚未选择区服
        AgreementRequired = 3, // 尚未同意用户协议
        AccountRequired = 4, // 账号为空
    }
}