using ST.Core.Native;

namespace ST.Core
{
    /// <summary>
    /// 微信小游戏文件能力适配器，向文件层提供映射到 wx.env.USER_DATA_PATH 的虚拟持久化根。
    /// </summary>
    public sealed class WeChatPlatformFileProvider : IPlatformFileProvider
    {
        /// <summary>获取微信小游戏虚拟持久化根目录；非微信运行环境返回空串。</summary>
        /// <returns>微信虚拟持久化根目录或空串。</returns>
        public string GetPersistentDataPath()
        {
            string result = string.Empty;

#if UNITY_WEBGL && !UNITY_EDITOR
            bool isWeChat = WeChatNative.isSupported;
            if (isWeChat)
            {
                result = WeChatNative.persistentDataPath;
            }
#endif

            return result;
        }

        /// <summary>微信小游戏资源读取仍使用 Unity 默认 dataPath。</summary>
        /// <returns>空字符串。</returns>
        public string GetDataPath()
        {
            string result = string.Empty;
            return result;
        }

        /// <summary>微信小游戏不使用 Android App Bundle 分包。</summary>
        /// <returns>始终为 false。</returns>
        public bool IsAppBundle()
        {
            bool result = false;
            return result;
        }

        /// <summary>微信小游戏包内资源由转换 SDK 的 Virtual FS 管理，不通过该同步接口探测。</summary>
        /// <param name="relativePath">相对 StreamingAssets 的路径。</param>
        /// <returns>始终为 false。</returns>
        public bool IsFileInPackage(string relativePath)
        {
            bool result = false;
            return result;
        }

        /// <summary>微信小游戏包内资源不通过 Android 式同步包内接口读取。</summary>
        /// <param name="relativePath">相对 StreamingAssets 的路径。</param>
        /// <returns>始终为 null。</returns>
        public byte[] ReadFromPackage(string relativePath)
        {
            byte[] result = null;
            return result;
        }

        /// <summary>微信小游戏包内资源不通过 Android 式同步包内接口读取。</summary>
        /// <param name="relativePath">相对 StreamingAssets 的路径。</param>
        /// <param name="result">调用方缓冲区。</param>
        /// <returns>始终为 -1。</returns>
        public int ReadFromPackage(string relativePath, byte[] result)
        {
            int readLength = -1;
            return readLength;
        }

        /// <summary>微信小游戏包内资源不通过 Android 式复制接口导出。</summary>
        /// <param name="relativePath">相对 StreamingAssets 的路径。</param>
        /// <param name="outAbsPath">目标绝对路径。</param>
        /// <returns>始终为 false。</returns>
        public bool CopyFromPackage(string relativePath, string outAbsPath)
        {
            bool result = false;
            return result;
        }
    }
}
