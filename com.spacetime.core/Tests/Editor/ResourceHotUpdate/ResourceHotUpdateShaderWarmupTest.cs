using System;
using System.Collections.Generic;
using NUnit.Framework;
using ST.Core.ResourceHotUpdate;
using UnityEngine;

namespace ST.Core.Tests
{
    /// <summary>
    /// 热更启动时的 ShaderBundle 变体集合与全量 Shader 预热协调测试。
    /// </summary>
    public sealed class ResourceHotUpdateShaderWarmupTest
    {
        /// <summary>预热成功时必须加载全部分组并先预热变体集合。</summary>
        [Test]
        public void WarmupLoadsAllBundlesAndVariantCollections()
        {
            List<string> requestedBundles = new List<string>();
            ShaderVariantCollection collection = new ShaderVariantCollection();
            int warmAllCount = 0;
            try
            {
                bool succeeded = ShaderWarmupRunner.TryWarmup(
                    bundleName => LoadTestAssets(bundleName, requestedBundles, collection),
                    () => warmAllCount++,
                    out ShaderWarmupResult result,
                    out string error,
                    enableVariantCollectionWarmup: true);

                Assert.IsTrue(succeeded, error);
                Assert.AreEqual(4, requestedBundles.Count);
                Assert.AreEqual(4, result.loadedBundleCount);
                Assert.AreEqual(1, result.variantCollectionCount);
                Assert.AreEqual(1, result.warmedVariantCollectionCount);
                Assert.AreEqual(1, warmAllCount);
                Assert.IsEmpty(error);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(collection);
            }
        }

        /// <summary>变体集合预热开关默认关闭，只统计发现数量并继续全量预热。</summary>
        [Test]
        public void VariantCollectionWarmupIsDisabledByDefault()
        {
            ShaderVariantCollection collection = new ShaderVariantCollection();
            int warmAllCount = 0;
            try
            {
                bool succeeded = ShaderWarmupRunner.TryWarmup(
                    bundleName => LoadTestAssets(bundleName, new List<string>(), collection),
                    () => warmAllCount++,
                    out ShaderWarmupResult result,
                    out string error);

                Assert.IsTrue(succeeded, error);
                Assert.AreEqual(1, result.variantCollectionCount);
                Assert.AreEqual(0, result.warmedVariantCollectionCount);
                Assert.AreEqual(1, warmAllCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(collection);
            }
        }

        /// <summary>ShaderBundle 全部缺失时安全跳过，不调用全量预热。</summary>
        [Test]
        public void MissingShaderBundlesSkipsWarmup()
        {
            int warmAllCount = 0;

            bool succeeded = ShaderWarmupRunner.TryWarmup(
                bundleName => null,
                () => warmAllCount++,
                out ShaderWarmupResult result,
                out string error);

            Assert.IsTrue(succeeded, error);
            Assert.AreEqual(0, result.loadedBundleCount);
            Assert.AreEqual(0, warmAllCount);
            Assert.IsEmpty(error);
        }

        /// <summary>逐帧接口按固定顺序处理全部 Bundle，并在最后一步执行全量预热。</summary>
        [Test]
        public void IncrementalWarmupProcessesBundlesAndFinalStep()
        {
            List<string> requestedBundles = new List<string>();
            ShaderWarmupResult result = new ShaderWarmupResult();
            int warmAllCount = 0;
            for (int i = 0; i < ShaderWarmupRunner.bundleCount; ++i)
            {
                bool bundleWarmed = ShaderWarmupRunner.TryWarmBundle(
                    bundleName => LoadIncrementalAssets(bundleName, requestedBundles),
                    i,
                    false,
                    ref result,
                    out string bundleError);
                Assert.IsTrue(bundleWarmed, bundleError);
            }

            bool allWarmed = ShaderWarmupRunner.TryWarmupAllShaders(
                () => warmAllCount++,
                ref result,
                out string error);

            Assert.IsTrue(allWarmed, error);
            Assert.AreEqual(ShaderWarmupRunner.bundleCount, requestedBundles.Count);
            Assert.AreEqual(ShaderWarmupRunner.bundleCount, result.loadedBundleCount);
            Assert.AreEqual(1, warmAllCount);
        }

        /// <summary>加载任一 ShaderBundle 抛异常时必须返回失败和所属分组。</summary>
        [Test]
        public void LoaderExceptionReturnsFailureWithBundleName()
        {
            bool succeeded = ShaderWarmupRunner.TryWarmup(
                bundleName => throw new InvalidOperationException("broken bundle"),
                () => { },
                out _,
                out string error);

            Assert.IsFalse(succeeded);
            StringAssert.Contains("depend/shader_character.assetbundle", error);
        }

        /// <summary>按 Bundle 名返回测试资源并记录查询顺序。</summary>
        /// <param name="bundleName">查询的 Bundle 名。</param>
        /// <param name="requestedBundles">接收查询顺序的列表。</param>
        /// <param name="collection">测试变体集合。</param>
        /// <returns>测试资源数组。</returns>
        static object[] LoadTestAssets(
            string bundleName,
            List<string> requestedBundles,
            ShaderVariantCollection collection)
        {
            requestedBundles.Add(bundleName);
            if (bundleName == "depend/shader_character.assetbundle")
            {
                return new object[] { collection };
            }

            return new object[0];
        }

        /// <summary>为逐帧预热测试记录 Bundle 查询并返回空资源数组。</summary>
        /// <param name="bundleName">查询的 Bundle 名。</param>
        /// <param name="requestedBundles">接收查询顺序的列表。</param>
        /// <returns>空资源数组。</returns>
        static object[] LoadIncrementalAssets(string bundleName, List<string> requestedBundles)
        {
            requestedBundles.Add(bundleName);
            object[] assets = new object[0];
            return assets;
        }
    }
}
