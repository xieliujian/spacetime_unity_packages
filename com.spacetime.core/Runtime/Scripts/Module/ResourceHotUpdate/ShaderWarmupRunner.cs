using System;
using UnityEngine;

namespace ST.Core.ResourceHotUpdate
{
    /// <summary>
    /// 加载全部 ShaderBundle，预热其中变体集合后执行全量 Shader 预热。
    /// </summary>
    public static class ShaderWarmupRunner
    {
        /// <summary>Core 构建规则固定的四个 Shader 共享 Bundle。</summary>
        static readonly string[] s_ShaderBundleNames =
        {
            "depend/shader_character.assetbundle",
            "depend/shader_particle.assetbundle",
            "depend/shader_scene.assetbundle",
            "depend/shader_ui.assetbundle",
        };

        /// <summary>需要逐帧加载预热的 ShaderBundle 数量。</summary>
        public static int bundleCount
        {
            get
            {
                return s_ShaderBundleNames.Length;
            }
        }

        /// <summary>获取指定序号的 ShaderBundle 逻辑名。</summary>
        /// <param name="bundleIndex">Bundle 序号。</param>
        /// <returns>有效序号时返回 Bundle 名，越界时返回空字符串。</returns>
        public static string GetBundleName(int bundleIndex)
        {
            bool isValid = bundleIndex >= 0 && bundleIndex < s_ShaderBundleNames.Length;
            string bundleName = string.Empty;
            if (isValid)
            {
                bundleName = s_ShaderBundleNames[bundleIndex];
            }

            return bundleName;
        }

        /// <summary>同步加载 ShaderBundle 并预热变体集合与已加载 Shader。</summary>
        /// <param name="assetLoader">按 Bundle 名加载全部资源的回调。</param>
        /// <param name="warmupAllShaders">全量 Shader 预热回调。</param>
        /// <param name="result">成功时返回加载与集合预热数量。</param>
        /// <param name="error">失败时返回含分组名称的错误。</param>
        /// <returns>全部分组完成且未抛异常时返回 true；全部分组缺失时安全跳过。</returns>
        public static bool TryWarmup(
            RFunc<string, object[]> assetLoader,
            Run warmupAllShaders,
            out ShaderWarmupResult result,
            out string error,
            bool enableVariantCollectionWarmup = false)
        {
            result = new ShaderWarmupResult();
            error = string.Empty;
            bool hasAssetLoader = assetLoader != null;
            bool hasWarmupAllShaders = warmupAllShaders != null;
            if (!hasAssetLoader || !hasWarmupAllShaders)
            {
                error = "Shader 预热缺少资源加载器或全量预热回调";
                return false;
            }

            for (int bundleIndex = 0; bundleIndex < s_ShaderBundleNames.Length; bundleIndex++)
            {
                bool warmed = TryWarmBundle(
                    assetLoader,
                    bundleIndex,
                    enableVariantCollectionWarmup,
                    ref result,
                    out error);
                if (!warmed)
                {
                    return false;
                }
            }

            bool warmedAll = TryWarmupAllShaders(warmupAllShaders, ref result, out error);
            return warmedAll;
        }

        /// <summary>加载并预热单个 ShaderBundle，供启动节点跨帧更新进度。</summary>
        /// <param name="assetLoader">按 Bundle 名加载全部资源的回调。</param>
        /// <param name="bundleIndex">Bundle 序号。</param>
        /// <param name="result">累计预热结果，成功加载 Bundle 时递增计数。</param>
        /// <param name="error">失败时返回含分组名称的错误。</param>
        /// <returns>当前 Bundle 处理成功或资源为空时返回 true。</returns>
        public static bool TryWarmBundle(
            RFunc<string, object[]> assetLoader,
            int bundleIndex,
            bool enableVariantCollectionWarmup,
            ref ShaderWarmupResult result,
            out string error)
        {
            error = string.Empty;
            bool hasAssetLoader = assetLoader != null;
            bool isValidIndex = bundleIndex >= 0 && bundleIndex < s_ShaderBundleNames.Length;
            if (!hasAssetLoader || !isValidIndex)
            {
                error = "ShaderBundle 加载参数无效";
                return false;
            }

            string bundleName = s_ShaderBundleNames[bundleIndex];
            object[] assets;
            try
            {
                assets = assetLoader(bundleName);
            }
            catch (Exception exception)
            {
                error = "加载 ShaderBundle 失败：" + bundleName + "，" + exception.Message;
                return false;
            }

            bool hasAssets = assets != null;
            if (!hasAssets)
            {
                return true;
            }

            result.loadedBundleCount++;
            bool warmed = WarmupCollections(
                assets,
                bundleName,
                enableVariantCollectionWarmup,
                ref result,
                out error);
            return warmed;
        }

        /// <summary>对已加载的全部 Shader 执行最终预热。</summary>
        /// <param name="warmupAllShaders">全量 Shader 预热回调。</param>
        /// <param name="result">当前累计预热结果。</param>
        /// <param name="error">失败时返回错误。</param>
        /// <returns>无需全量预热或预热成功时返回 true。</returns>
        public static bool TryWarmupAllShaders(
            Run warmupAllShaders,
            ref ShaderWarmupResult result,
            out string error)
        {
            error = string.Empty;
            bool hasLoadedBundle = result.loadedBundleCount > 0;
            if (!hasLoadedBundle)
            {
                return true;
            }

            bool hasWarmupAllShaders = warmupAllShaders != null;
            if (!hasWarmupAllShaders)
            {
                error = "Shader 预热缺少全量预热回调";
                return false;
            }

            try
            {
                warmupAllShaders();
            }
            catch (Exception exception)
            {
                error = "全量 Shader 预热失败：" + exception.Message;
                return false;
            }

            return true;
        }

        /// <summary>预热单个 Bundle 内已加载的全部变体集合。</summary>
        /// <param name="assets">当前 Bundle 全部资源。</param>
        /// <param name="bundleName">当前 Bundle 名称。</param>
        /// <param name="result">累计预热结果。</param>
        /// <param name="error">失败时返回错误。</param>
        /// <returns>全部变体集合预热成功时返回 true。</returns>
        static bool WarmupCollections(
            object[] assets,
            string bundleName,
            bool enableVariantCollectionWarmup,
            ref ShaderWarmupResult result,
            out string error)
        {
            error = string.Empty;
            for (int assetIndex = 0; assetIndex < assets.Length; assetIndex++)
            {
                ShaderVariantCollection collection = assets[assetIndex] as ShaderVariantCollection;
                bool hasCollection = collection != null;
                if (!hasCollection)
                {
                    continue;
                }

                result.variantCollectionCount++;
                if (!enableVariantCollectionWarmup)
                {
                    continue;
                }

                try
                {
                    collection.WarmUp();
                    result.warmedVariantCollectionCount++;
                }
                catch (Exception exception)
                {
                    error = "Shader 变体集合预热失败：" + bundleName + "，" + exception.Message;
                    return false;
                }
            }

            return true;
        }
    }
}
