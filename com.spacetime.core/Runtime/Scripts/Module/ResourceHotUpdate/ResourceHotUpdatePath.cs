using System;
using System.IO;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 将已校验逻辑路径限制在指定资源根目录内，防止路径穿越到外部。
    /// </summary>
    internal static class ResourceHotUpdatePath
    {
        /// <summary>
        /// 解析 rootDirectory 下的逻辑资源路径并验证最终绝对路径没有逃逸根目录。
        /// </summary>
        /// <param name="rootDirectory">资源或元数据根目录。</param>
        /// <param name="logicalPath">已通过协议校验的逻辑相对路径或元数据文件名。</param>
        /// <param name="fullPath">成功时返回规范化绝对路径。</param>
        /// <param name="error">失败时返回路径或 I/O 错误。</param>
        /// <param name="validateLogicalPath">是否执行面向清单资源的保留名称与协议路径校验。</param>
        /// <returns>路径位于根目录内时返回 <c>true</c>。</returns>
        internal static bool TryResolveUnderRoot(
            string rootDirectory,
            string logicalPath,
            out string fullPath,
            out ResourceHotUpdateError error,
            bool validateLogicalPath = true)
        {
            fullPath = null;
            error = null;
            if (string.IsNullOrEmpty(rootDirectory))
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidArgument, "资源根目录为空");
                return false;
            }

            bool validLogicalPath = false;
            if (validateLogicalPath)
            {
                validLogicalPath = ResourceProtocolEncoding.TryValidateLogicalPath(logicalPath, out error);
            }
            else
            {
                bool isSafeMetadataName = !string.IsNullOrEmpty(logicalPath) &&
                    logicalPath.IndexOf('/') < 0 && logicalPath.IndexOf('\\') < 0 &&
                    logicalPath.IndexOf(':') < 0 && !ResourceProtocolEncoding.ContainsControl(logicalPath);
                validLogicalPath = isSafeMetadataName;
                if (!isSafeMetadataName)
                {
                    error = new ResourceHotUpdateError(
                        ResourceHotUpdateErrorCode.InvalidPath,
                        "元数据文件名必须为根目录下的单一合法文件名");
                }
            }

            if (!validLogicalPath)
            {
                return false;
            }

            try
            {
                string normalizedRoot = Path.GetFullPath(rootDirectory);
                string relativeOsPath = logicalPath.Replace('/', Path.DirectorySeparatorChar);
                string candidatePath = Path.GetFullPath(Path.Combine(normalizedRoot, relativeOsPath));
                string separator = Path.DirectorySeparatorChar.ToString();
                string rootPrefix = normalizedRoot.EndsWith(separator, StringComparison.Ordinal)
                    ? normalizedRoot
                    : normalizedRoot + separator;
                StringComparison comparison = Path.DirectorySeparatorChar == '\\'
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal;
                bool isInsideRoot = candidatePath.StartsWith(rootPrefix, comparison);
                if (!isInsideRoot)
                {
                    error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidPath, "资源路径逃逸出配置根目录");
                    return false;
                }

                fullPath = candidatePath;
                return true;
            }
            catch (ArgumentException)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidPath, "资源根目录或逻辑路径格式非法");
                return false;
            }
            catch (NotSupportedException)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidPath, "当前平台不支持该资源路径格式");
                return false;
            }
            catch (PathTooLongException)
            {
                error = new ResourceHotUpdateError(ResourceHotUpdateErrorCode.InvalidPath, "资源完整路径超过平台长度限制");
                return false;
            }
        }
    }
}
