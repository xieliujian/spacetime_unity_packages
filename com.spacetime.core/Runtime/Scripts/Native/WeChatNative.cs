#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ST.Core.Native
{
    /// <summary>
    /// 微信小游戏 WebGL 原生桥接，通过 jslib 访问微信用户文件系统和下载任务接口。
    /// </summary>
    public sealed class WeChatNative : NativeBridgeBase
    {
        /// <summary>微信热更虚拟持久化根前缀，由 jslib 映射到 wx.env.USER_DATA_PATH。</summary>
        const string VIRTUAL_ROOT_PATH = "/spacetime-wechat";

        /// <summary>判断当前 WebGL 运行环境是否为可用的微信小游戏环境。</summary>
        public static bool isSupported
        {
            get
            {
                int supported = SPWX_IsSupported();
                bool result = supported == 1;
                return result;
            }
        }

        /// <summary>供 FilePath 与热更运行时使用的虚拟持久化根目录。</summary>
        public static string persistentDataPath
        {
            get
            {
                string result = VIRTUAL_ROOT_PATH + "/";
                return result;
            }
        }

        /// <summary>平台名称。</summary>
        public override string platformName
        {
            get
            {
                string result = "WeChat";
                return result;
            }
        }

        /// <summary>当前屏幕是否存在刘海或系统安全区。</summary>
        /// <returns>存在任一非零内缩时返回 true。</returns>
        public override bool HasNotchInScreen()
        {
            NativeScreenInsets insets = GetSafeAreaInsets();
            bool result = insets.hasInset;
            return result;
        }

        /// <summary>返回微信系统安全区的最大单边物理像素值。</summary>
        /// <returns>最大单边内缩，四舍五入到整数像素。</returns>
        public override int GetNotchSize()
        {
            NativeScreenInsets insets = GetSafeAreaInsets();
            float maxInset = Mathf.Max(insets.horizontal, insets.vertical);
            int result = Mathf.RoundToInt(maxInset);
            return result;
        }

        /// <summary>
        /// 从微信原生窗口信息读取系统安全区，并与 Android/iOS 使用同一套四边内缩模型。
        /// jslib 已按 pixelRatio 将微信逻辑坐标换算为 Unity 屏幕物理像素。
        /// </summary>
        /// <returns>当前屏幕四边内缩；接口不可用时返回零值。</returns>
        public override NativeScreenInsets GetSafeAreaInsets()
        {
            int result = SPWX_GetSafeAreaInsets(
                out int left,
                out int top,
                out int right,
                out int bottom);
            if (result != 1)
            {
                return default(NativeScreenInsets);
            }

            return new NativeScreenInsets(left, top, right, bottom);
        }

        /// <summary>判断路径是否位于微信虚拟持久化根目录内。</summary>
        /// <param name="path">待检查的绝对路径。</param>
        /// <returns>位于虚拟根内时返回 true。</returns>
        public static bool IsVirtualPath(string path)
        {
            bool isEmpty = string.IsNullOrEmpty(path);
            bool result = false;
            if (!isEmpty)
            {
                string rootWithSlash = VIRTUAL_ROOT_PATH + "/";
                bool isRoot = string.Equals(path, VIRTUAL_ROOT_PATH, StringComparison.Ordinal) ||
                    string.Equals(path, rootWithSlash, StringComparison.Ordinal);
                bool isChild = path.StartsWith(rootWithSlash, StringComparison.Ordinal);
                result = isRoot || isChild;
            }

            return result;
        }

        /// <summary>判断微信用户文件是否存在。</summary>
        /// <param name="virtualPath">微信虚拟根下的绝对路径。</param>
        /// <returns>存在时返回 true。</returns>
        public static bool FileExists(string virtualPath)
        {
            int state = SPWX_FileExists(virtualPath);
            if (state < 0)
            {
                throw CreateIOException("检查微信文件是否存在失败", virtualPath);
            }

            return state == 1;
        }

        /// <summary>递归创建微信用户目录。</summary>
        /// <param name="virtualDirectory">微信虚拟根下的目录路径。</param>
        public static void CreateDirectory(string virtualDirectory)
        {
            int result = SPWX_CreateDirectory(virtualDirectory);
            if (result != 0)
            {
                throw CreateIOException("创建微信目录失败", virtualDirectory);
            }
        }

        /// <summary>同步读取微信用户文件全部字节。</summary>
        /// <param name="virtualPath">微信虚拟根下的文件路径。</param>
        /// <returns>文件完整字节。</returns>
        public static byte[] ReadAllBytes(string virtualPath)
        {
            IntPtr pointer = SPWX_ReadAllBytes(virtualPath, out int length);
            if (pointer == IntPtr.Zero || length < 0)
            {
                string detail = TakeLastError();
                string message = "读取微信文件失败: " + virtualPath;
                if (!string.IsNullOrEmpty(detail))
                {
                    message = message + "，" + detail;
                }

                throw new IOException(message);
            }

            try
            {
                byte[] data = new byte[length];
                if (length > 0)
                {
                    Marshal.Copy(pointer, data, 0, length);
                }

                return data;
            }
            finally
            {
                SPWX_Free(pointer);
            }
        }

        /// <summary>
        /// 同步读取微信小游戏代码包内文件，用于启动阶段读取随包发布的闪屏贴图。
        /// 代码包路径是相对小游戏根目录的只读路径，不能走 <see cref="ReadAllBytes"/> 的 /spacetime-wechat 用户目录映射；
        /// jslib 直接调用 FileSystemManager.readFileSync 的包内相对路径分支。
        /// </summary>
        /// <param name="packagePath">代码包内相对路径，例如 <c>wx-game-kit/images/splash.png</c>。</param>
        /// <returns>文件完整字节。</returns>
        public static byte[] ReadPackageFile(string packagePath)
        {
            bool isPathEmpty = string.IsNullOrEmpty(packagePath);
            if (isPathEmpty)
            {
                throw new ArgumentException("微信包内文件路径不能为空", nameof(packagePath));
            }

            IntPtr pointer = SPWX_ReadPackageFile(packagePath, out int length);
            if (pointer == IntPtr.Zero || length < 0)
            {
                string detail = TakeLastError();
                string message = "读取微信包内文件失败: " + packagePath;
                if (!string.IsNullOrEmpty(detail))
                {
                    message = message + "，" + detail;
                }

                throw new IOException(message);
            }

            try
            {
                byte[] data = new byte[length];
                if (length > 0)
                {
                    Marshal.Copy(pointer, data, 0, length);
                }

                return data;
            }
            finally
            {
                SPWX_Free(pointer);
            }
        }

        /// <summary>覆盖写入微信用户文件。</summary>
        /// <param name="virtualPath">微信虚拟根下的文件路径。</param>
        /// <param name="data">待写入字节。</param>
        public static void WriteAllBytes(string virtualPath, byte[] data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            int result = WriteThroughNativeBuffer(
                virtualPath,
                data,
                SPWX_WriteAllBytes);
            if (result != 0)
            {
                throw CreateIOException("写入微信文件失败", virtualPath);
            }
        }

        /// <summary>向微信用户文件末尾追加字节。</summary>
        /// <param name="virtualPath">微信虚拟根下的文件路径。</param>
        /// <param name="data">待追加字节。</param>
        public static void AppendAllBytes(string virtualPath, byte[] data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            int result = WriteThroughNativeBuffer(
                virtualPath,
                data,
                SPWX_AppendAllBytes);
            if (result != 0)
            {
                throw CreateIOException("追加微信文件失败", virtualPath);
            }
        }

        /// <summary>复制微信用户文件并覆盖目标。</summary>
        /// <param name="sourcePath">源文件路径。</param>
        /// <param name="destinationPath">目标文件路径。</param>
        public static void CopyFile(string sourcePath, string destinationPath)
        {
            int result = SPWX_CopyFile(sourcePath, destinationPath);
            if (result != 0)
            {
                throw CreateIOException("复制微信文件失败", destinationPath);
            }
        }

        /// <summary>用临时文件替换正式微信文件，必要时保留备份回滚。</summary>
        /// <param name="sourcePath">源临时文件路径。</param>
        /// <param name="destinationPath">正式目标文件路径。</param>
        public static void ReplaceFile(string sourcePath, string destinationPath)
        {
            int result = SPWX_ReplaceFile(sourcePath, destinationPath);
            if (result != 0)
            {
                throw CreateIOException("替换微信文件失败", destinationPath);
            }
        }

        /// <summary>删除微信用户文件，文件不存在时按成功处理。</summary>
        /// <param name="virtualPath">微信虚拟根下的文件路径。</param>
        public static void DeleteFile(string virtualPath)
        {
            int result = SPWX_DeleteFile(virtualPath);
            if (result != 0)
            {
                throw CreateIOException("删除微信文件失败", virtualPath);
            }
        }

        /// <summary>查询微信用户文件字节数。</summary>
        /// <param name="virtualPath">微信虚拟根下的文件路径。</param>
        /// <returns>文件字节长度。</returns>
        public static long GetFileLength(string virtualPath)
        {
            double length = SPWX_GetFileLength(virtualPath);
            bool isValid = length >= 0d && length <= long.MaxValue;
            if (!isValid)
            {
                throw CreateIOException("查询微信文件长度失败", virtualPath);
            }

            long result = (long)length;
            return result;
        }

        /// <summary>启动微信小游戏文件下载并返回原生任务句柄。</summary>
        /// <param name="url">完整 HTTP 或 HTTPS 地址。</param>
        /// <param name="virtualDestination">微信虚拟根下的目标文件路径。</param>
        /// <param name="maxBytes">最大允许字节数，负数表示不限制。</param>
        /// <param name="timeoutMilliseconds">请求超时毫秒数。</param>
        /// <returns>正整数任务句柄。</returns>
        internal static int StartDownload(
            string url,
            string virtualDestination,
            double maxBytes,
            int timeoutMilliseconds)
        {
            int handle = SPWX_DownloadStart(url, virtualDestination, maxBytes, timeoutMilliseconds);
            if (handle <= 0)
            {
                throw CreateIOException("启动微信下载失败", virtualDestination);
            }

            return handle;
        }

        /// <summary>查询微信下载任务状态。</summary>
        /// <param name="handle">下载任务句柄。</param>
        /// <returns>0 进行中，1 成功，负数失败。</returns>
        internal static int PollDownloadState(int handle)
        {
            int state = SPWX_DownloadPollState(handle);
            return state;
        }

        /// <summary>查询微信下载任务当前已写入的字节数。</summary>
        /// <param name="handle">下载任务句柄。</param>
        /// <returns>已下载字节数。</returns>
        internal static long GetDownloadedBytes(int handle)
        {
            double bytes = SPWX_DownloadDownloadedBytes(handle);
            long result = bytes > 0d ? (long)bytes : 0L;
            return result;
        }

        /// <summary>释放微信下载任务并可清理未完成的目标文件。</summary>
        /// <param name="handle">下载任务句柄。</param>
        /// <param name="deletePartial">是否删除未成功的残留文件。</param>
        internal static void DisposeDownload(int handle, bool deletePartial)
        {
            int deleteFlag = deletePartial ? 1 : 0;
            SPWX_DownloadDispose(handle, deleteFlag);
        }

        /// <summary>取出并清空最近一次微信桥接错误文本。</summary>
        /// <returns>错误文本；无错误时返回空字符串。</returns>
        internal static string TakeLastError()
        {
            IntPtr pointer = SPWX_TakeLastError();
            if (pointer == IntPtr.Zero)
            {
                return string.Empty;
            }

            try
            {
                string message = Marshal.PtrToStringUTF8(pointer);
                if (message == null)
                {
                    message = string.Empty;
                }

                return message;
            }
            finally
            {
                SPWX_Free(pointer);
            }
        }

        /// <summary>把桥接错误文本包装成带操作说明的 I/O 异常。</summary>
        /// <param name="operation">失败操作说明。</param>
        /// <param name="path">相关虚拟路径。</param>
        /// <returns>I/O 异常。</returns>
        static IOException CreateIOException(string operation, string path)
        {
            string detail = TakeLastError();
            string message = operation + ": " + path;
            if (!string.IsNullOrEmpty(detail))
            {
                message = message + "，" + detail;
            }

            return new IOException(message);
        }

        /// <summary>把托管字节复制到原生内存后调用 jslib 写入接口。</summary>
        /// <param name="virtualPath">微信虚拟根下的目标路径。</param>
        /// <param name="data">待写入字节。</param>
        /// <param name="writer">底层 jslib 写入函数。</param>
        /// <returns>jslib 返回状态，0 表示成功。</returns>
        static int WriteThroughNativeBuffer(
            string virtualPath,
            byte[] data,
            Func<string, IntPtr, int, int> writer)
        {
            if (data.Length == 0)
            {
                int emptyResult = writer(virtualPath, IntPtr.Zero, 0);
                return emptyResult;
            }

            IntPtr pointer = Marshal.AllocHGlobal(data.Length);
            try
            {
                Marshal.Copy(data, 0, pointer, data.Length);
                int result = writer(virtualPath, pointer, data.Length);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        /// <summary>查询 jslib 是否检测到微信小游戏运行环境。</summary>
        [DllImport("__Internal")]
        static extern int SPWX_IsSupported();

        /// <summary>读取微信窗口安全区四边内缩，单位为 Unity 屏幕物理像素。</summary>
        [DllImport("__Internal")]
        static extern int SPWX_GetSafeAreaInsets(
            out int left,
            out int top,
            out int right,
            out int bottom);

        /// <summary>取出桥接层最近一次错误文本并分配 UTF-8 内存。</summary>
        [DllImport("__Internal")]
        static extern IntPtr SPWX_TakeLastError();

        /// <summary>释放 jslib 分配的临时内存。</summary>
        [DllImport("__Internal")]
        static extern void SPWX_Free(IntPtr pointer);

        /// <summary>查询微信用户文件是否存在。</summary>
        [DllImport("__Internal")]
        static extern int SPWX_FileExists([MarshalAs(UnmanagedType.LPUTF8Str)] string virtualPath);

        /// <summary>递归创建微信用户目录。</summary>
        [DllImport("__Internal")]
        static extern int SPWX_CreateDirectory([MarshalAs(UnmanagedType.LPUTF8Str)] string virtualDirectory);

        /// <summary>读取微信用户文件并返回 jslib 分配的字节缓冲区。</summary>
        [DllImport("__Internal")]
        static extern IntPtr SPWX_ReadAllBytes(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string virtualPath,
            out int length);

        /// <summary>读取微信代码包内文件并返回 jslib 分配的字节缓冲区。</summary>
        [DllImport("__Internal")]
        static extern IntPtr SPWX_ReadPackageFile(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string packagePath,
            out int length);

        /// <summary>覆盖写入微信用户文件。</summary>
        [DllImport("__Internal")]
        static extern int SPWX_WriteAllBytes(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string virtualPath,
            IntPtr dataPointer,
            int length);

        /// <summary>向微信用户文件末尾追加字节。</summary>
        [DllImport("__Internal")]
        static extern int SPWX_AppendAllBytes(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string virtualPath,
            IntPtr dataPointer,
            int length);

        /// <summary>复制微信用户文件。</summary>
        [DllImport("__Internal")]
        static extern int SPWX_CopyFile(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string sourcePath,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string destinationPath);

        /// <summary>替换微信用户文件。</summary>
        [DllImport("__Internal")]
        static extern int SPWX_ReplaceFile(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string sourcePath,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string destinationPath);

        /// <summary>删除微信用户文件。</summary>
        [DllImport("__Internal")]
        static extern int SPWX_DeleteFile([MarshalAs(UnmanagedType.LPUTF8Str)] string virtualPath);

        /// <summary>查询微信用户文件长度。</summary>
        [DllImport("__Internal")]
        static extern double SPWX_GetFileLength([MarshalAs(UnmanagedType.LPUTF8Str)] string virtualPath);

        /// <summary>创建微信小游戏文件下载任务。</summary>
        [DllImport("__Internal")]
        static extern int SPWX_DownloadStart(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string url,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string virtualDestination,
            double maxBytes,
            int timeoutMilliseconds);

        /// <summary>轮询微信下载任务状态。</summary>
        [DllImport("__Internal")]
        static extern int SPWX_DownloadPollState(int handle);

        /// <summary>查询微信下载任务已写入字节数。</summary>
        [DllImport("__Internal")]
        static extern double SPWX_DownloadDownloadedBytes(int handle);

        /// <summary>释放微信下载任务并可选删除残留文件。</summary>
        [DllImport("__Internal")]
        static extern void SPWX_DownloadDispose(int handle, int deletePartial);
    }
}
#endif
