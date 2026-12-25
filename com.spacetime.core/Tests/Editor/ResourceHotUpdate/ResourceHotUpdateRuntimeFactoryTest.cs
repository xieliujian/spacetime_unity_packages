using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using ST.Core.Launch;
using ST.Core.ResourceHotUpdate;
using UnityEngine;
using UnityEngine.TestTools;

namespace ST.Core.Tests
{
    /// <summary>
    /// 项目热更配置、包内清单和平台启用条件到运行时提供器的组装测试。
    /// </summary>
    public sealed class ResourceHotUpdateRuntimeFactoryTest
    {
        /// <summary>测试使用的资源根目录。</summary>
        string m_ResourceRoot;

        /// <summary>测试使用的临时根目录。</summary>
        string m_TempRoot;

        /// <summary>创建隔离的资源与临时根目录。</summary>
        [SetUp]
        public void SetUp()
        {
            string testRoot = Path.Combine(
                Path.GetTempPath(),
                "spacetime_resource_hotupdate_factory_test_" + Guid.NewGuid().ToString("N"));
            m_ResourceRoot = Path.Combine(testRoot, "res");
            m_TempRoot = Path.Combine(testRoot, "temp");
        }

        /// <summary>编译平台未启用热更时不得解析缺失配置或创建编排器。</summary>
        [Test]
        public void PlatformDisabledReturnsDisabledProviderWithoutParsingConfig()
        {
            ResourceHotUpdateRuntimeEnvironment environment = CreateEnvironment();
            byte[] invalidConfig = Encoding.UTF8.GetBytes("{broken-json");

            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                false,
                invalidConfig,
                null,
                environment);

            Assert.IsFalse(provider.isEnabled);
            Assert.IsNull(provider.orchestrator);
            Assert.IsEmpty(provider.error);
        }

        /// <summary>合法配置和包内清单必须创建带明确资源基线版本的启用提供器。</summary>
        [Test]
        public void ValidConfigCreatesEnabledProviderWithPackageBaseline()
        {
            ResourceHotUpdateRuntimeEnvironment environment = CreateEnvironment();
            byte[] config = CreateConfig(2, true);
            byte[] internalManifest = CreateInternalManifest(2);

            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                true,
                config,
                internalManifest,
                environment);

