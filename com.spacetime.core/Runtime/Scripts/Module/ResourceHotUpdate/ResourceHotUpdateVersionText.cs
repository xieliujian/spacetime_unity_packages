namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 登录面板左下角与热更下载面板共用的版本文本拼接工具。
    /// <para>热更启用时格式为 v&lt;客户端版本&gt;  r&lt;包内版本&gt;-&lt;当前生效版本&gt;，服务器有新目标时追加 sr:&lt;目标版本&gt;；
    /// 未启用热更时只保留客户端版本。</para>
    /// </summary>
    public static class ResourceHotUpdateVersionText
    {
        /// <summary>客户端版本号缺失时使用的占位文本。</summary>
        const string DEFAULT_CLIENT_VERSION_TEXT = "v0.0.0";

        /// <summary>拼出客户端版本与资源版本的完整文本。</summary>
        /// <param name="clientVersionText">客户端版本文本，例如 v0.0.1。</param>
        /// <param name="isHotUpdateEnabled">当前启动是否启用资源热更；未启用时不显示资源版本。</param>
        /// <param name="snapshot">最近一次资源更新快照。</param>
        /// <returns>统一格式的版本文本。</returns>
        public static string Format(
            string clientVersionText,
            bool isHotUpdateEnabled,
            ResourceHotUpdateSnapshot snapshot)
        {
            string versionText = clientVersionText;
            bool isClientVersionMissing = string.IsNullOrEmpty(versionText);
            if (isClientVersionMissing)
            {
                // 客户端版本缺失时用占位版本顶替，避免文本只剩资源版本。
                versionText = DEFAULT_CLIENT_VERSION_TEXT;
            }

            bool shouldShowResourceVersion = isHotUpdateEnabled;
            if (!shouldShowResourceVersion)
            {
                // Editor、Windows 和普通 WebGL 未启用热更，只显示客户端版本。
                return versionText;
            }

            string resourceVersionText = FormatResourceVersion(snapshot);
            bool hasResourceVersionText = !string.IsNullOrEmpty(resourceVersionText);
            if (!hasResourceVersionText)
            {
                // 快照还没写入任何资源版本时保持纯客户端版本，不显示空壳 r 段。
                return versionText;
            }

            string fullVersionText = string.Format("{0}  {1}", versionText, resourceVersionText);
            return fullVersionText;
        }

        /// <summary>读取快照里的三个资源版本号并拼出资源版本片段。</summary>
        /// <param name="snapshot">最近一次资源更新快照。</param>
        /// <returns>资源版本片段；快照尚未写入任何资源版本时返回空字符串。</returns>
        public static string FormatResourceVersion(ResourceHotUpdateSnapshot snapshot)
        {
            int packageVersion = snapshot.packageVersion;
            int activeVersion = snapshot.activeVersion;
            int targetVersion = snapshot.targetVersion;
            string resourceVersionText = FormatResourceVersion(packageVersion, activeVersion, targetVersion);
            return resourceVersionText;
        }

        /// <summary>按包内版本、当前生效版本与服务端目标版本拼出资源版本片段。</summary>
        /// <param name="packageVersion">安装包内置的资源基线版本。</param>
        /// <param name="activeVersion">当前生效的资源版本。</param>
        /// <param name="targetVersion">服务端入口声明的目标版本；入口未解析时为 0。</param>
        /// <returns>资源版本片段，例如 r13-14；服务器有新目标时追加 sr:15。</returns>
        public static string FormatResourceVersion(int packageVersion, int activeVersion, int targetVersion)
        {
            int leftVersion = packageVersion;
            int rightVersion = activeVersion;
            // 安装包基线始终是左值；只有三项都还没有数据时才认为快照没有资源版本。
            bool hasPackageVersion = leftVersion > 0;
            bool hasActiveVersion = rightVersion > 0;
            bool hasTargetVersion = targetVersion > 0;
            bool hasAnyVersion = hasPackageVersion || hasActiveVersion || hasTargetVersion;
            if (!hasAnyVersion)
            {
                return string.Empty;
            }

            // 目标版本与当前生效版本不同才说明服务器发布了新版本，需要临时追加 sr: 提示。
            bool hasPendingTargetVersion = hasTargetVersion && targetVersion != rightVersion;
            string resourceVersionText;
            if (hasPendingTargetVersion)
            {
                resourceVersionText = string.Format("r{0}-{1} sr:{2}", leftVersion, rightVersion, targetVersion);
            }
            else
            {
                resourceVersionText = string.Format("r{0}-{1}", leftVersion, rightVersion);
            }

            return resourceVersionText;
        }

        /// <summary>把安装包版本号拼成带 v 前缀的客户端版本文本。</summary>
        /// <param name="appVersion">Application.version 等安装包版本号。</param>
        /// <returns>例如 v0.0.1；版本号为空时返回占位文本。</returns>
        public static string FormatClientVersion(string appVersion)
        {
            bool isAppVersionEmpty = string.IsNullOrEmpty(appVersion);
            string versionText = DEFAULT_CLIENT_VERSION_TEXT;
            if (!isAppVersionEmpty)
            {
                versionText = string.Format("v{0}", appVersion);
            }

            return versionText;
        }
    }
}