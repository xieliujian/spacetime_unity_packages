namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 单文件安装器对外报告的细分阶段。
    /// </summary>
    public enum ResourceHotUpdateTransferStage
    {
        /// <summary>正在把传输对象流式下载到临时目录。</summary>
        Downloading = 0,

        /// <summary>正在检查大小、解压并校验原始内容。</summary>
        Verifying = 1,

        /// <summary>正在复制目标暂存并执行单文件事务提交。</summary>
        Installing = 2,
    }
}