            Assert.IsTrue(provider.isEnabled);
            Assert.IsNotNull(provider.orchestrator);
            Assert.IsTrue(provider.hasInternalResourceBaseline);
            Assert.AreEqual(2, provider.orchestrator.snapshot.packageVersion);
            Assert.IsFalse(provider.orchestrator.enableShaderVariantCollectionWarmup);
            Assert.IsEmpty(provider.error);
        }

        /// <summary>新版有序入口列表必须能由 JsonUtility 解析并创建启用的运行时。</summary>
        [Test]
        public void OrderedEntryUrlListCreatesEnabledProvider()
        {
            ResourceHotUpdateRuntimeEnvironment environment = CreateEnvironment();
            string json =
                "{\"enabled\":true," +
                "\"entryUrl\":\"http://home.invalid:8090/hotupdate/android/entry.json\"," +
                "\"entryUrls\":[" +
                "\"http://home.invalid:8090/hotupdate/android/entry.json\"," +
                "\"http://company.invalid:8090/hotupdate/android/entry.json\"," +
                "\"https://cos.invalid/versions/android/entry.json\"]," +
                "\"packageVersion\":2}";

            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                true,
                Encoding.UTF8.GetBytes(json),
                CreateInternalManifest(2),
                environment);

            Assert.IsTrue(provider.isEnabled);
            Assert.IsNotNull(provider.orchestrator);
            Assert.IsEmpty(provider.error);
        }

        /// <summary>只有 hotupdate.json 显式开启时才启用变体集合预热。</summary>
        [Test]
        public void ConfigCanEnableShaderVariantCollectionWarmup()
        {
            ResourceHotUpdateRuntimeEnvironment environment = CreateEnvironment();
            byte[] config = CreateConfig(2, true, enableShaderVariantCollectionWarmup: true);

            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                true,
                config,
                CreateInternalManifest(2),
                environment);

            Assert.IsNotNull(provider.orchestrator);
            Assert.IsTrue(provider.orchestrator.enableShaderVariantCollectionWarmup);
        }

        /// <summary>Debug 空逻辑基线允许零版本和零字节清单，便于测试完整下载。</summary>
        [Test]
        public void DebugEmptyBaselineAllowsZeroVersionAndEmptyManifest()
        {
            ResourceHotUpdateRuntimeEnvironment environment = CreateEnvironment();
            byte[] config = CreateConfig(0, true, true);

            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                true,
                config,
                new byte[0],
                environment);

            Assert.IsTrue(provider.isEnabled);
            Assert.IsNotNull(provider.orchestrator);
            Assert.AreEqual(0, provider.orchestrator.snapshot.packageVersion);
            Assert.IsEmpty(provider.error);
        }

        /// <summary>空逻辑基线测试开关与零版本必须成对出现。</summary>
        [Test]
        public void DebugEmptyBaselineRejectsPositivePackageVersion()
        {
            ResourceHotUpdateRuntimeEnvironment environment = CreateEnvironment();
            byte[] config = CreateConfig(2, true, true);
            LogAssert.Expect(
                LogType.Error,
                "[ResourceHotUpdate] 空逻辑基线测试启用时 packageVersion 必须为 0");

            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                true,
                config,
                new byte[0],
                environment);

            Assert.IsTrue(provider.isEnabled);
            Assert.IsNull(provider.orchestrator);
            StringAssert.Contains("packageVersion 必须为 0", provider.error);
        }

        /// <summary>项目配置显式关闭热更时返回禁用提供器，不创建编排器。</summary>
        [Test]
        public void ConfigDisabledReturnsDisabledProvider()
        {
            ResourceHotUpdateRuntimeEnvironment environment = CreateEnvironment();
            byte[] config = CreateConfig(2, false);

            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                true,
                config,
                null,
                environment);

            Assert.IsFalse(provider.isEnabled);
            Assert.IsNull(provider.orchestrator);
            Assert.IsEmpty(provider.error);
        }

        /// <summary>缺少包内清单时保持启用状态并保留明确错误，使 Update 节点失败。</summary>
        [Test]
        public void MissingInternalManifestReturnsEnabledProviderWithoutOrchestrator()
        {
            ResourceHotUpdateRuntimeEnvironment environment = CreateEnvironment();
            byte[] config = CreateConfig(2, true);
            LogAssert.Expect(
                LogType.Error,
                "[ResourceHotUpdate] 缺少包内清单 internal_file_list.txt");

            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                true,
                config,
                null,
                environment);

            Assert.IsTrue(provider.isEnabled);
            Assert.IsNull(provider.orchestrator);
            StringAssert.Contains("包内清单", provider.error);
        }

        /// <summary>微信平台显式允许零字节包内清单，并保留固定资源基线版本用于全量远程加载。</summary>
        [Test]
        public void WeChatEmptyInternalManifestCreatesEnabledProvider()
        {
            ResourceHotUpdateRuntimeEnvironment environment = CreateEnvironment();
            byte[] config = CreateConfig(2, true);

            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                true,
                config,
                new byte[0],
                environment,
                true);

            Assert.IsTrue(provider.isEnabled);
            Assert.IsNotNull(provider.orchestrator);
            Assert.IsFalse(provider.hasInternalResourceBaseline);
            Assert.AreEqual(2, provider.orchestrator.snapshot.packageVersion);
            Assert.IsEmpty(provider.error);
        }

        /// <summary>启用热更但没有明确包内资源版本时必须拒绝创建编排器。</summary>
        [Test]
        public void InvalidPackageVersionReturnsEnabledProviderWithoutOrchestrator()
        {
            ResourceHotUpdateRuntimeEnvironment environment = CreateEnvironment();
            byte[] config = CreateConfig(0, true);
            byte[] internalManifest = CreateInternalManifest(1);
            LogAssert.Expect(
                LogType.Error,
                "[ResourceHotUpdate] 资源热更启用时 packageVersion 必须大于 0");

            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                true,
                config,
                internalManifest,
                environment);

            Assert.IsTrue(provider.isEnabled);
            Assert.IsNull(provider.orchestrator);
            StringAssert.Contains("packageVersion", provider.error);
        }

        /// <summary>工厂返回的具体配置错误必须传递到 Update 节点终态。</summary>
        [Test]
        public void FactoryFailureMessageReachesUpdateNode()
        {
            ResourceHotUpdateRuntimeEnvironment environment = CreateEnvironment();
            byte[] config = CreateConfig(2, true);
            LogAssert.Expect(
                LogType.Error,
                "[ResourceHotUpdate] 缺少包内清单 internal_file_list.txt");
            ResourceHotUpdateRuntimeProvider provider = ResourceHotUpdateRuntimeFactory.Create(
                true,
                config,
                null,
                environment);
            UpdateNode node = new UpdateNode();

            node.SetResourceHotUpdateRuntimeProvider(provider);
            node.Start();

            Assert.AreEqual(LaunchNodeState.Failed, node.state);
            StringAssert.Contains("internal_file_list.txt", node.error);
        }

        /// <summary>创建注入测试适配器的运行时环境。</summary>
        /// <returns>运行时环境。</returns>
        ResourceHotUpdateRuntimeEnvironment CreateEnvironment()
        {
            ResourceHotUpdateRuntimeEnvironment environment = new ResourceHotUpdateRuntimeEnvironment();
            environment.resourceRootDirectory = m_ResourceRoot;
            environment.tempRootDirectory = m_TempRoot;
            environment.fileSystem = new SystemResourceHotUpdateFileSystem();
            environment.downloader = new FakeResourceHotUpdateDownloader();
            environment.clock = new FakeResourceHotUpdateClock();
            environment.diskSpace = new FakeResourceHotUpdateDiskSpace(1024L * 1024L);
            return environment;
        }

        /// <summary>生成只包含必填字段的热更运行配置。</summary>
        /// <param name="packageVersion">包内资源基线版本。</param>
        /// <param name="enabled">配置是否启用热更。</param>
        /// <returns>UTF-8 JSON 字节。</returns>
        static byte[] CreateConfig(
            int packageVersion,
            bool enabled,
            bool allowEmptyBaselineForDebug = false,
            bool enableShaderVariantCollectionWarmup = false)
        {
            string enabledText = enabled ? "true" : "false";
            string emptyBaselineText = allowEmptyBaselineForDebug ? "true" : "false";
            string collectionWarmupText = enableShaderVariantCollectionWarmup ? "true" : "false";
            string json = string.Format(
                "{{\"enabled\":{0},\"entryUrl\":\"http://192.168.5.62:8090/hotupdate/android/entry.json\"," +
                    "\"packageVersion\":{1},\"allowEmptyBaselineForDebug\":{2}," +
                    "\"enableShaderVariantCollectionWarmup\":{3}}}",
                enabledText,
                packageVersion,
                emptyBaselineText,
                collectionWarmupText);
            return Encoding.UTF8.GetBytes(json);
        }

        /// <summary>按指定版本生成一行合法包内清单元数据。</summary>
        /// <param name="packageVersion">包内资源版本。</param>
        /// <returns>UTF-8 清单字节。</returns>
        static byte[] CreateInternalManifest(int packageVersion)
        {
            string row = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                packageVersion,
                ResourceHotUpdateTestData.s_ContentA);
            return Encoding.UTF8.GetBytes(row + "\n");
        }
    }
}
