using System;
using System.IO;
using ST.Core.Logging;
using UnityEditor;
using UnityEngine;
using WeChatWASM;

namespace ST.Core
{
    /// <summary>微信小游戏导出入口，供 Jenkins 通过 Unity batchmode 调用。</summary>
    public static partial class PlayerBuilder
    {
        /// <summary>转换产物相对 Unity 工程根目录的固定输出目录。</summary>
        const string WECHAT_OUTPUT_RELATIVE_PATH = "Builds/WeChatPkg";

        /// <summary>正式小游戏工程名。</summary>
        const string WECHAT_PROJECT_NAME = "spacetime_game_template";

        /// <summary>微信小游戏 AppID 命令行参数名。</summary>
        const string ARG_WECHAT_APP_ID = "-WECHAT_APPID";

        /// <summary>执行 WebGL 构建与微信小游戏转换，并在 batchmode 中返回进程退出码。</summary>
        public static void BuildWeChat()
        {
            int exitCode = 0;
            try
            {
                ExportWeChat();
            }
            catch (Exception exception)
            {
                exitCode = 1;
                STLogger.LogErrorF("[PlayerBuilder] 微信小游戏导出失败：{0}", exception);
            }

            bool isBatchMode = Application.isBatchMode;
            if (isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
            else if (exitCode != 0)
            {
                throw new InvalidOperationException("微信小游戏导出失败，请查看 Console。");
            }
        }

        /// <summary>配置并执行官方转换 SDK 的 WebGL 构建与小游戏导出。</summary>
        static void ExportWeChat()
        {
            string appId = GetArgumentValue(ARG_WECHAT_APP_ID);
            bool isAppIdMissing = string.IsNullOrWhiteSpace(appId);
            if (isAppIdMissing)
            {
                throw new InvalidOperationException("缺少 -WECHAT_APPID 参数。");
            }

            bool isDebugEnabled = GetArgumentBool(ARG_DEBUG, DEFAULT_DEBUG_BUILD);
            string buildVersion = GetArgumentValue(ARG_VERSION);
            string[] scenes = GetEnabledScenes();
            bool hasScenes = scenes.Length > 0;
            if (!hasScenes)
            {
                throw new InvalidOperationException("没有启用的构建场景，无法导出微信小游戏。");
            }

            WXEditorScriptObject sdkConfig = UnityUtil.GetEditorConf();
            bool isSdkConfigMissing = sdkConfig == null || sdkConfig.ProjectConf == null ||
                sdkConfig.CompileOptions == null;
            if (isSdkConfigMissing)
            {
                throw new InvalidOperationException("微信转换 SDK 配置未初始化。");
            }

            string sdkRoot = UnityUtil.GetWxSDKRootPath();
            string sdkConfigPath = Path.Combine(sdkRoot, "Editor", "MiniGameConfig.asset");
            bool isSdkConfigExists = File.Exists(sdkConfigPath);
            if (!isSdkConfigExists)
            {
                throw new FileNotFoundException("找不到微信转换 SDK 配置文件。", sdkConfigPath);
            }

            byte[] originalConfig = File.ReadAllBytes(sdkConfigPath);
            string originalProductName = PlayerSettings.productName;
            string originalBundleVersion = PlayerSettings.bundleVersion;
            bool originalSplashShow = PlayerSettings.SplashScreen.show;
            bool originalSplashShowUnityLogo = PlayerSettings.SplashScreen.showUnityLogo;
            string outputRoot = GetWeChatOutputRootPath();
            try
            {
                EnsureWebGlBuildTarget();
                bool isOutputExists = Directory.Exists(outputRoot);
                if (isOutputExists)
                {
                    Directory.Delete(outputRoot, true);
                }

                Directory.CreateDirectory(outputRoot);
                string resolvedBundleVersion = originalBundleVersion;
                bool hasBuildVersion = !string.IsNullOrWhiteSpace(buildVersion);
                if (hasBuildVersion)
                {
                    resolvedBundleVersion = buildVersion.Trim();
                }

                PlayerSettings.bundleVersion = resolvedBundleVersion;
                // 小游戏由微信启动页和游戏内 LaunchShell 承担启动展示，不显示 Unity 内置 Splash。
                PlayerSettings.SplashScreen.show = false;
                PlayerSettings.SplashScreen.showUnityLogo = false;
                ConfigureWeChatSdk(sdkConfig, outputRoot, appId.Trim(), isDebugEnabled);
                STLogger.LogInfoF(
                    "[PlayerBuilder] 微信小游戏开始导出 AppID={0}，Debug={1}，Version={2}，Output={3}",
                    appId.Trim(),
                    isDebugEnabled,
                    PlayerSettings.bundleVersion,
                    outputRoot);

                WXConvertCore.WXExportError result = WXConvertCore.DoExport(true);
                bool isExportSucceeded = result == WXConvertCore.WXExportError.SUCCEED;
                if (!isExportSucceeded)
                {
                    string errorMessage = "微信小游戏转换失败，结果：" + result;
                    throw new InvalidOperationException(errorMessage);
                }

                ValidateWeChatOutput(outputRoot);
                STLogger.LogInfoF("[PlayerBuilder] 微信小游戏导出成功：{0}", outputRoot);
            }
            finally
            {
                PlayerSettings.productName = originalProductName;
                PlayerSettings.bundleVersion = originalBundleVersion;
                PlayerSettings.SplashScreen.show = originalSplashShow;
                PlayerSettings.SplashScreen.showUnityLogo = originalSplashShowUnityLogo;
                File.WriteAllBytes(sdkConfigPath, originalConfig);
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            }
        }

        /// <summary>获取微信小游戏转换产物输出根目录的绝对路径。</summary>
        /// <returns>转换产物输出根目录绝对路径。</returns>
        static string GetWeChatOutputRootPath()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string result = Path.Combine(projectRoot, WECHAT_OUTPUT_RELATIVE_PATH);
            return result;
        }

