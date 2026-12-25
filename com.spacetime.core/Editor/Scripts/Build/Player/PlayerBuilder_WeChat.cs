using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using ST.Core.Launch;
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

        /// <summary>微信原生启动页结束后用于遮挡引擎加载阶段的纯白过渡图相对路径。</summary>
        const string WECHAT_LOADING_BACKGROUND_IMAGE_PATH = "wx-game-kit/images/splash_white.png";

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
            string originalWebGlDefines = PlayerSettings.GetScriptingDefineSymbolsForGroup(
                BuildTargetGroup.WebGL);
            string[] webGlDefines = MergeDefines(originalWebGlDefines);
            string webGlDefineText = string.Join(";", webGlDefines);
            string outputRoot = GetWeChatOutputRootPath();
            try
            {
                // 转换 SDK 内部使用不接收 extraScriptingDefines 的 BuildPlayer 重载，
                // 导出期间临时补上运行时必需宏，完成后在 finally 中恢复工程原设置。
                PlayerSettings.SetScriptingDefineSymbolsForGroup(
                    BuildTargetGroup.WebGL,
                    webGlDefineText);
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
                // 小游戏由自定义启动封面和游戏内闪屏/LaunchShell 承担启动展示，不显示 Unity 内置 Splash。
                PlayerSettings.SplashScreen.show = false;
                PlayerSettings.SplashScreen.showUnityLogo = false;
                ConfigureWeChatSdk(sdkConfig, outputRoot, appId.Trim(), isDebugEnabled);
                STLogger.LogInfoF(
                    "[PlayerBuilder] 微信小游戏开始导出 AppID={0}，Debug={1}，Version={2}，Output={3}，UnitySplash={4}，Defines={5}",
                    appId.Trim(),
                    isDebugEnabled,
                    PlayerSettings.bundleVersion,
                    outputRoot,
                    PlayerSettings.SplashScreen.show,
                    webGlDefineText);

                WXConvertCore.WXExportError result = WXConvertCore.DoExport(true);
                bool isExportSucceeded = result == WXConvertCore.WXExportError.SUCCEED;
                if (!isExportSucceeded)
                {
                    string errorMessage = "微信小游戏转换失败，结果：" + result;
                    throw new InvalidOperationException(errorMessage);
                }

                CopyWeChatSplashImages(outputRoot);
                ConfigureWeChatLoadingPage(outputRoot);
                ValidateWeChatOutput(outputRoot);
                STLogger.LogInfoF("[PlayerBuilder] 微信小游戏导出成功：{0}", outputRoot);
            }
            finally
            {
                PlayerSettings.SetScriptingDefineSymbolsForGroup(
                    BuildTargetGroup.WebGL,
                    originalWebGlDefines);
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

        /// <summary>把两张闪屏源图写入微信小游戏包内图片目录供 SplashPanel 同步读取，并生成 SDK 过渡用的纯白图。</summary>
        /// <param name="outputRoot">微信小游戏转换输出根目录。</param>
        static void CopyWeChatSplashImages(string outputRoot)
        {
            string sourceDir = ResolveSplashSourceDir();
            bool isSourceMissing = string.IsNullOrEmpty(sourceDir);
            if (isSourceMissing)
            {
                throw new DirectoryNotFoundException("找不到闪屏源图目录，无法写入微信小游戏包。");
            }

            string targetDir = Path.Combine(outputRoot, "minigame", "wx-game-kit", "images");
            Directory.CreateDirectory(targetDir);
            string[] textureFiles = SplashDefine.s_TextureFiles;
            for (int i = 0; i < textureFiles.Length; ++i)
            {
                string fileName = textureFiles[i];
                string sourceFile = Path.Combine(sourceDir, fileName);
                bool isSourceExists = File.Exists(sourceFile);
                if (!isSourceExists)
                {
                    throw new FileNotFoundException("找不到闪屏源图，无法写入微信小游戏包。", sourceFile);
                }

                string targetFile = Path.Combine(targetDir, fileName);
                File.Copy(sourceFile, targetFile, true);
            }

            WriteWhiteTransitionImage(Path.Combine(targetDir, "splash_white.png"));

            STLogger.LogInfoF(
                "[PlayerBuilder] 微信小游戏包已写入闪屏贴图：{0} 张，并生成纯白过渡图",
                textureFiles.Length);
        }

        /// <summary>生成纯白 PNG，用于微信原生启动页与 Unity 首帧闪屏之间的无黑屏过渡。</summary>
        /// <param name="targetFile">输出的 PNG 绝对路径。</param>
        static void WriteWhiteTransitionImage(string targetFile)
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color32 white = new Color32(255, 255, 255, 255);
            texture.SetPixels32(new Color32[] { white, white, white, white });
            texture.Apply();
            byte[] pngBytes = ImageConversion.EncodeToPNG(texture);
            UnityEngine.Object.DestroyImmediate(texture);
            File.WriteAllBytes(targetFile, pngBytes);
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

        /// <summary>
        /// 把微信转换 SDK 注入的默认启动封面改为纯白过渡，
        /// 隐藏 Unity Logo、进度条与“编译中”文字，避免引擎加载阶段黑屏或出现 Unity 默认界面。
        /// 保留 loadingPage 启用状态，确保插件内部资源初始化完整。
        /// </summary>
        /// <param name="outputRoot">微信小游戏转换输出根目录。</param>
        static void ConfigureWeChatLoadingPage(string outputRoot)
        {
            string configPath = Path.Combine(outputRoot, "minigame", "wx-game-kit", "config.json");
            bool isConfigExists = File.Exists(configPath);
            if (!isConfigExists)
            {
                throw new FileNotFoundException("找不到微信小游戏运行配置，无法隐藏默认启动封面。", configPath);
            }

            string configText = File.ReadAllText(configPath, Encoding.UTF8);
            const string loadingPageKey = "\"loadingPage\"";
            int loadingPageIndex = configText.IndexOf(loadingPageKey, StringComparison.Ordinal);
            bool isLoadingPageFound = loadingPageIndex >= 0;
            if (!isLoadingPageFound)
            {
                throw new InvalidOperationException("微信小游戏运行配置缺少 loadingPage 节点。");
            }

            string prefix = configText.Substring(0, loadingPageIndex);
            string loadingPage = configText.Substring(loadingPageIndex);
            string expectedBackground = "\"backgroundImage\": \"" + WECHAT_LOADING_BACKGROUND_IMAGE_PATH + "\"";
            bool hasExpectedBackground = loadingPage.IndexOf(expectedBackground, StringComparison.Ordinal) >= 0;
            if (!hasExpectedBackground)
            {
                loadingPage = ReplaceWeChatConfigField(loadingPage,
                    "(\"backgroundImage\"\\s*:\\s*)\"[^\"]*\"",
                    "$1\"" + WECHAT_LOADING_BACKGROUND_IMAGE_PATH + "\"",
                    "materialConfig.backgroundImage");
            }

            loadingPage = ReplaceWeChatConfigField(loadingPage,
                "(\"firstStartText\"\\s*:\\s*)\"[^\"]*\"", "$1\"\"", "firstStartText");
            loadingPage = ReplaceWeChatConfigField(loadingPage,
                "(\"downloadingText\"\\s*:\\s*)\\[[^\\]]*\\]", "$1[]", "downloadingText");
            loadingPage = ReplaceWeChatConfigField(loadingPage,
                "(\"compilingText\"\\s*:\\s*)\"[^\"]*\"", "$1\"\"", "compilingText");
            loadingPage = ReplaceWeChatConfigField(loadingPage,
                "(\"initText\"\\s*:\\s*)\"[^\"]*\"", "$1\"\"", "initText");
            loadingPage = ReplaceWeChatConfigField(loadingPage,
                "(\"completeText\"\\s*:\\s*)\"[^\"]*\"", "$1\"\"", "completeText");
            loadingPage = ReplaceWeChatConfigField(loadingPage,
                "(\"barConfig\"\\s*:\\s*\\{[\\s\\S]*?\"backgroundColor\"\\s*:\\s*)\"[^\"]*\"",
                "$1\"#00000000\"", "barConfig.style.backgroundColor");
            loadingPage = ReplaceWeChatConfigField(loadingPage,
                "(\"iconConfig\"\\s*:\\s*\\{\\s*\"visible\"\\s*:\\s*)true",
                "$1false", "iconConfig.visible");

            File.WriteAllText(configPath, prefix + loadingPage, new UTF8Encoding(false));
            STLogger.LogInfo(
                "[PlayerBuilder] 微信默认启动封面已改为纯白过渡，并隐藏 Unity Logo、文字与进度条");
        }

        /// <summary>按固定正则替换微信运行配置字段，未匹配时直接让构建失败。</summary>
        static string ReplaceWeChatConfigField(string source, string pattern, string replacement, string fieldName)
        {
            Regex fieldPattern = new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.Singleline);
            string updated = fieldPattern.Replace(source, replacement, 1);
            bool isReplaced = !string.Equals(updated, source, StringComparison.Ordinal);
            if (!isReplaced)
            {
                throw new InvalidOperationException("微信小游戏运行配置未匹配到字段：" + fieldName);
            }

            return updated;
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
