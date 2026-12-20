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
            out string error)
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

                if (assets == null)
                {
                    continue;
                }

                result.loadedBundleCount++;
                bool warmed = WarmupCollections(assets, bundleName, ref result, out error);
                if (!warmed)
                {
                    return false;
                }
            }

            bool hasLoadedBundle = result.loadedBundleCount > 0;
            if (!hasLoadedBundle)
            {
                return true;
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