        /// <summary>把正式项目配置写入微信转换 SDK 的内存配置对象。</summary>
        /// <param name="sdkConfig">转换 SDK 配置对象。</param>
        /// <param name="outputRoot">本次导出绝对输出根目录。</param>
        /// <param name="appId">微信小游戏 AppID。</param>
        /// <param name="isDebugEnabled">是否导出 Development 构建。</param>
        static void ConfigureWeChatSdk(
            WXEditorScriptObject sdkConfig,
            string outputRoot,
            string appId,
            bool isDebugEnabled)
        {
            WXProjectConf projectConfig = sdkConfig.ProjectConf;
            projectConfig.projectName = WECHAT_PROJECT_NAME;
            projectConfig.Appid = appId;
            projectConfig.CDN = string.Empty;
            projectConfig.StreamCDN = string.Empty;
            projectConfig.assetLoadType = 1;
            projectConfig.compressDataPackage = false;
            projectConfig.relativeDST = WECHAT_OUTPUT_RELATIVE_PATH;
            projectConfig.DST = outputRoot;
            projectConfig.MemorySize = 256;
            projectConfig.Orientation = (WXScreenOritation)1;
            projectConfig.HideAfterCallMain = true;
            projectConfig.needCheckUpdate = false;

            CompileOptions compileOptions = sdkConfig.CompileOptions;
            compileOptions.DevelopBuild = isDebugEnabled;
            compileOptions.AutoProfile = false;
            compileOptions.ScriptOnly = false;
            compileOptions.CleanBuild = true;
            // 项目使用 Linear 色彩空间，Unity 2022 WebGL 必须同时使用 WebGL2/OpenGL ES 3。
            compileOptions.Webgl2 = true;
            compileOptions.fbslim = false;
            compileOptions.DeleteStreamingAssets = true;
            compileOptions.brotliMT = false;

            EditorUtility.SetDirty(sdkConfig);
            AssetDatabase.SaveAssets();
        }

        /// <summary>将 Unity 当前活动构建目标切换到 WebGL。</summary>
        static void EnsureWebGlBuildTarget()
        {
            bool isWebGl = EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL;
            if (isWebGl)
            {
                return;
            }

            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.WebGL,
                BuildTarget.WebGL);
            if (!switched)
            {
                throw new InvalidOperationException("无法切换到 WebGL 构建目标。");
            }
        }

        /// <summary>检查转换 SDK 生成的小游戏工程必需文件。</summary>
        /// <param name="outputRoot">转换结果输出根目录。</param>
        static void ValidateWeChatOutput(string outputRoot)
        {
            string miniGameRoot = Path.Combine(outputRoot, "minigame");
            string[] requiredFiles =
            {
                Path.Combine(miniGameRoot, "game.js"),
                Path.Combine(miniGameRoot, "game.json"),
                Path.Combine(miniGameRoot, "project.config.json"),
                Path.Combine(miniGameRoot, "wx-game-kit", "config.json"),
            };

            for (int index = 0; index < requiredFiles.Length; ++index)
            {
                string filePath = requiredFiles[index];
                bool isFileExists = File.Exists(filePath);
                if (!isFileExists)
                {
                    throw new FileNotFoundException("微信小游戏导出缺少必要文件。", filePath);
                }
            }
        }
    }
}
