using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using ST.Core.Launch;
using ST.Core.ResourceHotUpdate;
using ST.Core.Table;

namespace ST.Core.Tests
{
    /// <summary>
    /// 资源热更运行提供器在 Update 启动节点中的成功、失败和重试测试。
    /// </summary>
    public sealed class ResourceHotUpdateLaunchNodeTest
    {
        /// <summary>测试入口基础地址。</summary>
        const string k_BaseUrl = "http://10.11.12.13:9091/hotupdate/android";

        /// <summary>测试根目录。</summary>
        string m_TestRoot;

        /// <summary>资源根目录。</summary>
        string m_ResourceRoot;

        /// <summary>临时根目录。</summary>
        string m_TempRoot;

        /// <summary>系统文件适配器。</summary>
        SystemResourceHotUpdateFileSystem m_FileSystem;

        /// <summary>内存下载器。</summary>
        FakeResourceHotUpdateDownloader m_Downloader;

        /// <summary>测试时钟。</summary>
        FakeResourceHotUpdateClock m_Clock;

        /// <summary>测试磁盘空间。</summary>
        FakeResourceHotUpdateDiskSpace m_DiskSpace;

        /// <summary>项目配置。</summary>
        ResourceHotUpdateOptions m_Options;

        /// <summary>启动树 TableLoad 节点需要的表模块实例。</summary>
        TableModule m_TableModule;

        /// <summary>创建隔离目录、配置和服务端响应。</summary>
        [SetUp]
        public void SetUp()
        {
            m_TestRoot = Path.Combine(
                Path.GetTempPath(),
                "spacetime_resource_hotupdate_launch_test_" + Guid.NewGuid().ToString("N"));
            m_ResourceRoot = Path.Combine(m_TestRoot, "res");
            m_TempRoot = Path.Combine(m_TestRoot, "temp");
            Directory.CreateDirectory(m_ResourceRoot);
            Directory.CreateDirectory(m_TempRoot);
            m_FileSystem = new SystemResourceHotUpdateFileSystem();
            m_Downloader = new FakeResourceHotUpdateDownloader();
            m_Clock = new FakeResourceHotUpdateClock();
            m_DiskSpace = new FakeResourceHotUpdateDiskSpace(1024L * 1024L);
            m_TableModule = new TableModule();
            m_Options = new ResourceHotUpdateOptions(
                k_BaseUrl + "/entry.json",
                m_ResourceRoot,
                m_TempRoot,
                15,
                8L * 1024L * 1024L,
                1,
                0,
                0d,
                2);
            RegisterRemoteResponses();
            FileMgr.SetResolvePolicy(null);
        }

        /// <summary>清理测试文件和静态文件策略。</summary>
        [TearDown]
        public void TearDown()
        {
            FileMgr.SetResolvePolicy(null);
            if (Directory.Exists(m_TestRoot))
            {
                Directory.Delete(m_TestRoot, true);
            }
        }

        /// <summary>未启用远端更新时 Update 节点应立即成功且不创建运行状态。</summary>
        [Test]
        public void DisabledProviderCompletesUpdateImmediately()
        {
            UpdateNode node = new UpdateNode();
            node.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(false, null));
            node.Start();

            Assert.IsTrue(node.isSucceeded);
            Assert.AreEqual(ResourceHotUpdatePhase.Idle, node.snapshot.phase);
            IFileResolvePolicy safePolicy = GetFileResolvePolicy();
            Assert.IsNotNull(safePolicy);
            Assert.IsTrue(safePolicy.IsManifestAuthoritative());
            Assert.IsFalse(safePolicy.ExistInExternal("ui/login.assetbundle"));
        }

        /// <summary>禁用热更时即使外存存在残留文件，FileMgr 也只能解析到包内路径。</summary>
        [Test]
        public void DisabledProviderBlocksUnvalidatedExternalResidual()
        {
            string relativePath = "ui/disabled_residual_" + Guid.NewGuid().ToString("N") + ".assetbundle";
            string externalPath = FilePath.persistentDataPath4Res + relativePath;
            Directory.CreateDirectory(Path.GetDirectoryName(externalPath));
            File.WriteAllBytes(externalPath, ResourceHotUpdateTestData.s_ContentA);
            UpdateNode node = new UpdateNode();
            node.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(false, null));

            string externalResolved = FileMgr.FindFilePathInExteral(relativePath);
            string fallbackPath = FileMgr.GetResPathInPersistentOrStream(relativePath);

