using System;
#if UNITY_ANDROID && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace ST.Core.Native
{
    /// <summary>APK 内 assets 的同步读取入口，原生实现来自 libspacetime_file.so。</summary>
    public static class AssetFileHandler
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>原生库名，对应 Assets/Plugins/Android/libs 下的 libspacetime_file.so。</summary>
        const string DLL_NAME = "spacetime_file";

        /// <summary>Java 包装类名，必须与原生导出符号保持一致。</summary>
        const string JAVA_CLASS_NAME = "com.spacetime.core.AssetFileHandler";

        /// <summary>是否已经把 AssetManager 交给原生库。</summary>
        static bool s_IsAssetManagerReady;

        /// <summary>取 APK 内相对路径文件长度，失败返回 -1。</summary>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        static extern int AssetFile_GetAssetFileLen(string relativePath);

        /// <summary>把 APK 内文件读到调用方提供的原生内存，返回实际读取长度。</summary>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        static extern int AssetFile_ReadAssetFile(string relativePath, IntPtr nativeData, int offset, int len);

        /// <summary>把 APK 内文件直接复制到外存目标路径。</summary>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        static extern bool AssetFile_CopyAssetFile(string relativePath, string destinationPath);
#endif

        /// <summary>当前平台是否支持同步读取 APK 内文件。</summary>
        public static bool isSupported
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                bool isAndroidSupported = true;
                return isAndroidSupported;
#else
                bool isAndroidSupported = false;
                return isAndroidSupported;
#endif
            }
        }

        /// <summary>把当前 Activity 的 AssetManager 交给原生库，重复调用直接返回。</summary>
        public static void InitAssetManager()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bool isReady = s_IsAssetManagerReady;
            if (isReady)
            {
                return;
            }

            using (AndroidJavaClass playerClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject activity = playerClass.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    using (AndroidJavaObject assetManager = activity.Call<AndroidJavaObject>("getAssets"))
                    {
                        using (AndroidJavaClass handlerClass = new AndroidJavaClass(JAVA_CLASS_NAME))
                        {
                            handlerClass.CallStatic("SetAssetManager", assetManager);
                        }
                    }
                }
            }

            s_IsAssetManagerReady = true;
#endif
        }

        /// <summary>按 APK assets 的相对路径同步读取文件，读取失败返回 null。</summary>
        /// <param name="relativePath">相对 assets 根目录的路径，例如 lingren_sdk_logo_cg2.png。</param>
        /// <returns>文件字节，失败时为 null。</returns>
        public static byte[] ReadAllBytes(string relativePath)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bool isPathEmpty = string.IsNullOrEmpty(relativePath);
            if (isPathEmpty)
            {
                return null;
            }

            InitAssetManager();
            int fileLength = AssetFile_GetAssetFileLen(relativePath);
            bool isLengthInvalid = fileLength < 0;
            if (isLengthInvalid)
            {
                return null;
            }

            if (fileLength == 0)
            {
                return new byte[0];
            }

            byte[] content = new byte[fileLength];
            int readLength = ReadIntoBuffer(relativePath, content, fileLength);
            bool isReadComplete = readLength == fileLength;
            if (!isReadComplete)
            {
                return null;
            }

            return content;
#else
            return null;
#endif
        }

        /// <summary>把 APK 内文件直接读入调用方缓冲区，避免先分配完整临时数组。</summary>
        /// <param name="relativePath">相对 assets 根目录的路径。</param>
        /// <param name="result">调用方预先分配的缓冲区。</param>
        /// <returns>实际读取字节数，失败时返回 -1。</returns>
        public static int ReadAllBytes(string relativePath, byte[] result)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bool hasResult = result != null;
            bool hasPath = !string.IsNullOrEmpty(relativePath);
            if (!hasResult || !hasPath)
            {
                return -1;
            }

            InitAssetManager();
            int fileLength = AssetFile_GetAssetFileLen(relativePath);
            return ReadIntoBuffer(relativePath, result, fileLength);
#else
            return -1;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>使用原生内存临时缓冲区读取指定长度文件并复制到托管缓冲区。</summary>
        /// <param name="relativePath">相对 assets 根目录的路径。</param>
        /// <param name="result">接收数据的调用方缓冲区。</param>
        /// <param name="fileLength">原生层取得的文件长度。</param>
        /// <returns>读取完整时返回字节数，失败或缓冲区不足时返回 -1。</returns>
        static int ReadIntoBuffer(string relativePath, byte[] result, int fileLength)
        {
            bool hasResult = result != null;
            bool isValidLength = fileLength >= 0;
            bool fitsBuffer = hasResult && fileLength <= result.Length;
            if (!hasResult || !isValidLength || !fitsBuffer)
            {
                return -1;
            }

            if (fileLength == 0)
            {
                return 0;
            }

            IntPtr buffer = Marshal.AllocHGlobal(fileLength);
            try
            {
                int readLength = AssetFile_ReadAssetFile(relativePath, buffer, 0, fileLength);
                bool isReadComplete = readLength == fileLength;
                if (!isReadComplete)
                {
                    return -1;
                }

                Marshal.Copy(buffer, result, 0, readLength);
                return readLength;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
#endif

        /// <summary>把 APK 内文件直接复制到外存目标路径。</summary>
        /// <param name="relativePath">相对 assets 根目录的路径。</param>
        /// <param name="destinationPath">目标绝对路径，由调用方确保父目录存在。</param>
        /// <returns>复制成功时返回 true。</returns>
        public static bool CopyAssetFile(string relativePath, string destinationPath)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bool hasPath = !string.IsNullOrEmpty(relativePath);
            bool hasDestination = !string.IsNullOrEmpty(destinationPath);
            if (!hasPath || !hasDestination)
            {
                return false;
            }

            InitAssetManager();
            bool copied = AssetFile_CopyAssetFile(relativePath, destinationPath);
            return copied;
#else
            return false;
#endif
        }

        /// <summary>取 APK 内相对路径的文件长度。</summary>
        /// <param name="relativePath">相对 assets 根目录的路径。</param>
        /// <returns>文件长度，读取失败或非 Android 平台返回 -1。</returns>
        public static int GetAssetFileLength(string relativePath)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bool isPathEmpty = string.IsNullOrEmpty(relativePath);
            if (isPathEmpty)
            {
                return -1;
            }

            InitAssetManager();
            int fileLength = AssetFile_GetAssetFileLen(relativePath);
            return fileLength;
#else
            return -1;
#endif
        }
    }
}

