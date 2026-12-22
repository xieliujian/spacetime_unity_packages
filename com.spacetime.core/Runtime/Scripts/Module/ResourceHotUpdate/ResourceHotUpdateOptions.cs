using System;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 项目接入层注入的资源热更配置；入口地址来自构建配置，不在 Core 内写死内网 IP。
    /// </summary>
    public sealed class ResourceHotUpdateOptions
    {
        /// <summary>项目打包配置提供的 VersionEntry 完整入口地址。</summary>
        public string entryUrl { get; }

        /// <summary>按优先级排列的全部入口地址；最后一个通常为公网 COS 兜底入口。</summary>
        public string[] entryUrls { get; }

        /// <summary>单个入口候选的探测超时秒数。</summary>
        public int entryProbeTimeoutSeconds { get; }

        /// <summary>外存资源正式根目录，对应 FilePath.persistentDataPath4Res。</summary>
        public string resourceRootDirectory { get; }

        /// <summary>下载和临时处理根目录，对应 FilePath.persistentDataPath4Temp 下的专用子目录。</summary>
        public string tempRootDirectory { get; }

        /// <summary>单次 UnityWebRequest 请求超时秒数。</summary>
        public int requestTimeoutSeconds { get; }

        /// <summary>压缩资源允许解压出的最大原始文件字节数。</summary>
        public long maxExtractedFileBytes { get; }

        /// <summary>安装包携带或项目层注入的当前资源基线版本。</summary>
        public int packageVersion { get; }

        /// <summary>单文件首次失败后允许自动重试的次数。</summary>
        public int fileRetryCount { get; }

        /// <summary>自动重试前的等待秒数。</summary>
        public double retryDelaySeconds { get; }

        /// <summary>允许同时进行临时文件传输的最大资源文件数。</summary>
        public int maxConcurrentDownloads { get; }

        /// <summary>是否预热 ShaderBundle 中的 ShaderVariantCollection；默认关闭。</summary>
        public bool enableShaderVariantCollectionWarmup { get; }

        /// <summary>
        /// 创建经过基本格式校验的运行时配置。
        /// </summary>
        /// <param name="entryUrl">项目配置提供的完整 entry.json 地址。</param>
        /// <param name="resourceRootDirectory">外存资源根目录。</param>
        /// <param name="tempRootDirectory">下载与解压临时目录。</param>
        /// <param name="requestTimeoutSeconds">请求超时秒数，默认 15 秒。</param>
        /// <param name="maxExtractedFileBytes">单文件解压上限，默认 8 GiB。</param>
        /// <param name="packageVersion">当前资源基线版本，默认 0。</param>
        /// <param name="fileRetryCount">单文件自动重试次数，默认 2 次。</param>
        /// <param name="retryDelaySeconds">自动重试等待秒数，默认 1 秒。</param>
        /// <param name="maxConcurrentDownloads">最大并发下载文件数，默认 4。</param>
        /// <param name="enableShaderVariantCollectionWarmup">是否预热变体集合，默认 false。</param>
        /// <param name="fallbackEntryUrls">主入口失败后依次尝试的备用入口，可为空。</param>
        /// <param name="entryProbeTimeoutSeconds">单个入口候选探测超时秒数，默认 2 秒。</param>
        public ResourceHotUpdateOptions(
            string entryUrl,
            string resourceRootDirectory,
            string tempRootDirectory,
            int requestTimeoutSeconds = 15,
            long maxExtractedFileBytes = 8L * 1024L * 1024L * 1024L,
            int packageVersion = 0,
            int fileRetryCount = 2,
            double retryDelaySeconds = 1d,
            int maxConcurrentDownloads = 4,
            bool enableShaderVariantCollectionWarmup = false,
            string[] fallbackEntryUrls = null,
            int entryProbeTimeoutSeconds = 2)
        {
            ValidateEntryUrl(entryUrl);
            int fallbackCount = fallbackEntryUrls == null ? 0 : fallbackEntryUrls.Length;
            string[] resolvedEntryUrls = new string[fallbackCount + 1];
            resolvedEntryUrls[0] = entryUrl;
            for (int index = 0; index < fallbackCount; index++)
            {
                string fallbackEntryUrl = fallbackEntryUrls[index];
                ValidateEntryUrl(fallbackEntryUrl);
                resolvedEntryUrls[index + 1] = fallbackEntryUrl;
            }

            if (entryProbeTimeoutSeconds <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(entryProbeTimeoutSeconds),
                    "入口探测超时必须大于 0");
            }

            if (string.IsNullOrWhiteSpace(resourceRootDirectory))
            {
                throw new ArgumentException("resourceRootDirectory 不能为空", nameof(resourceRootDirectory));
            }

            if (string.IsNullOrWhiteSpace(tempRootDirectory))
            {
                throw new ArgumentException("tempRootDirectory 不能为空", nameof(tempRootDirectory));
            }

            if (requestTimeoutSeconds <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(requestTimeoutSeconds), "请求超时必须大于 0");
            }

            if (maxExtractedFileBytes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExtractedFileBytes), "解压上限必须大于 0");
            }

            if (packageVersion < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(packageVersion), "资源基线版本不得小于 0");
            }

            if (fileRetryCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fileRetryCount), "自动重试次数不得小于 0");
            }

            bool retryDelayInvalid = retryDelaySeconds < 0 || double.IsNaN(retryDelaySeconds) ||
                double.IsInfinity(retryDelaySeconds);
            if (retryDelayInvalid)
            {
                throw new ArgumentOutOfRangeException(nameof(retryDelaySeconds), "重试等待秒数必须为有限非负数");
            }

            if (maxConcurrentDownloads <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxConcurrentDownloads), "并发下载数必须大于 0");
            }

            this.entryUrl = entryUrl;
            this.entryUrls = resolvedEntryUrls;
            this.entryProbeTimeoutSeconds = entryProbeTimeoutSeconds;
            this.resourceRootDirectory = resourceRootDirectory;
            this.tempRootDirectory = tempRootDirectory;
            this.requestTimeoutSeconds = requestTimeoutSeconds;
            this.maxExtractedFileBytes = maxExtractedFileBytes;
            this.packageVersion = packageVersion;
            this.fileRetryCount = fileRetryCount;
            this.retryDelaySeconds = retryDelaySeconds;
            this.maxConcurrentDownloads = maxConcurrentDownloads;
            this.enableShaderVariantCollectionWarmup = enableShaderVariantCollectionWarmup;
        }

        /// <summary>
        /// 校验入口地址为不含凭据和片段的绝对 HTTP 或 HTTPS URL。
        /// </summary>
        /// <param name="entryUrl">待校验入口地址。</param>
        static void ValidateEntryUrl(string entryUrl)
        {
            bool hasText = !string.IsNullOrWhiteSpace(entryUrl);
            Uri uri = null;
            bool parsed = hasText && Uri.TryCreate(entryUrl, UriKind.Absolute, out uri);
            if (!parsed)
            {
                throw new ArgumentException("entryUrl 必须是绝对 HTTP 或 HTTPS 地址", nameof(entryUrl));
            }

            bool isValid = (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
                !string.IsNullOrEmpty(uri.Host) && string.IsNullOrEmpty(uri.UserInfo) &&
                string.IsNullOrEmpty(uri.Fragment);
            if (!isValid)
            {
                throw new ArgumentException("entryUrl 协议、主机或敏感组成非法", nameof(entryUrl));
            }
        }
    }
}
