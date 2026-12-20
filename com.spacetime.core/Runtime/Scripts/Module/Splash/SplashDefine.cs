namespace ST.Core.Launch
{
    /// <summary>
    /// 闪屏定义，集中存放预制体路径、贴图目录与播放节奏，避免散落在面板与模块中。
    /// </summary>
    public static class SplashDefine
    {
        // 路径定义
        public const string k_PrefabPath = "Internal/Splash/SplashPanel"; // Resources 下的闪屏预制体路径
        public const string k_ResourceUpdatePanelPrefabPath = "Internal/Launch/ResourceUpdatePanel"; // 热更面板路径
        public const string k_BackgroundPanelPrefabPath = "Internal/Launch/LaunchShellBackgroundPanel"; // 热更背景
        public const int k_SortingOrder = 30500; // 闪屏层级，高于启动背景并低于资源更新面板
        public const string k_SourceDirInAssets = "UI/BuildAsset/Splash"; // 不参与 UI 打包的闪屏源图目录，相对 Assets
        public const string k_TargetDirInAssets = "StreamingAssets"; // 打包时贴图复制到的目录，相对 Assets

        // 节奏定义
        public const float k_FadeTime = 0.25f; // 单张图淡入与淡出的时长
        public const float k_DefaultHoldTime = 2f; // 未配置停留时长时使用的默认值

        // 贴图清单
        public static readonly string[] s_TextureFiles = new string[] // 参与打包的闪屏贴图文件名
        {
            "lingren_sdk_logo_cg2.png",
            "lingren_base_splash_icon.png",
        };
    }
}
