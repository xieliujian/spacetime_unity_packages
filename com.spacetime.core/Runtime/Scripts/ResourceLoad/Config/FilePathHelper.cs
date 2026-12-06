namespace ST.Core
{
    /// <summary>
    /// 运行时文件路径帮助类，依赖 <see cref="IResourceConfig"/> 提供应用名称。
    /// </summary>
    public class FilePathHelper
    {
        /// <summary>资源配置，提供 <see cref="IResourceConfig.appName"/> 等参数。</summary>
        readonly IResourceConfig m_Config;

        /// <summary>使用资源配置构造路径帮助类。</summary>
        /// <param name="config">非空资源配置，用于解析应用子目录名等。</param>
        public FilePathHelper(IResourceConfig config)
        {
            m_Config = config;
        }

        /// <summary>
        /// 获取 Bundle 根目录，统一返回 <see cref="FilePath.streamingAssetsPath"/>。
        /// Editor 下为工程根目录的 <c>BuildRes/</c>；
        /// Windows 独立包为 exe 上两级的 <c>BuildRes/</c>；
        /// 移动端为 <c>StreamingAssets/</c>。
        /// </summary>
        /// <returns>以 <c>/</c> 结尾的根目录路径。</returns>
        public string GetFilePath()
        {
            string rootPath = FilePath.streamingAssetsPath;
            return rootPath;
        }

        /// <summary>拼接应用资源根目录（根目录 + 小写应用名），供打包工具定位 BuildRes 应用子目录。</summary>
        /// <param name="appName">应用/游戏名称，与 <see cref="IResourceConfig.appName"/> 一致。</param>
        /// <returns>以 <c>/</c> 结尾的应用资源目录。</returns>
        public static string GetAppResPath(string appName)
        {
            string appDirName = appName.ToLower();
            string rootPath = FilePath.streamingAssetsPath;
            string appPath = string.Format(ResourceDefine.APP_RES_PATH_FORMAT, rootPath, appDirName);
            return appPath;
        }

        /// <summary>
        /// 拼接 Bundle 完整磁盘路径：<c>GetFilePath() + appName + "/" + respath</c>。
        /// </summary>
        /// <param name="respath">Bundle 在应用子目录内的相对路径（来自清单 key）。</param>
        /// <returns>可直接传入 <c>AssetBundle.LoadFromFile</c> 的完整路径。</returns>
        public string GetBundleFullPath(string respath)
        {
            string rootPath = GetFilePath();
            string appName = m_Config.appName;
            bool isAppNameEmpty = string.IsNullOrEmpty(appName);
            if (isAppNameEmpty)
            {
                string rootBundlePath = rootPath + respath;
                return rootBundlePath;
            }

            string bundlePath = string.Format(
                ResourceDefine.BUNDLE_FULL_PATH_FORMAT, rootPath, appName, respath);
            return bundlePath;
        }
    }
}
