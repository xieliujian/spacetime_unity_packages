namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 根据包内、外存和服务端三份清单生成确定性的下载、清理和保留计划。
    /// </summary>
    public static class ResourceUpdatePlanner
    {
        /// <summary>
        /// 生成更新计划；只比较 MD5 和文件有效性，不在此处访问网络或执行文件写入。
        /// </summary>
        /// <param name="internalFiles">APK 内实际包含的资源清单。</param>
        /// <param name="externalFiles">当前外存有效记录清单。</param>
        /// <param name="serverManifest">服务端当前完整清单。</param>
        /// <param name="externalValidator">外存正式文件有效性校验器。</param>
        /// <param name="plan">待填充的复用计划对象。</param>
        /// <param name="error">参数非法时返回错误。</param>
        /// <returns>计划生成成功时返回 <c>true</c>。</returns>
        public static bool TryCreatePlan(
            ResourceFileList internalFiles,
            ResourceFileList externalFiles,
            ResourceServerManifest serverManifest,
            IResourceExternalFileValidator externalValidator,
            ResourceUpdatePlan plan,
            out ResourceHotUpdateError error)
        {
            error = null;
            bool hasValidArguments = internalFiles != null && externalFiles != null &&
                serverManifest != null && serverManifest.files != null && externalValidator != null && plan != null;
            if (!hasValidArguments)
            {
                error = new ResourceHotUpdateError(
                    ResourceHotUpdateErrorCode.InvalidArgument,
                    "生成更新计划的三份清单、校验器或计划对象为空");
                return false;
            }

            plan.Reset();
            ResourceFileList serverFiles = serverManifest.files;
            for (int index = 0; index < serverFiles.count; ++index)
            {
                ResourceFileInfo serverFile = serverFiles.files[index];
                bool hasExternalFile = externalFiles.TryGet(serverFile.name, out ResourceFileInfo externalFile);
                bool externalFileValid = false;
                if (hasExternalFile)
                {
                    externalFileValid = externalValidator.IsValid(externalFile, out _);
                    if (!externalFileValid)
                    {
                        plan.AddCleanup(serverFile.name);
                    }
                }

                bool externalMatchesServer = externalFileValid &&
                    string.Equals(externalFile.fileMd5, serverFile.fileMd5, System.StringComparison.Ordinal);
                if (externalMatchesServer)
                {
                    plan.AddUnchanged(serverFile);
                    continue;
                }

                bool hasInternalFile = internalFiles.TryGet(serverFile.name, out ResourceFileInfo internalFile);
                bool internalMatchesServer = hasInternalFile &&
                    string.Equals(internalFile.fileMd5, serverFile.fileMd5, System.StringComparison.Ordinal);
                if (internalMatchesServer)
                {
                    bool hasUsableStaleExternal = hasExternalFile && externalFileValid && !externalMatchesServer;
                    if (hasUsableStaleExternal)
                    {
                        plan.AddCleanup(serverFile.name);
                    }

                    plan.AddUnchanged(serverFile);
                    continue;
                }

                plan.AddDownload(serverFile);
            }

            for (int index = 0; index < externalFiles.count; ++index)
            {
                ResourceFileInfo externalFile = externalFiles.files[index];
                bool serverStillContains = serverFiles.Contains(externalFile.name);
                if (!serverStillContains)
                {
                    plan.AddCleanup(externalFile.name);
                }
            }

            plan.SortForDeterminism();
            return true;
        }
    }
}
