using System;
using System.Collections.Generic;
using System.IO;
using ST.Core.Logging;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ST.Core
{
    /// <summary>Windows 独立包构建入口，供 Jenkins 通过 -executeMethod 调用。</summary>
    public static class PlayerBuilder
    {
        /// <summary>输出路径参数名。</summary>
        const string ARG_OUTPUT = "-BUILD_OUTPUT";

        /// <summary>玩家包必须启用的 UI AssetBundle 宏。</summary>
        const string DEFINE_UI_ASSETBUNDLE = "UI_ASSETBUNDLE";

        /// <summary>默认输出路径，相对于工程根目录。</summary>
        const string DEFAULT_OUTPUT = "Build/Windows/game.exe";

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

            BuildPlayerOptions options = new BuildPlayerOptions();
            options.scenes = scenes;
            options.locationPathName = absoluteOutputPath;
            options.target = BuildTarget.StandaloneWindows64;
            options.targetGroup = BuildTargetGroup.Standalone;
            options.options = BuildOptions.None;
            options.extraScriptingDefines = new[] { DEFINE_UI_ASSETBUNDLE };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            bool isSucceeded = summary.result == BuildResult.Succeeded;
            if (isSucceeded)
            {
                STLogger.LogInfoF("[PlayerBuilder] Windows 打包成功：{0}，大小 {1} 字节",
                    absoluteOutputPath, summary.totalSize);
                return;
            }

            STLogger.LogErrorF("[PlayerBuilder] Windows 打包失败：{0}，结果 {1}",
                absoluteOutputPath, summary.result);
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