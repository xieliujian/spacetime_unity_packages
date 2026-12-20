namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 项目接入层提供的资源热更根目录和平台依赖集合。
    /// </summary>
    public sealed class ResourceHotUpdateRuntimeEnvironment
    {
        /// <summary>外存资源正式根目录。</summary>
        public string resourceRootDirectory;

        /// <summary>下载和临时安装根目录。</summary>
        public string tempRootDirectory;

        /// <summary>资源热更文件系统适配器。</summary>
        public IResourceHotUpdateFileSystem fileSystem;

        /// <summary>资源热更磁盘空间适配器。</summary>
        public IResourceHotUpdateDiskSpace diskSpace;

        /// <summary>可选下载器；为 null 时使用 UnityWebRequest 实现。</summary>
        public IResourceHotUpdateDownloader downloader;

        /// <summary>可选时钟；为 null 时使用 Unity 实时运行时钟。</summary>
        public IResourceHotUpdateClock clock;
    }
}
