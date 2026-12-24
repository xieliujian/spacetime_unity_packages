using System;
using System.IO;
using System.Text;
#if (UNITY_ANDROID || UNITY_WEBGL) && !UNITY_EDITOR
using ST.Core.Native;
#endif

namespace ST.Core
{
    /// <summary>
    /// 资源文件读取入口：Android 的 StreamingAssets 位于 APK 内，走原生库同步读取，其余平台走磁盘。
    /// </summary>
    public static class ResourceFileReader
    {
        /// <summary>判断路径是否为 APK 内的 jar 路径。</summary>
        /// <param name="path">待判断的路径。</param>
        /// <returns>是 jar 路径时返回 true。</returns>
        public static bool isJarPath(string path)
        {
            bool isPathEmpty = string.IsNullOrEmpty(path);
            if (isPathEmpty)
            {
                return false;
            }

            bool isJar = path.StartsWith(FileDefine.k_AndroidJarPrefix, StringComparison.Ordinal);
            return isJar;
        }

        /// <summary>判断路径是否必须通过托管字节流加载，包括 APK 包内路径与微信热更外存路径。</summary>
        /// <param name="path">待判断的完整路径。</param>
        /// <returns>需要托管内存流加载时返回 true。</returns>
        public static bool requiresMemoryLoad(string path)
        {
            bool isJar = isJarPath(path);
            bool isWeChatPath = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            isWeChatPath = WeChatNative.IsVirtualPath(path);
#endif
            bool result = isJar || isWeChatPath;
            return result;
        }

        /// <summary>把 jar 路径转换成 APK 内 assets 的相对路径。</summary>
        /// <param name="jarPath">形如 jar:file:///...!/assets/config/item.txt 的路径。</param>
        /// <returns>相对 assets 的路径，无法转换时返回空字符串。</returns>
        public static string ToAssetRelativePath(string jarPath)
        {
            bool isPathEmpty = string.IsNullOrEmpty(jarPath);
            if (isPathEmpty)
            {
                return string.Empty;
            }

            int markerIndex = jarPath.IndexOf(
                FileDefine.k_AndroidAssetsMarker, StringComparison.Ordinal);
            bool isMarkerMissing = markerIndex < 0;
            if (isMarkerMissing)
            {
                return string.Empty;
            }

            int startIndex = markerIndex + FileDefine.k_AndroidAssetsMarker.Length;
            string relativePath = jarPath.Substring(startIndex);
            relativePath = relativePath.TrimStart('/', '\\');
            relativePath = relativePath.Replace('\\', '/');
            return relativePath;
        }

        /// <summary>读取文件全部字节，文件不存在时返回 null。</summary>
        /// <param name="path">磁盘路径或 APK 内 jar 路径。</param>
        /// <returns>文件字节，失败时为 null。</returns>
        public static byte[] ReadAllBytes(string path)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            bool isWeChatPath = WeChatNative.IsVirtualPath(path);
            if (isWeChatPath)
            {
                try
                {
                    byte[] weChatData = WeChatNative.ReadAllBytes(path);
                    return weChatData;
                }
                catch (Exception)
                {
                    return null;
                }
            }
#endif

            bool isJar = isJarPath(path);
            if (isJar)
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                string relativePath = ToAssetRelativePath(path);
                bool isRelativeEmpty = string.IsNullOrEmpty(relativePath);
                if (isRelativeEmpty)
                {
                    return null;
                }

                byte[] androidContent = AssetFileHandler.ReadAllBytes(relativePath);
                return androidContent;
#else
                return null;
#endif
            }

            bool isFileExists = File.Exists(path);
            if (!isFileExists)
            {
                return null;
            }

            byte[] content = File.ReadAllBytes(path);
            return content;
        }

        /// <summary>读取 UTF-8 文本，自动去掉 BOM，失败时返回 null。</summary>
        /// <param name="path">磁盘路径或 APK 内 jar 路径。</param>
        /// <returns>文本内容，失败时为 null。</returns>
        public static string ReadAllText(string path)
        {
            byte[] content = ReadAllBytes(path);
            bool isContentMissing = content == null;
            if (isContentMissing)
            {
                return null;
            }

            using (MemoryStream stream = new MemoryStream(content))
            {
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
                {
                    string text = reader.ReadToEnd();
                    return text;
                }
            }
        }

        /// <summary>判断文件是否存在，APK 内路径通过原生库取长度判断。</summary>
        /// <param name="path">磁盘路径或 APK 内 jar 路径。</param>
        /// <returns>存在时返回 true。</returns>
        public static bool IsFileExists(string path)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            bool isWeChatPath = WeChatNative.IsVirtualPath(path);
            if (isWeChatPath)
            {
                try
                {
                    bool weChatExists = WeChatNative.FileExists(path);
                    return weChatExists;
                }
                catch (Exception)
                {
                    return false;
                }
            }
#endif

            bool isJar = isJarPath(path);
            if (isJar)
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                string relativePath = ToAssetRelativePath(path);
                bool isRelativeEmpty = string.IsNullOrEmpty(relativePath);
                if (isRelativeEmpty)
                {
                    return false;
                }

                int fileLength = AssetFileHandler.GetAssetFileLength(relativePath);
                bool isLengthValid = fileLength >= 0;
                return isLengthValid;
#else
                return false;
#endif
            }

            bool isFileExists = File.Exists(path);
            return isFileExists;
        }
    }
}

