using System;
using System.IO;
using ST.Core.Logging;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ST.Core
{
    /// <summary>iOS Xcode 工程导出入口，供 Jenkins 通过 -executeMethod 调用。</summary>
    public static partial class PlayerBuilder
    {
        /// <summary>默认 Xcode 工程输出目录，相对于工程根目录。</summary>
        const string DEFAULT_IOS_OUTPUT = "Build/iOS/project";

        /// <summary>iOS 打包配置，与 Windows、Android 共用 BuildConfig.json 字段。</summary>
        [Serializable]
        class IOSBuildConfig
        {
            /// <summary>产品名。</summary>
            public string productName;

            /// <summary>公司名。</summary>
            public string companyName;

            /// <summary>版本号。</summary>
            public string bundleVersion;

            /// <summary>应用标识（Bundle Identifier）。</summary>
            public string bundleIdentifier;

            /// <summary>额外脚本宏，分号分隔。</summary>
            public string defineSymbols;
        }

        /// <summary>打包前的 iOS PlayerSettings 快照，构建结束后恢复。</summary>
        struct IOSSettingsSnapshot
        {
            /// <summary>产品名。</summary>
            public string productName;

            /// <summary>公司名。</summary>
            public string companyName;

            /// <summary>版本号。</summary>
            public string bundleVersion;

            /// <summary>iOS 应用标识。</summary>
            public string applicationIdentifier;

            /// <summary>Apple 开发者团队编号。</summary>
            public string appleDeveloperTeamID;

            /// <summary>脚本后端。</summary>
            public ScriptingImplementation scriptingBackend;

            /// <summary>IL2CPP 编译配置。</summary>
            public Il2CppCompilerConfiguration il2CppConfiguration;

            /// <summary>是否启用自动签名。</summary>
            public bool appleEnableAutomaticSigning;

            /// <summary>手动描述文件 UUID。</summary>
            public string appleManualProvisioningProfileID;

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

            /// <summary>是否显示 Unity 内置闪屏。</summary>
            public bool splashShow;

            /// <summary>是否显示 Unity 标志。</summary>
            public bool splashShowUnityLogo;

            /// <summary>Unity 网络层是否允许明文 HTTP。</summary>
            public InsecureHttpOption insecureHttpOption;
        }

        /// <summary>导出 Unity iOS Xcode 工程，IPA 由 Jenkins 后续在 macOS 上生成。</summary>
        public static void BuildIOS()
        {
            string outputPath = GetArgumentValue(ARG_OUTPUT);
            bool isOutputMissing = string.IsNullOrEmpty(outputPath);
            if (isOutputMissing)
            {
                outputPath = DEFAULT_IOS_OUTPUT;
            }

            string absoluteOutputPath = Path.GetFullPath(outputPath);
            Directory.CreateDirectory(absoluteOutputPath);

            string[] scenes = GetEnabledScenes();
            bool hasScenes = scenes.Length > 0;
            if (!hasScenes)
            {
                STLogger.LogError("[PlayerBuilder] 没有启用的场景，无法导出 iOS 工程。");
                ExitBatchModeWithFailure();
                return;
            }

            IOSBuildConfig config = LoadIOSConfig(GetArgumentValue(ARG_CONFIG));
            string buildVersion = GetArgumentValue(ARG_VERSION);
            #region LR Modify xlj Jenkins Debug 构建开关
            bool isDebugEnabled = GetArgumentBool(ARG_DEBUG, DEFAULT_DEBUG_BUILD);
            #endregion
            IOSSettingsSnapshot snapshot = CaptureIOSSettings();
            BuildResult buildResult = BuildResult.Unknown;
            ulong totalSize = 0;
            PanelUIResourceLinkGuard panelUIResourceGuard = null;
            try
            {
                bool hasConfig = config != null;
                if (hasConfig)
                {
                    ApplyIOSSettings(config, buildVersion);
                }

                ApplyIOSPlatformSettings(isDebugEnabled);
                ApplyIOSSigning();

                // 首屏由游戏自己的闪屏面板承担，iOS 同样关闭 Unity 内置闪屏
                PlayerSettings.SplashScreen.show = false;
                PlayerSettings.SplashScreen.showUnityLogo = false;

                SyncSplashTextures();
                bool hasLaunchShellDependencies = ValidateLaunchShellResourceDependencies();
                if (!hasLaunchShellDependencies)
                {
                    ExitBatchModeWithFailure();
                    return;
                }

                ApplyAppIcon(BuildTargetGroup.iOS);

                string configDefines = hasConfig ? config.defineSymbols : string.Empty;
                string[] defines = MergeDefines(configDefines);
                string defineText = string.Join(";", defines);
                string applicationIdentifier = PlayerSettings.GetApplicationIdentifier(
                    BuildTargetGroup.iOS);
                STLogger.LogInfoF(
                    "[PlayerBuilder] iOS ProductName={0}，BundleIdentifier={1}，Version={2}，"
                    + "Defines={3}，Team={4}，AutomaticSigning={5}",
                    PlayerSettings.productName, applicationIdentifier, PlayerSettings.bundleVersion,
                    defineText, PlayerSettings.iOS.appleDeveloperTeamID,
                    PlayerSettings.iOS.appleEnableAutomaticSigning);

                BuildPlayerOptions options = new BuildPlayerOptions();
                options.scenes = scenes;
                options.locationPathName = absoluteOutputPath;
                options.target = BuildTarget.iOS;
                options.targetGroup = BuildTargetGroup.iOS;
                #region LR Modify xlj iOS Debug 构建开关
                BuildOptions buildOptions = BuildOptions.None;
                if (isDebugEnabled)
                {
                    buildOptions = BuildOptions.Development;
                }

                options.options = buildOptions;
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

                RestoreIOSSettings(snapshot);
            }

            bool isSucceeded = buildResult == BuildResult.Succeeded;
            if (isSucceeded)
            {
                STLogger.LogInfoF("[PlayerBuilder] iOS 工程导出成功：{0}，大小 {1} 字节",
                    absoluteOutputPath, totalSize);
                return;
            }

            STLogger.LogErrorF("[PlayerBuilder] iOS 工程导出失败：{0}，结果 {1}",
                absoluteOutputPath, buildResult);
            ExitBatchModeWithFailure();
        }

        /// <summary>应用 iOS 平台固定选项，确保 Xcode 导出前脚本后端和屏幕方向一致。</summary>
        static void ApplyIOSPlatformSettings(bool isDebugEnabled)
        {
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.graphicsJobs = false;
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;

            // 固定横屏，禁止自动旋转
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;

            // iOS 真机使用 IL2CPP 和 Master 配置，接口兼容级别与现有移动端一致
            PlayerSettings.SetScriptingBackend(
                BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(
                BuildTargetGroup.iOS, Il2CppCompilerConfiguration.Master);
            PlayerSettings.SetApiCompatibilityLevel(
                BuildTargetGroup.iOS, ApiCompatibilityLevel.NET_Standard_2_0);

            // Debug 测试包允许访问局域网 HTTP localpatchserver；Release 继续只允许 HTTPS。
            PlayerSettings.insecureHttpOption = isDebugEnabled
                ? InsecureHttpOption.DevelopmentOnly
                : InsecureHttpOption.NotAllowed;
        }

        /// <summary>按环境变量应用 iOS 签名团队，未提供时保留工程原有配置。</summary>
        static void ApplyIOSSigning()
        {
            string teamId = ReadEnvironmentValue("IOS_TEAM_ID");
            bool isTeamMissing = string.IsNullOrEmpty(teamId);
            if (isTeamMissing)
            {
                STLogger.LogInfo("[PlayerBuilder] 未提供 IOS_TEAM_ID，沿用工程原有 iOS 签名设置");
                return;
            }

            PlayerSettings.iOS.appleDeveloperTeamID = teamId;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;

            string profileId = ReadEnvironmentValue("IOS_PROVISIONING_PROFILE_ID");
            bool hasProfileId = !string.IsNullOrEmpty(profileId);
            if (hasProfileId)
            {
                PlayerSettings.iOS.appleEnableAutomaticSigning = false;
                PlayerSettings.iOS.iOSManualProvisioningProfileID = profileId;
            }

            STLogger.LogInfoF("[PlayerBuilder] iOS 签名团队={0}，Automatic={1}", teamId,
                PlayerSettings.iOS.appleEnableAutomaticSigning);
        }

        /// <summary>读取 iOS 打包配置。</summary>
        /// <param name="configPath">配置文件路径。</param>
        /// <returns>配置，缺失时返回 null。</returns>
        static IOSBuildConfig LoadIOSConfig(string configPath)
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
            IOSBuildConfig config = JsonUtility.FromJson<IOSBuildConfig>(json);
            return config;
        }

        /// <summary>应用打包配置到 iOS PlayerSettings。</summary>
        /// <param name="config">打包配置。</param>
        /// <param name="buildVersion">命令行指定的版本号，允许为空。</param>
        static void ApplyIOSSettings(IOSBuildConfig config, string buildVersion)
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
                    BuildTargetGroup.iOS, config.bundleIdentifier);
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

        /// <summary>记录当前 iOS PlayerSettings。</summary>
        /// <returns>PlayerSettings 快照。</returns>
        static IOSSettingsSnapshot CaptureIOSSettings()
        {
            IOSSettingsSnapshot snapshot = new IOSSettingsSnapshot();
            snapshot.productName = PlayerSettings.productName;
            snapshot.companyName = PlayerSettings.companyName;
            snapshot.bundleVersion = PlayerSettings.bundleVersion;
            snapshot.applicationIdentifier = PlayerSettings.GetApplicationIdentifier(
                BuildTargetGroup.iOS);
            snapshot.appleDeveloperTeamID = PlayerSettings.iOS.appleDeveloperTeamID;
            snapshot.scriptingBackend = PlayerSettings.GetScriptingBackend(BuildTargetGroup.iOS);
            snapshot.il2CppConfiguration = PlayerSettings.GetIl2CppCompilerConfiguration(
                BuildTargetGroup.iOS);
            snapshot.appleEnableAutomaticSigning = PlayerSettings.iOS.appleEnableAutomaticSigning;
            snapshot.appleManualProvisioningProfileID =
                PlayerSettings.iOS.iOSManualProvisioningProfileID;
            snapshot.defaultInterfaceOrientation = PlayerSettings.defaultInterfaceOrientation;
            snapshot.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortrait;
            snapshot.allowedAutorotateToPortraitUpsideDown =
                PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            snapshot.allowedAutorotateToLandscapeRight = PlayerSettings.allowedAutorotateToLandscapeRight;
            snapshot.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeLeft;
            snapshot.splashShow = PlayerSettings.SplashScreen.show;
            snapshot.splashShowUnityLogo = PlayerSettings.SplashScreen.showUnityLogo;
            snapshot.insecureHttpOption = PlayerSettings.insecureHttpOption;
            return snapshot;
        }

        /// <summary>恢复打包前的 iOS PlayerSettings。</summary>
        /// <param name="snapshot">PlayerSettings 快照。</param>
        static void RestoreIOSSettings(IOSSettingsSnapshot snapshot)
        {
            PlayerSettings.productName = snapshot.productName;
            PlayerSettings.companyName = snapshot.companyName;
            PlayerSettings.bundleVersion = snapshot.bundleVersion;
            PlayerSettings.SetApplicationIdentifier(
                BuildTargetGroup.iOS, snapshot.applicationIdentifier);
            PlayerSettings.iOS.appleDeveloperTeamID = snapshot.appleDeveloperTeamID;
            PlayerSettings.SetScriptingBackend(
                BuildTargetGroup.iOS, snapshot.scriptingBackend);
            PlayerSettings.SetIl2CppCompilerConfiguration(
                BuildTargetGroup.iOS, snapshot.il2CppConfiguration);
            PlayerSettings.iOS.appleEnableAutomaticSigning = snapshot.appleEnableAutomaticSigning;
            PlayerSettings.iOS.iOSManualProvisioningProfileID =
                snapshot.appleManualProvisioningProfileID;
            PlayerSettings.defaultInterfaceOrientation = snapshot.defaultInterfaceOrientation;
            PlayerSettings.allowedAutorotateToPortrait = snapshot.allowedAutorotateToPortrait;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown =
                snapshot.allowedAutorotateToPortraitUpsideDown;
            PlayerSettings.allowedAutorotateToLandscapeRight = snapshot.allowedAutorotateToLandscapeRight;
            PlayerSettings.allowedAutorotateToLandscapeLeft = snapshot.allowedAutorotateToLandscapeLeft;
            PlayerSettings.SplashScreen.show = snapshot.splashShow;
            PlayerSettings.SplashScreen.showUnityLogo = snapshot.splashShowUnityLogo;
            PlayerSettings.insecureHttpOption = snapshot.insecureHttpOption;
        }
    }
}
