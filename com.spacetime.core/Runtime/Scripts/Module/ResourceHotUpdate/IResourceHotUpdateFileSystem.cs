namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 资源热更领域使用的窄文件系统适配接口，隔离 Editor、Android 与宿主文件能力。
    /// </summary>
    public interface IResourceHotUpdateFileSystem
    {
        /// <summary>
        /// 判断绝对路径对应的普通文件是否存在。
        /// </summary>
        /// <param name="fullPath">已解析并限制在资源根内或元数据目录中的绝对路径。</param>
        /// <returns>文件存在时返回 <c>true</c>。</returns>
        bool FileExists(string fullPath);

        /// <summary>
        /// 创建目录及其父目录。
        /// </summary>
        /// <param name="fullDirectoryPath">待创建的绝对目录路径。</param>
        void CreateDirectory(string fullDirectoryPath);

        /// <summary>
        /// 读取完整文件字节。
        /// </summary>
        /// <param name="fullPath">待读取文件的绝对路径。</param>
        /// <returns>文件全部字节。</returns>
        byte[] ReadAllBytes(string fullPath);

        /// <summary>
        /// 写入完整文件并覆盖原内容。
        /// </summary>
        /// <param name="fullPath">目标绝对路径。</param>
        /// <param name="data">待写入字节。</param>
        void WriteAllBytes(string fullPath, byte[] data);

        /// <summary>
        /// 向文件尾部追加字节并刷新到持久化存储。
        /// </summary>
        /// <param name="fullPath">目标绝对路径。</param>
        /// <param name="data">待追加字节。</param>
        void AppendAllBytes(string fullPath, byte[] data);

        /// <summary>
        /// 用源临时文件原子替换目标文件。
        /// </summary>
        /// <param name="sourcePath">同目录临时文件绝对路径。</param>
        /// <param name="destinationPath">正式文件绝对路径。</param>
        void ReplaceFile(string sourcePath, string destinationPath);

        /// <summary>
        /// 复制普通文件到目标位置并覆盖已有内容，供已验证临时文件进入目标目录事务暂存。
        /// </summary>
        /// <param name="sourcePath">源文件绝对路径。</param>
        /// <param name="destinationPath">目标文件绝对路径。</param>
        void CopyFile(string sourcePath, string destinationPath);

        /// <summary>
        /// 删除指定文件；调用方保证目标路径已通过根目录限制。
        /// </summary>
        /// <param name="fullPath">待删除文件的绝对路径。</param>
        void DeleteFile(string fullPath);

        /// <summary>
        /// 获取普通文件字节长度。
        /// </summary>
        /// <param name="fullPath">待查询文件的绝对路径。</param>
        /// <returns>文件长度。</returns>
        long GetFileLength(string fullPath);

        /// <summary>
        /// 流式计算文件 MD5 并返回 32 位小写十六进制文本。
        /// </summary>
        /// <param name="fullPath">待计算文件的绝对路径。</param>
        /// <returns>小写 MD5 文本。</returns>
        string ComputeMd5(string fullPath);

        /// <summary>
        /// 检查根目录到目标路径之间已存在的组件是否都不是符号链接或重解析点。
        /// </summary>
        /// <param name="rootDirectory">资源配置根目录绝对路径。</param>
        /// <param name="fullPath">已通过字符串根前缀校验的目标绝对路径。</param>
        /// <param name="errorMessage">不安全或无法检查时返回说明。</param>
        /// <returns>路径实际位于根目录内且不存在链接逃逸时返回 <c>true</c>。</returns>
        bool IsPathResolutionSafe(string rootDirectory, string fullPath, out string errorMessage);
    }
}
