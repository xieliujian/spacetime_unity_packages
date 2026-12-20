namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 描述一次资源热更操作失败的机器分类和可记录文本。
    /// </summary>
    public sealed class ResourceHotUpdateError
    {
        /// <summary>失败分类，调用方据此选择重试、清理或中止流程。</summary>
        public ResourceHotUpdateErrorCode code { get; }

        /// <summary>可供日志记录的中文失败说明，不包含远端地址中的敏感参数。</summary>
        public string message { get; }

        /// <summary>清单行号；错误不属于具体行时为 0。</summary>
        public int lineNumber { get; }

        /// <summary>
        /// 创建不可变错误对象。
        /// </summary>
        /// <param name="code">失败分类。</param>
        /// <param name="message">失败说明。</param>
        /// <param name="lineNumber">可选的清单行号。</param>
        public ResourceHotUpdateError(ResourceHotUpdateErrorCode code, string message, int lineNumber = 0)
        {
            this.code = code;
            this.message = message;
            this.lineNumber = lineNumber;
        }
    }
}
