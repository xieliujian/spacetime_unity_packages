namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 校验外存清单记录是否仍指向内容正确的正式资源文件。
    /// </summary>
    public interface IResourceExternalFileValidator
    {
        /// <summary>
        /// 检查一条外存记录对应的正式文件。
        /// </summary>
        /// <param name="fileInfo">外存清单中的资源记录。</param>
        /// <param name="errorMessage">校验失败时可记录的说明。</param>
        /// <returns>文件存在且原始内容 MD5 一致时返回 <c>true</c>。</returns>
        bool IsValid(ResourceFileInfo fileInfo, out string errorMessage);
    }
}
