using System;
using System.IO;
using ST.Core.Logging;
using ST.Core.Native;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// Android APK 文件能力适配器，负责包内同步读取和平台目录信息。
    /// </summary>
    public sealed class AndroidPlatformFileProvider : IPlatformFileProvider
    {
        /// <summary>获取 Android 应用持久化根目录；非 Android 平台返回空串。</summary>
        /// <returns>持久化根目录或空串。</returns>
        public string GetPersistentDataPath()
        {
            string result = string.Empty;

#if UNITY_ANDROID && !UNITY_EDITOR
            result = Application.persistentDataPath;
#endif

            return result;
        }

        /// <summary>获取 Android application dataPath；非 Android 平台返回空串。</summary>
        /// <returns>dataPath 或空串。</returns>
        public string GetDataPath()
        {
            string result = string.Empty;

#if UNITY_ANDROID && !UNITY_EDITOR
            result = Application.dataPath;
#endif

            return result;
        }

        /// <summary>当前只支持 APK，App Bundle 分包识别返回 false。</summary>
        /// <returns>始终为 false。</returns>
        public bool IsAppBundle()
        {
            bool isBundle = false;
            return isBundle;
        }

        /// <summary>判断 APK 内是否存在指定资源。</summary>
        /// <param name="relativePath">相对 StreamingAssets 的路径。</param>
        /// <returns>Android 真机且文件存在时返回 true。</returns>
        public bool IsFileInPackage(string relativePath)
        {
            bool isInPackage = false;

#if UNITY_ANDROID && !UNITY_EDITOR
            int fileLength = AssetFileHandler.GetAssetFileLength(relativePath);
            isInPackage = fileLength >= 0;
#endif

            return isInPackage;
        }

        /// <summary>读取 APK 内文件全部字节。</summary>
        /// <param name="relativePath">相对 StreamingAssets 的路径。</param>
        /// <returns>文件字节；非 Android 或读取失败时返回 null。</returns>
        public byte[] ReadFromPackage(string relativePath)
        {
            byte[] content = null;

#if UNITY_ANDROID && !UNITY_EDITOR
            content = AssetFileHandler.ReadAllBytes(relativePath);
#endif

            return content;
        }

        /// <summary>读取 APK 内文件到调用方缓冲区。</summary>
        /// <param name="relativePath">相对 StreamingAssets 的路径。</param>
        /// <param name="result">接收数据的缓冲区。</param>
        /// <returns>实际读取字节数，失败时返回 -1。</returns>
        public int ReadFromPackage(string relativePath, byte[] result)
        {
            int readLength = -1;

#if UNITY_ANDROID && !UNITY_EDITOR
            readLength = AssetFileHandler.ReadAllBytes(relativePath, result);
#endif

            return readLength;
        }

        /// <summary>把 APK 内文件复制到外存绝对路径。</summary>
        /// <param name="relativePath">相对 StreamingAssets 的路径。</param>
        /// <param name="outAbsPath">目标文件绝对路径。</param>
        /// <returns>复制成功时返回 true。</returns>
        public bool CopyFromPackage(string relativePath, string outAbsPath)
        {
            bool hasSource = !string.IsNullOrEmpty(relativePath);
            bool hasDestination = !string.IsNullOrEmpty(outAbsPath);
            if (!hasSource || !hasDestination)
            {
                return false;
            }

            try
            {
                string directory = Path.GetDirectoryName(outAbsPath);
                bool hasDirectory = !string.IsNullOrEmpty(directory);
                if (hasDirectory)
                {
                    Directory.CreateDirectory(directory);
                }

                string fullPath = FilePath.GetWindowsWarpPath(outAbsPath);
                bool copied = AssetFileHandler.CopyAssetFile(relativePath, fullPath);
                return copied;
            }
            catch (Exception exception)
            {
                STLogger.LogErrorF(
                    "AndroidPlatformFileProvider 复制包内文件失败：{0}，错误：{1}",
                    relativePath,
                    exception.Message);
                return false;
            }
        }
    }
}
