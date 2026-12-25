using System;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 把项目打包配置和安装包包内清单组装为完整资源热更运行时。
    /// </summary>
    public static class ResourceHotUpdateRuntimeFactory
    {
        /// <summary>安装包内项目热更配置文件名。</summary>
        public const string CONFIG_FILE_NAME = "hotupdate.json";

        /// <summary>安装包内实际资源清单文件名。</summary>
        public const string INTERNAL_FILE_LIST_FILE_NAME = "internal_file_list.txt";

        /// <summary>下载与解压临时目录名，位于项目临时根目录下。</summary>
        public const string TEMP_DIRECTORY_NAME = "ResourceHotUpdate";

        /// <summary>运行配置 JSON 允许的最大字节数。</summary>
        const int k_MaxConfigBytes = 64 * 1024;

        /// <summary>Unity JsonUtility 映射的项目热更配置。</summary>
        [Serializable]
        class LaunchConfig
        {
            /// <summary>是否启用资源热更。</summary>
            public bool enabled;

            /// <summary>项目注入的 VersionEntry 完整入口地址。</summary>
            public string entryUrl = string.Empty;

            /// <summary>按优先级排列的入口列表；为空时兼容旧的单入口配置。</summary>
            public string[] entryUrls = new string[0];

            /// <summary>单个入口候选的探测超时秒数。</summary>
            public int entryProbeTimeoutSeconds = 2;

            /// <summary>安装包实际资源基线版本。</summary>
            public int packageVersion;

            /// <summary>仅 Debug 测试可开启的空逻辑基线模式。</summary>
            public bool allowEmptyBaselineForDebug;

            /// <summary>单次请求超时秒数。</summary>
            public int requestTimeoutSeconds = 15;

            /// <summary>单文件解压后内容上限。</summary>
            public long maxExtractedFileBytes = 8L * 1024L * 1024L * 1024L;

            /// <summary>单文件自动重试次数。</summary>
            public int fileRetryCount = 2;

            /// <summary>自动重试等待秒数。</summary>
            public double retryDelaySeconds = 1d;

            /// <summary>并发下载文件数量。</summary>
            public int maxConcurrentDownloads = 4;

            /// <summary>是否预热变体集合；默认关闭，仅显式配置时启用。</summary>
            public bool enableShaderVariantCollectionWarmup;
        }

        /// <summary>
        /// 按平台启用条件和项目配置创建提供器；内容错误会记录日志并转换成节点失败。
        /// </summary>
        /// <param name="isPlatformEnabled">编译平台和构建策略是否允许热更。</param>
        /// <param name="configBytes">打包时注入的 UTF-8 JSON 配置。</param>
        /// <param name="internalFileListBytes">包内实际资源清单字节。</param>
        /// <param name="environment">根目录和平台适配器。</param>
        /// <param name="allowEmptyInternalFileList">是否允许包内清单为零字节；仅微信等完全远程加载资源的平台显式开启。</param>
        /// <returns>供 LaunchModule 使用的资源热更提供器。</returns>
        public static ResourceHotUpdateRuntimeProvider Create(
            bool isPlatformEnabled,
            byte[] configBytes,
            byte[] internalFileListBytes,
            ResourceHotUpdateRuntimeEnvironment environment,
            bool allowEmptyInternalFileList = false)
        {
            bool hasInternalResourceBaseline = !allowEmptyInternalFileList;
            bool isDisabledPlatform = !isPlatformEnabled;
            if (isDisabledPlatform)
            {
                ResourceHotUpdateRuntimeProvider disabledProvider =
                    CreateDisabledProvider(hasInternalResourceBaseline);
                return disabledProvider;
            }

            bool parsedConfig = TryParseConfig(configBytes, out LaunchConfig config, out string configError);
            if (!parsedConfig)
            {
                ResourceHotUpdateRuntimeProvider decodeFailure =
                    CreateFailureProvider(configError, hasInternalResourceBaseline);
                return decodeFailure;
            }

            bool isConfigDisabled = !config.enabled;
            if (isConfigDisabled)
            {
                ResourceHotUpdateRuntimeProvider disabledProvider =
                    CreateDisabledProvider(hasInternalResourceBaseline);
                return disabledProvider;
            }

            bool isEmptyBaselineTest = config.allowEmptyBaselineForDebug;
            bool isDebugTestAllowed = !isEmptyBaselineTest || Debug.isDebugBuild;
            if (!isDebugTestAllowed)
            {
                ResourceHotUpdateRuntimeProvider debugFailure =
                    CreateFailureProvider("空逻辑基线仅允许在 Debug 包中启用", hasInternalResourceBaseline);
                return debugFailure;
            }

            bool hasValidPackageVersion = isEmptyBaselineTest
                ? config.packageVersion == 0
                : config.packageVersion > 0;
            if (!hasValidPackageVersion)
            {
                string versionError = isEmptyBaselineTest
                    ? "空逻辑基线测试启用时 packageVersion 必须为 0"
                    : "资源热更启用时 packageVersion 必须大于 0";
                ResourceHotUpdateRuntimeProvider versionFailure =
                    CreateFailureProvider(versionError, hasInternalResourceBaseline);
                return versionFailure;
            }

            bool parsedManifest = TryParseInternalManifest(
                internalFileListBytes,
                isEmptyBaselineTest,
                allowEmptyInternalFileList,
                out ResourceFileList internalFiles,
                out string manifestError);
            if (!parsedManifest)
            {
                ResourceHotUpdateRuntimeProvider manifestFailure =
                    CreateFailureProvider(manifestError, hasInternalResourceBaseline);
                return manifestFailure;
            }

            bool createdOptions = TryCreateOptions(
                config,
                environment,
                out ResourceHotUpdateOptions options,
                out string optionsError);
            if (!createdOptions)
            {
                ResourceHotUpdateRuntimeProvider optionsFailure =
                    CreateFailureProvider(optionsError, hasInternalResourceBaseline);
                return optionsFailure;
            }

            IResourceHotUpdateDownloader downloader = environment.downloader;
            if (downloader == null)
            {
                downloader = new UnityWebRequestResourceHotUpdateDownloader(
                    config.requestTimeoutSeconds,
                    config.entryProbeTimeoutSeconds);
            }

            IResourceHotUpdateClock clock = environment.clock;
            if (clock == null)
            {
                clock = new UnityResourceHotUpdateClock();
            }

            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                options,
                internalFiles,
                environment.fileSystem,
                downloader,
                clock,
                environment.diskSpace);
            ResourceHotUpdateRuntimeProvider provider = new ResourceHotUpdateRuntimeProvider(
                true,
                orchestrator,
                hasInternalResourceBaseline,
                string.Empty);
            return provider;
        }

        /// <summary>严格解码并映射项目注入的热更 JSON 配置。</summary>
        /// <param name="configBytes">UTF-8 JSON 字节。</param>
        /// <param name="config">成功时返回带默认值的配置。</param>
        /// <param name="error">失败时返回明确说明。</param>
        /// <returns>配置解析成功时返回 true。</returns>
        static bool TryParseConfig(byte[] configBytes, out LaunchConfig config, out string error)
        {
            config = null;
            error = string.Empty;
            bool decoded = ResourceProtocolEncoding.TryDecodeUtf8(
                configBytes,
                k_MaxConfigBytes,
                "资源热更配置",
                out string configJson,
                out ResourceHotUpdateError decodeError);
            if (!decoded)
            {
                error = "解析资源热更配置失败：" + decodeError.message;
                return false;
            }

            LaunchConfig parsedConfig = new LaunchConfig();
            try
            {
                JsonUtility.FromJsonOverwrite(configJson, parsedConfig);
            }
            catch (Exception exception)
            {
                error = "解析资源热更配置异常：" + exception.Message;
                return false;
            }

            config = parsedConfig;
            return true;
        }

        /// <summary>解析并校验安装包内实际资源清单。</summary>
        /// <param name="internalFileListBytes">包内清单字节。</param>
        /// <param name="allowEmptyBaselineForDebug">是否允许 Debug 空逻辑基线。</param>
        /// <param name="allowEmptyInternalFileList">是否允许平台以零字节清单声明没有内置资源。</param>
        /// <param name="internalFiles">成功时返回包内资源集合。</param>
        /// <param name="error">失败时返回明确说明。</param>
        /// <returns>包内清单存在且合法时返回 true。</returns>
        static bool TryParseInternalManifest(
            byte[] internalFileListBytes,
            bool allowEmptyBaselineForDebug,
            bool allowEmptyInternalFileList,
            out ResourceFileList internalFiles,
            out string error)
        {
            internalFiles = null;
            error = string.Empty;
            bool hasInternalManifest = internalFileListBytes != null && internalFileListBytes.Length > 0;
            if (!hasInternalManifest && (allowEmptyBaselineForDebug || allowEmptyInternalFileList))
            {
                internalFiles = new ResourceFileList();
                return true;
            }

            if (!hasInternalManifest)
            {
                error = "缺少包内清单 " + INTERNAL_FILE_LIST_FILE_NAME;
                return false;
            }

            bool parsed = ResourceHotUpdateProtocol.TryParseInternalFileList(
                internalFileListBytes,
                out internalFiles,
                out ResourceHotUpdateError manifestError);
            if (!parsed)
            {
                error = "解析包内清单失败：" + manifestError.message;
            }

            return parsed;
        }

        /// <summary>把项目配置和环境依赖转换成 Core 运行参数。</summary>
        /// <param name="config">已解析配置。</param>
        /// <param name="environment">项目和平台依赖。</param>
        /// <param name="options">成功时返回运行参数。</param>
        /// <param name="error">失败时返回明确说明。</param>
        /// <returns>运行参数合法时返回 true。</returns>
        static bool TryCreateOptions(
            LaunchConfig config,
            ResourceHotUpdateRuntimeEnvironment environment,
            out ResourceHotUpdateOptions options,
            out string error)
        {
            options = null;
            error = string.Empty;
            bool hasRequiredEnvironment = environment != null &&
                !string.IsNullOrWhiteSpace(environment.resourceRootDirectory) &&
                !string.IsNullOrWhiteSpace(environment.tempRootDirectory) &&
                environment.fileSystem != null && environment.diskSpace != null;
            if (!hasRequiredEnvironment)
            {
                error = "资源热更目录、文件系统或磁盘空间适配器配置不完整";
                return false;
            }

            try
            {
                string primaryEntryUrl = config.entryUrl;
                string[] fallbackEntryUrls = null;
                bool hasEntryUrlList = config.entryUrls != null && config.entryUrls.Length > 0;
                if (hasEntryUrlList)
                {
                    primaryEntryUrl = config.entryUrls[0];
                    int fallbackCount = config.entryUrls.Length - 1;
                    fallbackEntryUrls = new string[fallbackCount];
                    for (int index = 0; index < fallbackCount; index++)
                    {
                        fallbackEntryUrls[index] = config.entryUrls[index + 1];
                    }
                }

                options = new ResourceHotUpdateOptions(
                    primaryEntryUrl,
                    environment.resourceRootDirectory,
                    environment.tempRootDirectory,
                    config.requestTimeoutSeconds,
                    config.maxExtractedFileBytes,
                    config.packageVersion,
                    config.fileRetryCount,
                    config.retryDelaySeconds,
                    config.maxConcurrentDownloads,
                    config.enableShaderVariantCollectionWarmup,
                    fallbackEntryUrls,
                    config.entryProbeTimeoutSeconds);
            }
            catch (Exception exception)
            {
                error = "资源热更配置参数非法：" + exception.Message;
                return false;
            }

            return true;
        }

        /// <summary>创建平台或配置明确禁用时的提供器。</summary>
        /// <returns>禁用状态提供器。</returns>
        /// <param name="hasInternalResourceBaseline">安装包内是否带有可立即读取的资源基线。</param>
        static ResourceHotUpdateRuntimeProvider CreateDisabledProvider(bool hasInternalResourceBaseline)
        {
            ResourceHotUpdateRuntimeProvider provider = new ResourceHotUpdateRuntimeProvider(
                false,
                null,
                hasInternalResourceBaseline,
                string.Empty);
            return provider;
        }

        /// <summary>记录组装错误并返回启用但缺少编排器的提供器。</summary>
        /// <param name="message">明确错误说明。</param>
        /// <param name="hasInternalResourceBaseline">安装包内是否带有可立即读取的资源基线。</param>
        /// <returns>会让 Update 节点失败的提供器。</returns>
        static ResourceHotUpdateRuntimeProvider CreateFailureProvider(
            string message,
            bool hasInternalResourceBaseline)
        {
            STLogger.LogErrorF("[ResourceHotUpdate] {0}", message);
            ResourceHotUpdateRuntimeProvider provider = new ResourceHotUpdateRuntimeProvider(
                true,
                null,
                hasInternalResourceBaseline,
                message);
            return provider;
        }
    }
}
