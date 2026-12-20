using ST.Core;

namespace ST.Core.Tests
{
    /// <summary>
    /// 路径解析测试使用的资源配置。
    /// </summary>
    public sealed class FakeResourceConfig : IResourceConfig
    {
        /// <summary>应用名，可为空。</summary>
        public string appName { get; }

        /// <summary>测试使用的 AssetBundle 数据库文件名。</summary>
        readonly string m_AssetBundleDBFile;

        /// <summary>AssetBundle 输出目录名。</summary>
        public string assetDir
        {
            get { return "BuildRes"; }
        }

        /// <summary>Bundle 后缀。</summary>
        public string bundleSuffix
        {
            get { return string.Empty; }
        }

        /// <summary>编辑器资源路径前缀。</summary>
        public string editorPathPrefix
        {
            get { return "Assets/"; }
        }

        /// <summary>AssetBundle 数据库文件名。</summary>
        public string assetBundleDBFile
        {
            get { return m_AssetBundleDBFile; }
        }

        /// <summary>创建指定应用名的测试资源配置。</summary>
        /// <param name="appName">应用子目录名，可为空。</param>
        public FakeResourceConfig(string appName, string assetBundleDBFile = "assetbundledb.txt")
        {
            this.appName = appName;
            bool hasDatabaseFile = !string.IsNullOrEmpty(assetBundleDBFile);
            m_AssetBundleDBFile = hasDatabaseFile ? assetBundleDBFile : "assetbundledb.txt";
        }
    }
}
