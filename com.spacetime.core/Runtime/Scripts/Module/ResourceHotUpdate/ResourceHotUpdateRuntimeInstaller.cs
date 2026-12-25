using ST.Core.Launch;
using ST.Core.Logging;
using ST.Core.Native;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 移动端资源热更运行时的启动组装器，负责平台环境、包内配置读取与提供器注入。
    /// </summary>
    public static class ResourceHotUpdateRuntimeInstaller
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        /// <summary>微信小游戏热更配置在 Resources 内的逻辑路径，不含扩展名。</summary>
        const string WECHAT_CONFIG_RESOURCE_PATH = "Internal/Launch/HotUpdate/hotupdate";

        /// <summary>微信小游戏包内资源清单在 Resources 内的逻辑路径，不含扩展名。</summary>
        const string WECHAT_INTERNAL_LIST_RESOURCE_PATH = "Internal/Launch/HotUpdate/internal_file_list";
#endif

        /// <summary>为 Android、iOS 非 Editor 启动创建并注入资源热更提供器。</summary>
        /// <param name="launchModule">即将初始化的启动模块。</param>
        public static void InstallMobile(LaunchModule launchModule)
        {
            bool isMobileEnabled = IsMobileRuntimeEnabled();
            bool hasLaunchModule = launchModule != null;
            bool canInstall = isMobileEnabled && hasLaunchModule;
            if (!canInstall)
            {
                bool isMissingLaunchModule = isMobileEnabled && !hasLaunchModule;
                if (isMissingLaunchModule)
                {
                    STLogger.LogError("ResourceHotUpdateRuntimeInstaller 收到空的 LaunchModule，跳过资源热更配置。");
                }

                return;
            }

            IResourceHotUpdateDiskSpace diskSpace;
            ConfigurePlatformEnvironment(out diskSpace);
            byte[] configBytes = FileMgr.ReadSyncInternal(ResourceHotUpdateRuntimeFactory.CONFIG_FILE_NAME);
            byte[] internalFileListBytes = FileMgr.ReadSyncInternal(
                ResourceHotUpdateRuntimeFactory.INTERNAL_FILE_LIST_FILE_NAME);
            ResourceHotUpdateRuntimeEnvironment environment = new ResourceHotUpdateRuntimeEnvironment();
            environment.resourceRootDirectory = FilePath.persistentDataPath4Res;
            environment.tempRootDirectory = FilePath.persistentDataPath4Temp +
                ResourceHotUpdateRuntimeFactory.TEMP_DIRECTORY_NAME + "/";
            environment.fileSystem = new SystemResourceHotUpdateFileSystem();
            environment.diskSpace = diskSpace;

            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                true,
                configBytes,
                internalFileListBytes,
                environment);
            launchModule.SetResourceHotUpdateRuntimeProvider(provider);
            STLogger.LogInfoF(
                "[ResourceHotUpdate] 移动端提供器组装完成 Enabled={0}，Error={1}",
                provider.isEnabled,
                provider.error);
        }

        /// <summary>为微信小游戏 WebGL 非 Editor 启动创建并注入资源热更提供器。</summary>
        /// <param name="launchModule">即将初始化的启动模块。</param>
        public static void InstallWeChat(LaunchModule launchModule)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            bool isWeChatEnabled = WeChatNative.isSupported;
            bool hasLaunchModule = launchModule != null;
            double detectRuntimeMs = UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d;
            STLogger.LogInfoF("[ResourceHotUpdate] 微信环境检测 Supported={0}，LaunchModule={1}，Unity运行={2:F0}ms",
                isWeChatEnabled, hasLaunchModule, detectRuntimeMs);
            bool canInstall = isWeChatEnabled && hasLaunchModule;
            if (canInstall)
            {
                WeChatPlatformFileProvider platformProvider = new WeChatPlatformFileProvider();
                FilePath.SetPlatformProvider(platformProvider);

                IResourceHotUpdateDiskSpace diskSpace = new WeChatResourceHotUpdateDiskSpace();
                byte[] configBytes = ReadWeChatResourceBytes(WECHAT_CONFIG_RESOURCE_PATH);
                byte[] internalFileListBytes = ReadWeChatResourceBytes(WECHAT_INTERNAL_LIST_RESOURCE_PATH);
                int configLength = configBytes != null ? configBytes.Length : -1;
                int internalListLength = internalFileListBytes != null ? internalFileListBytes.Length : -1;
                STLogger.LogInfoF(
                    "[ResourceHotUpdate] 微信启动配置读取 ConfigBytes={0}，InternalListBytes={1}，Unity运行={2:F0}ms",
                    configLength, internalListLength, UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d);
                ResourceHotUpdateRuntimeEnvironment environment = new ResourceHotUpdateRuntimeEnvironment();
                environment.resourceRootDirectory = FilePath.persistentDataPath4Res;
                environment.tempRootDirectory = FilePath.persistentDataPath4Temp +
                    ResourceHotUpdateRuntimeFactory.TEMP_DIRECTORY_NAME + "/";
                environment.fileSystem = new WeChatResourceHotUpdateFileSystem();
                environment.diskSpace = diskSpace;
                environment.downloader = new WeChatResourceHotUpdateDownloader();

                ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                    true,
                    configBytes,
                    internalFileListBytes,
                    environment,
                    true);
                launchModule.SetResourceHotUpdateRuntimeProvider(provider);
                STLogger.LogInfoF(
                    "[ResourceHotUpdate] 微信小游戏提供器组装完成 Enabled={0}，Error={1}，Unity运行={2:F0}ms",
                    provider.isEnabled,
                    provider.error,
                    UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d);
                return;
            }

            if (isWeChatEnabled && !hasLaunchModule)
            {
                STLogger.LogError("ResourceHotUpdateRuntimeInstaller 收到空的 LaunchModule，跳过微信资源热更配置。");
            }
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        /// <summary>从包内 Resources 读取微信启动阶段生成的热更 JSON 或空清单。</summary>
        /// <param name="resourcePath">Resources 下的逻辑路径，不含扩展名。</param>
        /// <returns>TextAsset 原始字节；资源不存在时返回 null。</returns>
        static byte[] ReadWeChatResourceBytes(string resourcePath)
        {
            UnityEngine.TextAsset asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>(resourcePath);
            if (asset == null)
            {
                return null;
            }

            byte[] bytes = asset.bytes;
            return bytes;
        }
#endif

        /// <summary>判断当前编译产物是否为允许启用资源热更的移动端真机环境。</summary>
        /// <returns>Android、iOS 非 Editor 构建返回 true。</returns>
        static bool IsMobileRuntimeEnabled()
        {
            bool result = false;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            result = true;
#endif
            return result;
        }

        /// <summary>按目标平台设置包内文件读取提供器并创建磁盘空间适配器。</summary>
        /// <param name="diskSpace">成功时返回移动端磁盘空间适配器。</param>
        static void ConfigurePlatformEnvironment(out IResourceHotUpdateDiskSpace diskSpace)
        {
            IResourceHotUpdateDiskSpace result = null;
#if UNITY_ANDROID
            AndroidPlatformFileProvider fileProvider = new AndroidPlatformFileProvider();
            FilePath.SetPlatformProvider(fileProvider);
            result = new AndroidResourceHotUpdateDiskSpace();
#elif UNITY_IOS
            result = new IOSResourceHotUpdateDiskSpace();
#endif
            diskSpace = result;
        }
    }
}
