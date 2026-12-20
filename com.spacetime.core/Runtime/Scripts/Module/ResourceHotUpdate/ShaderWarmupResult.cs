namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 一次 Shader 预热加载与执行结果，供启动节点记录诊断信息。
    /// </summary>
    public struct ShaderWarmupResult
    {
        /// <summary>实际成功加载的 ShaderBundle 数量。</summary>
        public int loadedBundleCount { get; internal set; }

        /// <summary>在已加载 Bundle 中发现的变体集合数量。</summary>
        public int variantCollectionCount { get; internal set; }

        /// <summary>已发现并完成预热的 ShaderVariantCollection 数量。</summary>
        public int warmedVariantCollectionCount { get; internal set; }
    }
}
