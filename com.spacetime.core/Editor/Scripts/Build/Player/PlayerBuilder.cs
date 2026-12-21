using System;
using System.Collections.Generic;
using System.IO;
using ST.Core.Logging;
using ST.Core.Launch;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core
{
    /// <summary>Windows 独立包构建入口，供 Jenkins 通过 -executeMethod 调用。</summary>
    public static partial class PlayerBuilder
    {
        /// <summary>输出路径参数名。</summary>
        const string ARG_OUTPUT = "-BUILD_OUTPUT";

        /// <summary>打包配置路径参数名。</summary>
        const string ARG_CONFIG = "-BUILD_CONFIG";

        /// <summary>版本号参数名。</summary>
        const string ARG_VERSION = "-BUILD_VERSION";

        #region LR Modify xlj Jenkins Debug 构建开关
        /// <summary>是否启用 Debug 构建的参数名。</summary>
        const string ARG_DEBUG = "-BUILD_DEBUG";

        /// <summary>未传 Debug 参数时默认启用。</summary>
        const bool DEFAULT_DEBUG_BUILD = true;
        #endregion

        /// <summary>应用图标在工程内的资源路径。</summary>
        /// <summary>应用图标在工程内的目录，相对 Assets。</summary>
        const string APP_ICON_DIR_IN_ASSETS = "UI/Internal/Icon";
        /// <summary>应用图标文件名。</summary>
        const string APP_ICON_FILE_NAME = "icon.png";
        /// <summary>应用图标在工程内的资源路径。</summary>
        const string APP_ICON_ASSET_PATH = "Assets/UI/Internal/Icon/icon.png";

        /// <summary>玩家包必须启用的 UI AssetBundle 宏。</summary>
        const string DEFINE_UI_ASSETBUNDLE = "UI_ASSETBUNDLE";

        /// <summary>默认输出路径，相对于工程根目录。</summary>
        const string DEFAULT_OUTPUT = "Build/Windows/game.exe";

        /// <summary>LaunchShell 背景预制体路径。</summary>
        const string LAUNCH_SHELL_BACKGROUND_PREFAB_PATH =
            "Assets/Resources/Internal/Launch/LaunchShellBackgroundPanel.prefab";

        /// <summary>LaunchShell 进度面板预制体路径。</summary>
        const string LAUNCH_SHELL_UPDATE_PANEL_PREFAB_PATH =
            "Assets/Resources/Internal/Launch/ResourceUpdatePanel.prefab";

        /// <summary>LaunchShell 中文字体路径。</summary>
        const string LAUNCH_SHELL_FONT_PATH = "Assets/Resources/Internal/Launch/Font/fzhjt.ttf";

        /// <summary>LaunchShell 启动背景运行贴图路径。</summary>
        const string LAUNCH_SHELL_BACKGROUND_TEXTURE_PATH =
            "Assets/Resources/Internal/Launch/launch_background.png";

        /// <summary>LaunchShell 进度槽与错误区运行贴图路径。</summary>
        const string LAUNCH_SHELL_TRACK_SPRITE_PATH =
            "Assets/Resources/Internal/Launch/dr_btn_08.png";

        /// <summary>LaunchShell 进度填充与重试按钮运行贴图路径。</summary>
        const string LAUNCH_SHELL_FILL_SPRITE_PATH =
            "Assets/Resources/Internal/Launch/dr_btn_09.png";

        /// <summary>LaunchShell 内置资源必须随模板工程提交，不能在干净工作区依赖美术工程 junction。</summary>
        static readonly string[] s_LaunchShellResourcePaths = new string[]
        {
            LAUNCH_SHELL_BACKGROUND_PREFAB_PATH,
            LAUNCH_SHELL_UPDATE_PANEL_PREFAB_PATH,
            LAUNCH_SHELL_FONT_PATH,
            LAUNCH_SHELL_BACKGROUND_TEXTURE_PATH,
            LAUNCH_SHELL_TRACK_SPRITE_PATH,
            LAUNCH_SHELL_FILL_SPRITE_PATH,
        };

        /// <summary>Windows 打包配置，对应 publish/client/default/BuildConfig.json。</summary>
        [Serializable]
        class WinBuildConfig
        {
            /// <summary>产品名。</summary>
            public string productName;

            /// <summary>公司名。</summary>
            public string companyName;

            /// <summary>版本号。</summary>
            public string bundleVersion;

            /// <summary>应用标识（包名）。</summary>
            public string bundleIdentifier;

            /// <summary>额外脚本宏，分号分隔。</summary>
            public string defineSymbols;

            /// <summary>默认窗口宽度。</summary>
            public int screenWidth;

            /// <summary>默认窗口高度。</summary>
            public int screenHeight;

            /// <summary>是否全屏。</summary>
            public bool fullScreen;

            /// <summary>窗口是否允许运行时拖动改变尺寸。</summary>
            public bool resizableWindow;
        }

        /// <summary>打包前的 PlayerSettings 快照，构建后恢复。</summary>
        struct PlayerSettingsSnapshot
        {
            /// <summary>产品名。</summary>
            public string productName;

            /// <summary>公司名。</summary>
            public string companyName;

            /// <summary>版本号。</summary>
            public string bundleVersion;

            /// <summary>Standalone 应用标识。</summary>
            public string applicationIdentifier;

            /// <summary>默认窗口宽度。</summary>
            public int screenWidth;

            /// <summary>默认窗口高度。</summary>
            public int screenHeight;

            /// <summary>全屏模式。</summary>
            public FullScreenMode fullScreenMode;

            /// <summary>是否显示 Unity 内置闪屏。</summary>
            public bool splashShow;

            /// <summary>是否显示 Unity 标志。</summary>
            public bool splashShowUnityLogo;

            /// <summary>窗口是否允许运行时拖动改变尺寸。</summary>
            public bool resizableWindow;
        }

        /// <summary>构建 Windows 64 位独立包。</summary>
        public static void BuildWindows()
        {
            string outputPath = GetArgumentValue(ARG_OUTPUT);
            bool isOutputMissing = string.IsNullOrEmpty(outputPath);
            if (isOutputMissing)
            {
                outputPath = DEFAULT_OUTPUT;
            }

            string absoluteOutputPath = Path.GetFullPath(outputPath);
            string outputDirectory = Path.GetDirectoryName(absoluteOutputPath);
            bool isDirectoryMissing = string.IsNullOrEmpty(outputDirectory);
            if (!isDirectoryMissing)
            {
                Directory.CreateDirectory(outputDirectory);
            }

            string[] scenes = GetEnabledScenes();
            bool hasScenes = scenes.Length > 0;
            if (!hasScenes)
            {
                STLogger.LogError("[PlayerBuilder] 没有启用的场景，无法打包 Windows 独立包。");
                ExitBatchModeWithFailure();
                return;
            }

            WinBuildConfig config = LoadConfig(GetArgumentValue(ARG_CONFIG));
            string buildVersion = GetArgumentValue(ARG_VERSION);
            #region LR Modify xlj Jenkins Debug 构建开关
            bool isDebugEnabled = GetArgumentBool(ARG_DEBUG, DEFAULT_DEBUG_BUILD);
            #endregion
            PlayerSettingsSnapshot snapshot = CaptureSettings();
            BuildResult buildResult = BuildResult.Unknown;
            ulong totalSize = 0;
            try
            {
                bool hasConfig = config != null;
                if (hasConfig)
                {
                    ApplySettings(config, buildVersion);
                }

                // Unity 内置闪屏会让 PC 包先闪 Logo，首屏改由游戏自己的闪屏面板承担
                PlayerSettings.SplashScreen.show = false;
                PlayerSettings.SplashScreen.showUnityLogo = false;

                SyncSplashTextures();
                ApplyAppIcon(BuildTargetGroup.Standalone);

                string[] defines = hasConfig ? BuildDefines(config) : new[] { DEFINE_UI_ASSETBUNDLE };
                string bundleIdentifier = PlayerSettings.GetApplicationIdentifier(
                    BuildTargetGroup.Standalone);
                string defineText = string.Join(";", defines);
                STLogger.LogInfoF(
                    "[PlayerBuilder] ProductName={0}，CompanyName={1}，BundleIdentifier={2}，"
                    + "Version={3}，Defines={4}，Splash={5}，Resizable={6}",
                    PlayerSettings.productName, PlayerSettings.companyName, bundleIdentifier,
                    PlayerSettings.bundleVersion, defineText, PlayerSettings.SplashScreen.show,
                    PlayerSettings.resizableWindow);

                BuildPlayerOptions options = new BuildPlayerOptions();
                options.scenes = scenes;
                options.locationPathName = absoluteOutputPath;
                options.target = BuildTarget.StandaloneWindows64;
                options.targetGroup = BuildTargetGroup.Standalone;
                #region LR Modify xlj Windows Debug 构建开关
                // options.options = BuildOptions.None; 【旧】
                BuildOptions buildOptions = BuildOptions.None;
                if (isDebugEnabled)
                {
                    buildOptions = BuildOptions.Development;
                }

                options.options = buildOptions; // 【新】
                #endregion
                options.extraScriptingDefines = defines;

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                buildResult = summary.result;
                totalSize = summary.totalSize;
            }
            finally
            {
                RestoreSettings(snapshot);
            }

            bool isSucceeded = buildResult == BuildResult.Succeeded;
            if (isSucceeded)
            {
                STLogger.LogInfoF("[PlayerBuilder] Windows 打包成功：{0}，大小 {1} 字节",
                    absoluteOutputPath, totalSize);
                return;
            }

            STLogger.LogErrorF("[PlayerBuilder] Windows 打包失败：{0}，结果 {1}",
                absoluteOutputPath, buildResult);
            ExitBatchModeWithFailure();
        }

        /// <summary>读取已启用的场景路径。</summary>
        /// <returns>场景路径数组。</returns>
        static string[] GetEnabledScenes()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            List<string> scenePaths = new List<string>(scenes.Length);
            for (int i = 0; i < scenes.Length; ++i)
            {
                EditorBuildSettingsScene scene = scenes[i];
                bool isEnabled = scene.enabled;
                if (!isEnabled)
                {
                    continue;
                }

                scenePaths.Add(scene.path);
            }

            string[] result = scenePaths.ToArray();
            return result;
        }

        /// <summary>读取 Windows 打包配置。</summary>
        /// <param name="configPath">配置文件路径。</param>
        /// <returns>配置，缺失时返回 null。</returns>
        static WinBuildConfig LoadConfig(string configPath)
        {
            bool isPathMissing = string.IsNullOrEmpty(configPath);
            if (isPathMissing)
            {
                return null;
            }

            bool isFileExists = File.Exists(configPath);
            if (!isFileExists)
            {
                STLogger.LogWarningF("[PlayerBuilder] 打包配置不存在：{0}", configPath);
                return null;
            }

            string json = File.ReadAllText(configPath);
            WinBuildConfig config = JsonUtility.FromJson<WinBuildConfig>(json);
            return config;
        }

        /// <summary>应用打包配置到 PlayerSettings。</summary>
        /// <param name="config">打包配置。</param>
        /// <param name="buildVersion">命令行指定的版本号，允许为空。</param>
        static void ApplySettings(WinBuildConfig config, string buildVersion)
        {
            bool hasProductName = !string.IsNullOrEmpty(config.productName);
            if (hasProductName)
            {
                PlayerSettings.productName = config.productName;
            }

            bool hasCompanyName = !string.IsNullOrEmpty(config.companyName);
            if (hasCompanyName)
            {
                PlayerSettings.companyName = config.companyName;
            }

            bool hasBundleIdentifier = !string.IsNullOrEmpty(config.bundleIdentifier);
            if (hasBundleIdentifier)
            {
                PlayerSettings.SetApplicationIdentifier(
                    BuildTargetGroup.Standalone, config.bundleIdentifier);
            }

            string version = buildVersion;
            bool isVersionEmpty = string.IsNullOrEmpty(version);
            if (isVersionEmpty)
            {
                version = config.bundleVersion;
            }

            bool hasVersion = !string.IsNullOrEmpty(version);
            if (hasVersion)
            {
                PlayerSettings.bundleVersion = version;
            }

            bool hasScreenWidth = config.screenWidth > 0;
            if (hasScreenWidth)
            {
                PlayerSettings.defaultScreenWidth = config.screenWidth;
            }

            bool hasScreenHeight = config.screenHeight > 0;
            if (hasScreenHeight)
            {
                PlayerSettings.defaultScreenHeight = config.screenHeight;
            }

            FullScreenMode fullScreenMode = config.fullScreen
                ? FullScreenMode.FullScreenWindow
                : FullScreenMode.Windowed;
            PlayerSettings.fullScreenMode = fullScreenMode;
            PlayerSettings.resizableWindow = config.resizableWindow;
        }

        /// <summary>合并配置宏与必需的 UI AssetBundle 宏。</summary>
        /// <param name="config">打包配置。</param>
        /// <returns>去重后的宏数组。</returns>
        static string[] BuildDefines(WinBuildConfig config)
        {
            string[] result = MergeDefines(config.defineSymbols);
            return result;
        }

        /// <summary>合并配置宏与必需的 UI AssetBundle 宏。</summary>
        /// <param name="configDefines">配置里的宏文本，分号分隔。</param>
        /// <returns>去重后的宏数组。</returns>
        static string[] MergeDefines(string configDefines)
        {
            List<string> defines = new List<string>();
            defines.Add(DEFINE_UI_ASSETBUNDLE);

            bool hasConfigDefines = !string.IsNullOrEmpty(configDefines);
            if (hasConfigDefines)
            {
                string[] symbols = configDefines.Split(';');
                for (int i = 0; i < symbols.Length; ++i)
                {
                    string symbol = symbols[i].Trim();
                    bool isSymbolEmpty = string.IsNullOrEmpty(symbol);
                    if (isSymbolEmpty)
                    {
                        continue;
                    }

                    bool isDuplicate = defines.Contains(symbol);
                    if (!isDuplicate)
                    {
                        defines.Add(symbol);
                    }
                }
            }

            string[] result = defines.ToArray();
            return result;
        }

        /// <summary>记录当前 PlayerSettings。</summary>
        /// <returns>PlayerSettings 快照。</returns>
        static PlayerSettingsSnapshot CaptureSettings()
        {
            PlayerSettingsSnapshot snapshot = new PlayerSettingsSnapshot();
            snapshot.productName = PlayerSettings.productName;
            snapshot.companyName = PlayerSettings.companyName;
            snapshot.bundleVersion = PlayerSettings.bundleVersion;
            snapshot.applicationIdentifier = PlayerSettings.GetApplicationIdentifier(
                BuildTargetGroup.Standalone);
            snapshot.screenWidth = PlayerSettings.defaultScreenWidth;
            snapshot.screenHeight = PlayerSettings.defaultScreenHeight;
            snapshot.fullScreenMode = PlayerSettings.fullScreenMode;
            snapshot.splashShow = PlayerSettings.SplashScreen.show;
            snapshot.splashShowUnityLogo = PlayerSettings.SplashScreen.showUnityLogo;
            snapshot.resizableWindow = PlayerSettings.resizableWindow;
            return snapshot;
        }

        /// <summary>恢复打包前的 PlayerSettings。</summary>
        /// <param name="snapshot">PlayerSettings 快照。</param>
        static void RestoreSettings(PlayerSettingsSnapshot snapshot)
        {
            PlayerSettings.productName = snapshot.productName;
            PlayerSettings.companyName = snapshot.companyName;
            PlayerSettings.bundleVersion = snapshot.bundleVersion;
            PlayerSettings.SetApplicationIdentifier(
                BuildTargetGroup.Standalone, snapshot.applicationIdentifier);
            PlayerSettings.defaultScreenWidth = snapshot.screenWidth;
            PlayerSettings.defaultScreenHeight = snapshot.screenHeight;
            PlayerSettings.fullScreenMode = snapshot.fullScreenMode;
            PlayerSettings.SplashScreen.show = snapshot.splashShow;
            PlayerSettings.SplashScreen.showUnityLogo = snapshot.splashShowUnityLogo;
            PlayerSettings.resizableWindow = snapshot.resizableWindow;
        }

        /// <summary>把工程 UI/Internal/Splash 下的源图同步到 StreamingAssets 根目录，供闪屏运行时读取。</summary>
        static void SyncSplashTextures()
        {
            RemoveLegacySplashDir();

            string sourceDir = ResolveSplashSourceDir();
            bool isSourceEmpty = string.IsNullOrEmpty(sourceDir);
            if (isSourceEmpty)
            {
                STLogger.LogWarning("[PlayerBuilder] 闪屏源图目录不存在，跳过同步");
                return;
            }

            string targetDir = Path.Combine(Application.dataPath, SplashDefine.k_TargetDirInAssets);
            Directory.CreateDirectory(targetDir);

            string[] textureFiles = SplashDefine.s_TextureFiles;
            int copiedCount = 0;
            for (int i = 0; i < textureFiles.Length; ++i)
            {
                string fileName = textureFiles[i];
                string sourceFile = Path.Combine(sourceDir, fileName);
                bool isFileExists = File.Exists(sourceFile);
                if (!isFileExists)
                {
                    STLogger.LogWarningF("[PlayerBuilder] 闪屏贴图不存在：{0}", sourceFile);
                    continue;
                }

                string targetFile = Path.Combine(targetDir, fileName);
                File.Copy(sourceFile, targetFile, true);
                copiedCount += 1;
            }

            STLogger.LogInfoF("[PlayerBuilder] 闪屏源图已同步：{0} 张", copiedCount);
        }

        /// <summary>校验 LaunchShell 资源引用依赖完整，缺失时在打包前直接失败。</summary>
        /// <returns>全部资源均可由 Unity 资源数据库解析时返回 true。</returns>
        static bool ValidateLaunchShellResourceDependencies()
        {
            for (int i = 0; i < s_LaunchShellResourcePaths.Length; ++i)
            {
                string assetPath = s_LaunchShellResourcePaths[i];
                UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(assetPath);
                bool hasAsset = asset != null;
                if (!hasAsset)
                {
                    STLogger.LogErrorF("[PlayerBuilder] LaunchShell 资源依赖缺失：{0}", assetPath);
                    return false;
                }
            }

            bool hasValidBackground = ValidateLaunchShellBackgroundTexture();
            if (!hasValidBackground)
            {
                return false;
            }

            bool hasValidProgress = ValidateLaunchShellProgressSprites();
            if (!hasValidProgress)
            {
                return false;
            }

            STLogger.LogInfoF("[PlayerBuilder] LaunchShell 资源依赖校验通过：{0} 项",
                s_LaunchShellResourcePaths.Length);
            return true;
        }

        /// <summary>校验启动背景预制体的 RawImage 已引用项目内置背景贴图。</summary>
        /// <returns>背景节点和贴图引用一致时返回 true。</returns>
        static bool ValidateLaunchShellBackgroundTexture()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LAUNCH_SHELL_BACKGROUND_PREFAB_PATH);
            RawImage backgroundImage = null;
            if (prefab != null)
            {
                RawImage[] images = prefab.GetComponentsInChildren<RawImage>(true);
                for (int i = 0; i < images.Length; ++i)
                {
                    RawImage image = images[i];
                    bool isBackground = image.gameObject.name == "Background";
                    if (isBackground)
                    {
                        backgroundImage = image;
                        break;
                    }
                }
            }

            Texture2D expectedTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                LAUNCH_SHELL_BACKGROUND_TEXTURE_PATH);
            bool hasImage = backgroundImage != null;
            bool hasTexture = expectedTexture != null;
            bool isValid = hasImage && hasTexture && backgroundImage.texture == expectedTexture;
            if (!isValid)
            {
                STLogger.LogError(
                    "[PlayerBuilder] LaunchShell 启动背景贴图引用缺失：LaunchShellBackgroundPanel/Background");
            }

            return isValid;
        }

        /// <summary>校验进度面板四个 Image 节点引用了项目内置的进度条 Sprite。</summary>
        /// <returns>进度槽、填充、错误背景和重试按钮的 Sprite 引用均有效时返回 true。</returns>
        static bool ValidateLaunchShellProgressSprites()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                LAUNCH_SHELL_UPDATE_PANEL_PREFAB_PATH);
            Image[] images = prefab != null ? prefab.GetComponentsInChildren<Image>(true) : Array.Empty<Image>();
            Sprite trackSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LAUNCH_SHELL_TRACK_SPRITE_PATH);
            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LAUNCH_SHELL_FILL_SPRITE_PATH);
            bool hasTrack = ValidateLaunchShellSprite(images, "Track", trackSprite);
            bool hasErrorRoot = ValidateLaunchShellSprite(images, "ErrorRoot", trackSprite);
            bool hasProgressFill = ValidateLaunchShellSprite(images, "ProgressFill", fillSprite);
            bool hasRetryButton = ValidateLaunchShellSprite(images, "RetryButton", fillSprite);
            return hasTrack && hasErrorRoot && hasProgressFill && hasRetryButton;
        }

        /// <summary>查找指定名称的 Image 并比对 Sprite 引用。</summary>
        /// <param name="images">预制体中的全部 Image 组件。</param>
        /// <param name="objectName">需要校验的节点名。</param>
        /// <param name="expectedSprite">项目内置 Sprite。</param>
        /// <returns>节点存在、Sprite 已导入且引用一致时返回 true。</returns>
        static bool ValidateLaunchShellSprite(Image[] images, string objectName, Sprite expectedSprite)
        {
            Image matchedImage = null;
            for (int i = 0; i < images.Length; ++i)
            {
                Image image = images[i];
                bool isTarget = image.gameObject.name == objectName;
                if (isTarget)
                {
                    matchedImage = image;
                    break;
                }
            }

            bool hasImage = matchedImage != null;
            bool hasSprite = expectedSprite != null;
            bool isValid = hasImage && hasSprite && matchedImage.sprite == expectedSprite;
            if (!isValid)
            {
                STLogger.LogErrorF(
                    "[PlayerBuilder] LaunchShell 进度面板贴图引用缺失：ResourceUpdatePanel/{0}", objectName);
            }

            return isValid;
        }

        /// <summary>把工程内的应用图标写入 Unity 平台图标设置，不依赖 ProjectSettings 手工配置。</summary>
        /// <param name="group">目标平台分组。</param>
        static void ApplyAppIcon(BuildTargetGroup group)
        {
            bool hasAsset = EnsureAppIconAsset();
            if (!hasAsset)
            {
                STLogger.LogWarningF("[PlayerBuilder] 应用图标不存在，跳过图标设置：{0}", APP_ICON_ASSET_PATH);
                return;
            }

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(APP_ICON_ASSET_PATH);
            bool hasIcon = icon != null;
            if (!hasIcon)
            {
                STLogger.LogWarningF("[PlayerBuilder] 应用图标未导入，跳过图标设置：{0}", APP_ICON_ASSET_PATH);
                return;
            }

            Texture2D[] icons = new Texture2D[] { icon };
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, icons);
            PlayerSettings.SetIconsForTargetGroup(group, icons);
            STLogger.LogInfoF("[PlayerBuilder] 应用图标已设置：{0}", group);
        }

        /// <summary>确保应用图标已导入工程，CI 上没有 junction 时从美术工程复制。</summary>
        /// <returns>图标文件可用时返回 true。</returns>
        static bool EnsureAppIconAsset()
        {
            string assetsDir = Path.Combine(Application.dataPath, APP_ICON_DIR_IN_ASSETS);
            string targetFile = Path.Combine(assetsDir, APP_ICON_FILE_NAME);
            bool isTargetExists = File.Exists(targetFile);
            if (isTargetExists)
            {
                return true;
            }

            string sourceDir = ResolveAppIconSourceDir();
            bool isSourceEmpty = string.IsNullOrEmpty(sourceDir);
            if (isSourceEmpty)
            {
                return false;
            }

            Directory.CreateDirectory(assetsDir);
            string sourceFile = Path.Combine(sourceDir, APP_ICON_FILE_NAME);
            File.Copy(sourceFile, targetFile, true);
            AssetDatabase.ImportAsset(APP_ICON_ASSET_PATH);
            STLogger.LogInfoF("[PlayerBuilder] 应用图标已从美术工程复制：{0}", sourceFile);
            bool isCopied = File.Exists(targetFile);
            return isCopied;
        }

        /// <summary>解析应用图标源目录，优先用工程内 junction，CI 环境回退到美术工程目录。</summary>
        /// <returns>图标目录，缺失时为空字符串。</returns>
        static string ResolveAppIconSourceDir()
        {
            string assetsDir = Path.Combine(Application.dataPath, APP_ICON_DIR_IN_ASSETS);
            bool isAssetsDirExists = Directory.Exists(assetsDir);
            if (isAssetsDirExists)
            {
                return assetsDir;
            }

            string artDir = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "..", "art", "ui", "Assets", APP_ICON_DIR_IN_ASSETS));
            bool isArtDirExists = Directory.Exists(artDir);
            if (isArtDirExists)
            {
                return artDir;
            }

            return string.Empty;
        }

        /// <summary>解析闪屏源图目录，优先用工程内 junction，CI 环境回退到美术工程目录。</summary>
        static string ResolveSplashSourceDir()
        {
            string assetsDir = Path.Combine(Application.dataPath, SplashDefine.k_SourceDirInAssets);
            bool isAssetsDirExists = Directory.Exists(assetsDir);
            if (isAssetsDirExists)
            {
                STLogger.LogInfoF("[PlayerBuilder] 闪屏源图目录：{0}", assetsDir);
                return assetsDir;
            }

            string artDir = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "..", "art", "ui", "Assets", SplashDefine.k_SourceDirInAssets));
            bool isArtDirExists = Directory.Exists(artDir);
            if (isArtDirExists)
            {
                STLogger.LogInfoF("[PlayerBuilder] 闪屏源图目录（美术工程）：{0}", artDir);
                return artDir;
            }

            return string.Empty;
        }

        /// <summary>清理早期放在 StreamingAssets/splash 子目录下的残留贴图，避免旧图被打进包。</summary>
        static void RemoveLegacySplashDir()
        {
            string legacyDir = Path.Combine(Application.dataPath, SplashDefine.k_TargetDirInAssets, "splash");
            bool isLegacyExists = Directory.Exists(legacyDir);
            if (!isLegacyExists)
            {
                return;
            }

            Directory.Delete(legacyDir, true);
            STLogger.LogInfoF("[PlayerBuilder] 已清理旧闪屏目录：{0}", legacyDir);
        }

        /// <summary>读取 -key value 或 -key=value 形式的参数。</summary>
        /// <param name="key">参数名。</param>
        /// <returns>参数值，缺失时为空字符串。</returns>
        static string GetArgumentValue(string key)
        {
            string[] args = Environment.GetCommandLineArgs();
            string normalizedKey = key.TrimStart('-');
            string equalsPrefix = normalizedKey + "=";
            for (int i = 0; i < args.Length; ++i)
            {
                string argument = args[i];
                bool isEqualsForm = argument.StartsWith(equalsPrefix, StringComparison.OrdinalIgnoreCase);
                if (isEqualsForm)
                {
                    string value = argument.Substring(equalsPrefix.Length);
                    return value;
                }

                bool isKeyMatch = string.Equals(argument.TrimStart('-'), normalizedKey,
                    StringComparison.OrdinalIgnoreCase);
                if (isKeyMatch)
                {
                    bool hasNext = (i + 1) < args.Length;
                    if (hasNext)
                    {
                        string value = args[i + 1];
                        return value;
                    }
                }
            }

            return string.Empty;
        }

        #region LR Modify xlj Jenkins Debug 构建开关
        /// <summary>读取布尔参数，缺失或格式无效时使用默认值。</summary>
        /// <param name="key">参数名。</param>
        /// <param name="defaultValue">默认值。</param>
        /// <returns>解析后的布尔值。</returns>
        static bool GetArgumentBool(string key, bool defaultValue)
        {
            bool result = defaultValue;
            string argumentValue = GetArgumentValue(key);
            bool isArgumentValueMissing = string.IsNullOrEmpty(argumentValue);
            if (isArgumentValueMissing)
            {
                return result;
            }

            bool isParsed = bool.TryParse(argumentValue, out result);
            if (!isParsed)
            {
                STLogger.LogWarningF("[PlayerBuilder] 布尔参数格式无效：{0}={1}，使用默认值 {2}",
                    key, argumentValue, defaultValue);
                result = defaultValue;
            }

            return result;
        }
        #endregion

        /// <summary>批处理模式下以失败码退出。</summary>
        static void ExitBatchModeWithFailure()
        {
            bool isBatchMode = Application.isBatchMode;
            if (isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
