namespace ST.Core.Launch
{
    /// <summary>
    /// 闪屏定义，集中存放预制体路径、贴图目录与播放节奏，避免散落在面板与模块中。
    /// </summary>
    public static class SplashDefine
    {
        // 路径定义
        public const string k_PrefabPath = "Internal/Splash/SplashPanel"; // Resources 下的闪屏预制体路径
        public const string k_TextureDir = "splash"; // StreamingAssets 下的闪屏贴图目录
        public const string k_EditorTextureDir = "design/splash"; // 编辑器回退用的源图目录，相对仓库根

        // 节奏定义
        public const float k_FadeTime = 0.25f; // 单张图淡入与淡出的时长
        public const float k_DefaultHoldTime = 2f; // 未配置停留时长时使用的默认值
    }
}
