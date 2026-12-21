using System;
using System.IO;
using ST.Core.Logging;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ST.Core
{
    /// <summary>Android 玩家包构建入口，供 Jenkins 通过 -executeMethod 调用。</summary>
    public static partial class PlayerBuilder
    {
        /// <summary>默认导出目录，相对于工程根目录。</summary>
        const string DEFAULT_ANDROID_OUTPUT = "Build/Android/project";

        /// <summary>目标 CPU 架构参数名。</summary>
        const string ARG_ANDROID_ARCH = "-BUILD_ARCH";

        /// <summary>默认目标架构。</summary>
        const string DEFAULT_ANDROID_ARCH = "ARM64";

        /// <summary>自定义签名参数的环境变量名。</summary>
        const string ENV_KEYSTORE_PATH = "ANDROID_KEYSTORE_PATH";
        const string ENV_KEYSTORE_PASS = "ANDROID_KEYSTORE_PASS";
        const string ENV_KEYALIAS_NAME = "ANDROID_KEYALIAS_NAME";
        const string ENV_KEYALIAS_PASS = "ANDROID_KEYALIAS_PASS";

        /// <summary>Android 打包配置，与 Windows 共用 client/project/BuildConfig.json。</summary>
        [Serializable]
        class AndroidBuildConfig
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
        }

        /// <summary>打包前的 Android PlayerSettings 快照，构建后恢复。</summary>
        struct AndroidSettingsSnapshot
        {
            /// <summary>产品名。</summary>
            public string productName;

            /// <summary>公司名。</summary>
            public string companyName;

            /// <summary>版本号。</summary>
            public string bundleVersion;

            /// <summary>Android 应用标识。</summary>
            public string applicationIdentifier;

            /// <summary>脚本后端。</summary>
            public ScriptingImplementation scriptingBackend;

            /// <summary>IL2CPP 编译配置。</summary>
            public Il2CppCompilerConfiguration il2CppConfiguration;

            /// <summary>最小 SDK。</summary>
            public AndroidSdkVersions minSdkVersion;

            /// <summary>目标 SDK。</summary>
            public AndroidSdkVersions targetSdkVersion;

            /// <summary>目标架构。</summary>
            public AndroidArchitecture targetArchitectures;

            /// <summary>安全区渲染。</summary>
            public bool renderOutsideSafeArea;

            /// <summary>默认屏幕方向。</summary>
            public UIOrientation defaultInterfaceOrientation;

            /// <summary>允许竖屏。</summary>
            public bool allowedAutorotateToPortrait;

            /// <summary>允许倒置竖屏。</summary>
            public bool allowedAutorotateToPortraitUpsideDown;

            /// <summary>允许右横屏。</summary>
            public bool allowedAutorotateToLandscapeRight;

            /// <summary>允许左横屏。</summary>
            public bool allowedAutorotateToLandscapeLeft;

            /// <summary>是否导出 Gradle 工程。</summary>
            public bool exportAsGoogleAndroidProject;

            /// <summary>是否显示 Unity 内置闪屏。</summary>
            public bool splashShow;

            /// <summary>是否显示 Unity 标志。</summary>
            public bool splashShowUnityLogo;

            /// <summary>是否启用自定义签名。</summary>
            public bool useCustomKeystore;

            /// <summary>签名文件路径。</summary>
            public string keystoreName;

            /// <summary>签名别名。</summary>
            public string keyaliasName;

            /// <summary>Unity 运行时的明文 HTTP 策略。</summary>
            public InsecureHttpOption insecureHttpOption;
        }

        /// <summary>导出 Android Gradle 工程，APK 由 Jenkins 后续用 gradle 生成。</summary>
        public static void BuildAndroid()
        {
            string outputPath = GetArgumentValue(ARG_OUTPUT);
            bool isOutputMissing = string.IsNullOrEmpty(outputPath);
            if (isOutputMissing)
            {
                outputPath = DEFAULT_ANDROID_OUTPUT;
            }

            string absoluteOutputPath = Path.GetFullPath(outputPath);
            Directory.CreateDirectory(absoluteOutputPath);

            string[] scenes = GetEnabledScenes();
            bool hasScenes = scenes.Length > 0;
            if (!hasScenes)
            {
                STLogger.LogError("[PlayerBuilder] 没有启用的场景，无法导出 Android 工程。");
                ExitBatchModeWithFailure();
                return;
            }

            AndroidBuildConfig config = LoadAndroidConfig(GetArgumentValue(ARG_CONFIG));
            string buildVersion = GetArgumentValue(ARG_VERSION);
            string targetArch = GetArgumentValue(ARG_ANDROID_ARCH);
            bool isArchMissing = string.IsNullOrEmpty(targetArch);
            if (isArchMissing)
            {
                targetArch = DEFAULT_ANDROID_ARCH;
            }

            #region LR Modify xlj Jenkins Debug 构建开关
            bool isDebugEnabled = GetArgumentBool(ARG_DEBUG, DEFAULT_DEBUG_BUILD);
            #endregion
            AndroidSettingsSnapshot snapshot = CaptureAndroidSettings();
            BuildResult buildResult = BuildResult.Unknown;
            ulong totalSize = 0;
            PanelUIResourceLinkGuard panelUIResourceGuard = null;
            try
            {
                bool hasConfig = config != null;
                if (hasConfig)
                {
                    ApplyAndroidSettings(config, buildVersion);
                }

                ApplyAndroidPlatformSettings(targetArch, isDebugEnabled);
                ApplyAndroidKeystore();

                // 首屏交给游戏自己的闪屏面板，Android 同样关闭 Unity 内置闪屏
                PlayerSettings.SplashScreen.show = false;
                PlayerSettings.SplashScreen.showUnityLogo = false;

                SyncSplashTextures();
                bool hasLaunchShellDependencies = ValidateLaunchShellResourceDependencies();
                if (!hasLaunchShellDependencies)
                {
                    ExitBatchModeWithFailure();
                    return;
                }

                ApplyAppIcon(BuildTargetGroup.Android);

                string configDefines = hasConfig ? config.defineSymbols : string.Empty;
                string[] defines = MergeDefines(configDefines);
                string defineText = string.Join(";", defines);
                AndroidArchitecture architectures = PlayerSettings.Android.targetArchitectures;
                string applicationIdentifier = PlayerSettings.GetApplicationIdentifier(
                    BuildTargetGroup.Android);
                STLogger.LogInfoF(
                    "[PlayerBuilder] Android ProductName={0}，BundleIdentifier={1}，Version={2}，"
                    + "Defines={3}，Arch={4}，Keystore={5}",
                    PlayerSettings.productName, applicationIdentifier,
                    PlayerSettings.bundleVersion, defineText, architectures,
                    PlayerSettings.Android.useCustomKeystore);

                BuildPlayerOptions options = new BuildPlayerOptions();
                options.scenes = scenes;
                options.locationPathName = absoluteOutputPath;
                options.target = BuildTarget.Android;
                options.targetGroup = BuildTargetGroup.Android;
                #region LR Modify xlj Android Debug 构建开关
                // options.options = BuildOptions.None; 【旧】
                BuildOptions buildOptions = BuildOptions.None;
                if (isDebugEnabled)
                {
                    buildOptions = BuildOptions.Development;
                }

                options.options = buildOptions; // 【新】
                #endregion
                options.extraScriptingDefines = defines;

                panelUIResourceGuard = PanelUIResourceLinkGuard.MoveOut();
                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                buildResult = summary.result;
                totalSize = summary.totalSize;
            }
            finally
            {
                bool hasPanelUIResourceGuard = panelUIResourceGuard != null;
                if (hasPanelUIResourceGuard)
                {
                    panelUIResourceGuard.Restore();
                }

                RestoreAndroidSettings(snapshot);
            }

            bool isSucceeded = buildResult == BuildResult.Succeeded;
            if (isSucceeded)
            {
                STLogger.LogInfoF("[PlayerBuilder] Android 工程导出成功：{0}，大小 {1} 字节",
                    absoluteOutputPath, totalSize);
                return;
            }

            STLogger.LogErrorF("[PlayerBuilder] Android 工程导出失败：{0}，结果 {1}",
                absoluteOutputPath, buildResult);
            ExitBatchModeWithFailure();
        }

        /// <summary>应用 Android 平台相关的构建选项。</summary>
        /// <param name="targetArch">目标架构文本，可包含 ARM64 与 ARMv7。</param>
        static void ApplyAndroidPlatformSettings(string targetArch, bool isDebugEnabled)
        {
            // 与参考工程一致：导出 Gradle 工程，APK 由 Jenkins 之后用 gradle assembleRelease 生成
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.graphicsJobs = false;
            PlayerSettings.Android.blitType = AndroidBlitType.Auto;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            // 固定横屏，禁用自动旋转
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;

            // SDK 版本对齐参考工程的 Android 配置
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel22;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel30;
            PlayerSettings.Android.targetArchitectures = ResolveArchitectures(targetArch);

            // 正式包使用 IL2CPP + Master，兼容 .NET Standard 2.0
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(
                BuildTargetGroup.Android, Il2CppCompilerConfiguration.Master);
            PlayerSettings.SetApiCompatibilityLevel(
                BuildTargetGroup.Android, ApiCompatibilityLevel.NET_Standard_2_0);

            // 内网测试 Debug 包允许 HTTP localpatchserver，Release 包继续只允许 HTTPS。
            InsecureHttpOption insecureHttpOption = InsecureHttpOption.NotAllowed;
            if (isDebugEnabled)
            {
                insecureHttpOption = InsecureHttpOption.DevelopmentOnly;
            }

            PlayerSettings.insecureHttpOption = insecureHttpOption;

            // Gradle 导出模式下不要同时让 Unity 直接出包
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
            EditorUserBuildSettings.buildAppBundle = false;
        }

        /// <summary>把架构文本转换成 Unity 的架构枚举。</summary>
        /// <param name="targetArch">架构文本。</param>
        /// <returns>架构枚举，未识别时回退到 ARM64。</returns>
        static AndroidArchitecture ResolveArchitectures(string targetArch)
        {
            AndroidArchitecture architectures = AndroidArchitecture.None;
            // 64 位给真机，32 位用于老设备兼容
            bool isUpperArch = targetArch.IndexOf("ARM64", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isLowerArch = targetArch.IndexOf("ARMv7", StringComparison.OrdinalIgnoreCase) >= 0;
            if (isUpperArch)
            {
                architectures = architectures | AndroidArchitecture.ARM64;
            }

            if (isLowerArch)
            {
                architectures = architectures | AndroidArchitecture.ARMv7;
            }

            bool isKnownArch = architectures != AndroidArchitecture.None;
            if (!isKnownArch)
            {
                architectures = AndroidArchitecture.ARM64;
            }

            return architectures;
        }

        /// <summary>读取 Android 打包配置。</summary>
        /// <param name="configPath">配置文件路径。</param>
        /// <returns>配置，缺失时返回 null。</returns>
        static AndroidBuildConfig LoadAndroidConfig(string configPath)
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
            AndroidBuildConfig config = JsonUtility.FromJson<AndroidBuildConfig>(json);
            return config;
        }

        /// <summary>应用打包配置到 Android PlayerSettings。</summary>
        /// <param name="config">打包配置。</param>
        /// <param name="buildVersion">命令行指定的版本号，允许为空。</param>
        static void ApplyAndroidSettings(AndroidBuildConfig config, string buildVersion)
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
                    BuildTargetGroup.Android, config.bundleIdentifier);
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
        }

        /// <summary>按环境变量启用自定义签名，四项齐全才生效。</summary>
        static void ApplyAndroidKeystore()
        {
            string keystorePath = ReadEnvironmentValue(ENV_KEYSTORE_PATH);
            string keystorePass = ReadEnvironmentValue(ENV_KEYSTORE_PASS);
            string keyaliasName = ReadEnvironmentValue(ENV_KEYALIAS_NAME);
            string keyaliasPass = ReadEnvironmentValue(ENV_KEYALIAS_PASS);
            bool hasPath = !string.IsNullOrEmpty(keystorePath);
            bool hasPass = !string.IsNullOrEmpty(keystorePass);
            bool hasAlias = !string.IsNullOrEmpty(keyaliasName);
            bool hasAliasPass = !string.IsNullOrEmpty(keyaliasPass);
            bool hasAllValues = hasPath && hasPass && hasAlias && hasAliasPass;
            if (!hasAllValues)
            {
                STLogger.LogInfo("[PlayerBuilder] 未提供完整签名参数，沿用工程原有签名设置");
                return;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = keyaliasName;
            PlayerSettings.Android.keyaliasPass = keyaliasPass;
            STLogger.LogInfoF("[PlayerBuilder] 启用自定义签名：{0}", keyaliasName);
        }

        /// <summary>读取环境变量并去掉首尾空白。</summary>
        /// <param name="name">环境变量名。</param>
        /// <returns>值，缺失时返回空字符串。</returns>
        static string ReadEnvironmentValue(string name)
        {
            string value = Environment.GetEnvironmentVariable(name);
            if (value == null)
            {
                value = string.Empty;
            }

            string trimmedValue = value.Trim();
            return trimmedValue;
        }

        /// <summary>记录当前 Android PlayerSettings。</summary>
        /// <returns>PlayerSettings 快照。</returns>
        static AndroidSettingsSnapshot CaptureAndroidSettings()
        {
            AndroidSettingsSnapshot snapshot = new AndroidSettingsSnapshot();
            snapshot.productName = PlayerSettings.productName;
            snapshot.companyName = PlayerSettings.companyName;
            snapshot.bundleVersion = PlayerSettings.bundleVersion;
            snapshot.applicationIdentifier = PlayerSettings.GetApplicationIdentifier(
                BuildTargetGroup.Android);
            snapshot.scriptingBackend = PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android);
            snapshot.il2CppConfiguration = PlayerSettings.GetIl2CppCompilerConfiguration(
                BuildTargetGroup.Android);
            snapshot.minSdkVersion = PlayerSettings.Android.minSdkVersion;
            snapshot.targetSdkVersion = PlayerSettings.Android.targetSdkVersion;
            snapshot.targetArchitectures = PlayerSettings.Android.targetArchitectures;
            snapshot.renderOutsideSafeArea = PlayerSettings.Android.renderOutsideSafeArea;
            snapshot.defaultInterfaceOrientation = PlayerSettings.defaultInterfaceOrientation;
            snapshot.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortrait;
            snapshot.allowedAutorotateToPortraitUpsideDown =
                PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            snapshot.allowedAutorotateToLandscapeRight = PlayerSettings.allowedAutorotateToLandscapeRight;
            snapshot.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeLeft;
            snapshot.exportAsGoogleAndroidProject = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            snapshot.splashShow = PlayerSettings.SplashScreen.show;
            snapshot.splashShowUnityLogo = PlayerSettings.SplashScreen.showUnityLogo;
            snapshot.useCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            snapshot.keystoreName = PlayerSettings.Android.keystoreName;
            snapshot.keyaliasName = PlayerSettings.Android.keyaliasName;
            snapshot.insecureHttpOption = PlayerSettings.insecureHttpOption;
            return snapshot;
        }

        /// <summary>恢复打包前的 Android PlayerSettings。</summary>
        /// <param name="snapshot">PlayerSettings 快照。</param>
        static void RestoreAndroidSettings(AndroidSettingsSnapshot snapshot)
        {
            PlayerSettings.productName = snapshot.productName;
            PlayerSettings.companyName = snapshot.companyName;
            PlayerSettings.bundleVersion = snapshot.bundleVersion;
            PlayerSettings.SetApplicationIdentifier(
                BuildTargetGroup.Android, snapshot.applicationIdentifier);
            PlayerSettings.SetScriptingBackend(
                BuildTargetGroup.Android, snapshot.scriptingBackend);
            PlayerSettings.SetIl2CppCompilerConfiguration(
                BuildTargetGroup.Android, snapshot.il2CppConfiguration);
            PlayerSettings.Android.minSdkVersion = snapshot.minSdkVersion;
            PlayerSettings.Android.targetSdkVersion = snapshot.targetSdkVersion;
            PlayerSettings.Android.targetArchitectures = snapshot.targetArchitectures;
            PlayerSettings.Android.renderOutsideSafeArea = snapshot.renderOutsideSafeArea;
            PlayerSettings.defaultInterfaceOrientation = snapshot.defaultInterfaceOrientation;
            PlayerSettings.allowedAutorotateToPortrait = snapshot.allowedAutorotateToPortrait;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown =
                snapshot.allowedAutorotateToPortraitUpsideDown;
            PlayerSettings.allowedAutorotateToLandscapeRight = snapshot.allowedAutorotateToLandscapeRight;
            PlayerSettings.allowedAutorotateToLandscapeLeft = snapshot.allowedAutorotateToLandscapeLeft;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = snapshot.exportAsGoogleAndroidProject;
            PlayerSettings.SplashScreen.show = snapshot.splashShow;
            PlayerSettings.SplashScreen.showUnityLogo = snapshot.splashShowUnityLogo;
            PlayerSettings.Android.useCustomKeystore = snapshot.useCustomKeystore;
            PlayerSettings.Android.keystoreName = snapshot.keystoreName;
            PlayerSettings.Android.keyaliasName = snapshot.keyaliasName;
            PlayerSettings.insecureHttpOption = snapshot.insecureHttpOption;
        }
    }
}

