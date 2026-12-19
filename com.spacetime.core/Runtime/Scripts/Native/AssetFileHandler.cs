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
            bool isLengthInvalid = fileLength <= 0;
            if (isLengthInvalid)
            {
                return null;
            }

            IntPtr buffer = Marshal.AllocHGlobal(fileLength);
            try
            {
                int readLength = AssetFile_ReadAssetFile(relativePath, buffer, 0, fileLength);
                bool isReadInvalid = readLength <= 0;
                if (isReadInvalid)
                {
                    return null;
                }

                byte[] content = new byte[readLength];
                Marshal.Copy(buffer, content, 0, readLength);
                return content;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
#else
            return null;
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