            Assert.IsEmpty(externalResolved);
            Assert.AreEqual(FilePath.streamingAssetsPath + relativePath, fallbackPath);
            File.Delete(externalPath);
        }

        /// <summary>项目注入提供器时必须在模块初始化和启动树运行前建立策略。</summary>
        [Test]
        public void LaunchModuleInstallsPolicyBeforeLaunch()
        {
            ResourceHotUpdateOrchestrator orchestrator = CreateOrchestrator();
            LaunchModule module = new LaunchModule();

            module.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(true, orchestrator));

            IFileResolvePolicy policy = GetFileResolvePolicy();
            Assert.AreSame(orchestrator.resolvePolicy, policy);
            Assert.AreEqual(LaunchNodeState.Ready, module.state);
        }

        /// <summary>启动模块必须向展示层报告当前是否启用了资源热更。</summary>
        [Test]
        public void LaunchModuleReportsWhetherResourceHotUpdateIsEnabled()
        {
            ResourceHotUpdateOrchestrator orchestrator = CreateOrchestrator();
            LaunchModule module = new LaunchModule();
            Assert.IsFalse(module.isResourceHotUpdateEnabled);

            module.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(false, orchestrator));

            Assert.IsFalse(module.isResourceHotUpdateEnabled);

            module.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(true, orchestrator));

            Assert.IsTrue(module.isResourceHotUpdateEnabled);
        }

        /// <summary>项目未注入提供器时，内核必须在模块初始化前注入空权威策略。</summary>
        [Test]
        public void GameWorldInstallsSafePolicyWhenProviderIsMissing()
        {
            GameWorld world = new GameWorld();

            world.DoInit();

            IFileResolvePolicy policy = GetFileResolvePolicy();
            Assert.IsNotNull(policy);
            Assert.IsTrue(policy.IsManifestAuthoritative());
            Assert.IsFalse(policy.ExistInExternal("ui/login.assetbundle"));
            world.DoClose();
        }

        /// <summary>注入启用提供器时必须在任何节点启动前恢复并建立安全权威策略。</summary>
        [Test]
        public void SetProviderRestoresPendingFileAndInstallsPolicyBeforeStart()
        {
            ResourceFileInfo preparedInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "ui/prepared.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            ResourceExternalFileStore store = new ResourceExternalFileStore(m_ResourceRoot, m_FileSystem);
            Assert.IsTrue(store.TryBeginWrite(preparedInfo, out _));
            Assert.IsTrue(store.TryResolveResourcePath(preparedInfo.name, out string targetPath, out _));
            m_FileSystem.CreateDirectory(Path.GetDirectoryName(targetPath));
            m_FileSystem.WriteAllBytes(targetPath, ResourceHotUpdateTestData.s_ContentA);
            ResourceHotUpdateOrchestrator orchestrator = CreateOrchestrator();
            UpdateNode node = new UpdateNode();

            node.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(true, orchestrator));

            IFileResolvePolicy policy = GetFileResolvePolicy();
            Assert.AreSame(orchestrator.resolvePolicy, policy);
            Assert.IsTrue(policy.IsManifestAuthoritative());
            Assert.IsTrue(policy.ExistInExternal(preparedInfo.name));
            Assert.IsFalse(File.Exists(Path.Combine(m_ResourceRoot, "WritingBin.txt")));
        }

        /// <summary>外存清单恢复失败时只能注入空权威策略并在 Update 节点明确失败。</summary>
        [Test]
        public void ProviderPreparationFailureBlocksUnsafeExternalFallback()
        {
            string externalListPath = Path.Combine(m_ResourceRoot, "external_file_list.txt");
            File.WriteAllText(externalListPath, "broken-record");
            ResourceHotUpdateOrchestrator orchestrator = CreateOrchestrator();
            UpdateNode node = new UpdateNode();
            List<ResourceHotUpdateSnapshot> snapshots = new List<ResourceHotUpdateSnapshot>();
            node.snapshotChangedEvent.AddListener(snapshot => snapshots.Add(snapshot));

            node.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(true, orchestrator));
            IFileResolvePolicy safePolicy = GetFileResolvePolicy();
            node.Start();

            Assert.IsNotNull(safePolicy);
            Assert.AreNotSame(orchestrator.resolvePolicy, safePolicy);
            Assert.IsTrue(safePolicy.IsManifestAuthoritative());
            Assert.IsFalse(safePolicy.ExistInExternal("ui/login.assetbundle"));
            Assert.AreEqual(LaunchNodeState.Failed, node.state);
            Assert.IsNotEmpty(node.error);
            Assert.AreEqual(ResourceHotUpdatePhase.Failed, node.snapshot.phase);
            Assert.IsNotNull(node.snapshot.error);
            Assert.IsFalse(node.snapshot.canRetry);
            Assert.AreEqual(1, snapshots.Count);
            Assert.AreEqual(ResourceHotUpdatePhase.Failed, snapshots[0].phase);
        }

        /// <summary>启用的编排器成功后 Update 节点应注册 FileMgr 策略并继续启动树。</summary>
        [Test]
        public void EnabledProviderCompletesAndInstallsResolvePolicy()
        {
            ResourceHotUpdateOrchestrator orchestrator = CreateOrchestrator();
            UpdateNode node = new UpdateNode();
            node.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(true, orchestrator));
            node.Start();

            Assert.IsTrue(node.isSucceeded);
            Assert.AreEqual(ResourceHotUpdatePhase.Completed, node.snapshot.phase);
            Assert.AreSame(orchestrator.resolvePolicy, GetFileResolvePolicy());
        }

        /// <summary>跨帧下载挂在嵌套协程栈中时，Update 节点应逐帧推进并在完成后成功。</summary>
        [Test]
        public void UpdateNodeAdvancesNestedDownloadAcrossFrames()
        {
            const string fileName = "ui/download.assetbundle";
            string row = ResourceHotUpdateTestData.CreateRow(
                fileName,
                2,
                ResourceHotUpdateTestData.s_ContentA);
            byte[] manifestZip = ResourceHotUpdateTestData.CreateZipBytes(
                "file_list.txt",
                Encoding.UTF8.GetBytes(row + "\n"));
            m_Downloader.AddResponse(k_BaseUrl + "/version_2/file_list.txt.zip", manifestZip);
            m_Downloader.AddProgressiveResponse(
                k_BaseUrl + "/version_2/" + fileName,
                ResourceHotUpdateTestData.s_ContentA,
                2);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                m_Options,
                ResourceHotUpdateTestData.CreateFileList(),
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            UpdateNode node = new UpdateNode();
            node.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(true, orchestrator));

            node.Start();

            Assert.AreEqual(LaunchNodeState.Running, node.state);
            Assert.AreEqual(ResourceHotUpdatePhase.DownloadingFiles, node.snapshot.phase);
            Assert.Greater(node.snapshot.currentFileBytes, 0L);
            Assert.AreEqual(0, node.snapshot.completedFiles);

            node.DoUpdate();

            Assert.AreEqual(LaunchNodeState.Succeeded, node.state, node.error);
            Assert.AreEqual(ResourceHotUpdatePhase.Completed, node.snapshot.phase);
            Assert.AreEqual(1, node.snapshot.completedFiles);
            Assert.AreSame(orchestrator.resolvePolicy, GetFileResolvePolicy());
        }

        /// <summary>嵌套下载异常必须使节点失败、取消订阅并释放下载操作。</summary>
        [Test]
        public void CoroutineExceptionFailsNodeAndDisposesDownloadOperation()
        {
            string entryUrl = k_BaseUrl + "/entry.json";
            m_Downloader.AddThrowOnce(entryUrl, "simulated move next exception");
            ResourceHotUpdateOrchestrator orchestrator = CreateOrchestrator();
            UpdateNode node = new UpdateNode();
            node.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(true, orchestrator));

            node.Start();

            Assert.AreEqual(LaunchNodeState.Failed, node.state);
            StringAssert.Contains("simulated move next exception", node.error);
            Assert.AreEqual(1, m_Downloader.disposedOperationCount);
            Assert.AreSame(orchestrator.resolvePolicy, GetFileResolvePolicy());
        }

        /// <summary>重试协程异常时 TryRetry 必须收敛到失败终态并释放操作。</summary>
        [Test]
        public void RetryCoroutineExceptionFailsNodeAndDisposesOperation()
        {
            string entryUrl = k_BaseUrl + "/entry.json";
            m_Downloader.AddFailureOnce(entryUrl, "temporary offline");
            m_Downloader.AddThrowOnce(entryUrl, "simulated retry exception");
            ResourceHotUpdateOrchestrator orchestrator = CreateOrchestrator();
            UpdateNode node = new UpdateNode();
            node.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(true, orchestrator));

            node.Start();
            Assert.AreEqual(LaunchNodeState.Running, node.state);
            Assert.IsTrue(node.snapshot.canRetry);
            bool retried = node.TryRetry();

            Assert.IsTrue(retried);
            Assert.AreEqual(LaunchNodeState.Failed, node.state);
            StringAssert.Contains("simulated retry exception", node.error);
            Assert.AreEqual(1, m_Downloader.disposedOperationCount);
            Assert.AreSame(orchestrator.resolvePolicy, GetFileResolvePolicy());
        }

        /// <summary>失败后 Update 节点保持运行并支持重试，重试成功后继续后续节点。</summary>
        [Test]
        public void LaunchModuleWaitsForRetryAndContinuesAfterSuccess()
        {
            string entryUrl = k_BaseUrl + "/entry.json";
            m_Downloader.AddFailureOnce(entryUrl, "temporary offline");
            ResourceHotUpdateOrchestrator orchestrator = CreateOrchestrator();
            FakeResourceHotUpdateRuntimeProvider provider =
                new FakeResourceHotUpdateRuntimeProvider(true, orchestrator);
            LaunchModule module = new LaunchModule();
            module.SetResourceHotUpdateRuntimeProvider(provider);
            List<ResourceHotUpdateSnapshot> snapshots = new List<ResourceHotUpdateSnapshot>();
            module.resourceUpdateSnapshotChangedEvent.AddListener(snapshot => snapshots.Add(snapshot));

            module.Launch();
            module.DoUpdate();

            Assert.AreEqual(LaunchNodeState.Running, module.state, module.error);
            Assert.AreEqual(ResourceHotUpdatePhase.Failed, module.resourceUpdateSnapshot.phase);
            Assert.IsTrue(module.resourceUpdateSnapshot.canRetry);
            Assert.AreSame(orchestrator.resolvePolicy, GetFileResolvePolicy());
            Assert.IsTrue(orchestrator.resolvePolicy.IsManifestAuthoritative());
            Assert.IsTrue(module.RetryResourceHotUpdate());
            module.NotifyLoginPanelOpened();
            module.DoUpdate();

            Assert.AreEqual(LaunchNodeState.Succeeded, module.state, module.error);
            Assert.AreEqual(ResourceHotUpdatePhase.Completed, module.resourceUpdateSnapshot.phase);
            Assert.AreSame(orchestrator.resolvePolicy, GetFileResolvePolicy());
            Assert.AreEqual(2, CountRequests(entryUrl));
            Assert.IsNotEmpty(snapshots);
        }

        /// <summary>创建使用内部匹配清单的测试编排器。</summary>
        /// <returns>资源更新编排器。</returns>
        ResourceHotUpdateOrchestrator CreateOrchestrator()
        {
            string row = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentA);
            ResourceFileList internalFiles = ResourceHotUpdateTestData.CreateFileList(row);
            ResourceHotUpdateOrchestrator orchestrator = new ResourceHotUpdateOrchestrator(
                m_Options,
                internalFiles,
                m_FileSystem,
                m_Downloader,
                m_Clock,
                m_DiskSpace);
            return orchestrator;
        }

        /// <summary>注册入口与无变化服务端清单响应。</summary>
        void RegisterRemoteResponses()
        {
            string json = string.Format(
                CultureInfo.InvariantCulture,
                "{{\"encoding\":\"utf-8\",\"file_list_base_url\":\"{0}\"," +
                    "\"file_list_no\":2,\"schema_version\":1}}",
                k_BaseUrl);
            m_Downloader.AddResponse(k_BaseUrl + "/entry.json", Encoding.UTF8.GetBytes(json));
            string row = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentA);
            byte[] manifestZip = ResourceHotUpdateTestData.CreateZipBytes(
                "file_list.txt",
                Encoding.UTF8.GetBytes(row + "\n"));
            m_Downloader.AddResponse(k_BaseUrl + "/version_2/file_list.txt.zip", manifestZip);
        }

        /// <summary>统计指定地址请求次数。</summary>
        /// <param name="url">完整地址。</param>
        /// <returns>请求次数。</returns>
        int CountRequests(string url)
        {
            int count = 0;
            IReadOnlyList<string> requestedUrls = m_Downloader.requestedUrls;
            for (int index = 0; index < requestedUrls.Count; ++index)
            {
                bool matches = requestedUrls[index] == url;
                if (matches)
                {
                    ++count;
                }
            }

            return count;
        }

        /// <summary>通过反射读取 FileMgr 当前静态解析策略。</summary>
        /// <returns>当前策略；未注入时为 null。</returns>
        static IFileResolvePolicy GetFileResolvePolicy()
        {
            FieldInfo field = typeof(FileMgr).GetField(
                "s_ResolvePolicy",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            object value = field.GetValue(null);
            IFileResolvePolicy policy = value as IFileResolvePolicy;
            return policy;
        }
    }
}
