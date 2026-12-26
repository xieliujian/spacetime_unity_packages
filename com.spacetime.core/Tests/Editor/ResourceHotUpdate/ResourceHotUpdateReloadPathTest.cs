using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ST.Core.Launch;
using ST.Core.ResourceHotUpdate;
using ST.Core.Table;
using UnityEngine;
using UnityEngine.TestTools;

namespace ST.Core.Tests
{
    /// <summary>
    /// 热更成功后 AssetBundle 与配表通过 FileMgr 外存策略加载的测试。
    /// </summary>
    public sealed class ResourceHotUpdateReloadPathTest
    {
        /// <summary>测试创建的外存相对路径。</summary>
        string m_RelativePath;

        /// <summary>测试创建的外存文件绝对路径。</summary>
        string m_ExternalPath;

        /// <summary>创建独立相对路径并清理全局策略。</summary>
        [SetUp]
        public void SetUp()
        {

#if USE_TABLE_BYTES || FORCE_TABLE_BYTES_FILE
            m_RelativePath = "config/hotupdate_path_" + Guid.NewGuid().ToString("N") + ".bytes";
#else
            m_RelativePath = "config/hotupdate_path_" + Guid.NewGuid().ToString("N") + ".txt";
#endif

            m_ExternalPath = FilePath.persistentDataPath4Res + m_RelativePath;
            FileMgr.SetResolvePolicy(null);
        }

        /// <summary>删除测试外存文件和全局策略。</summary>
        [TearDown]
        public void TearDown()
        {
            FileMgr.SetResolvePolicy(null);
            bool exists = File.Exists(m_ExternalPath);
            if (exists)
            {
                File.Delete(m_ExternalPath);
            }

            string directory = Path.GetDirectoryName(m_ExternalPath);
            bool hasDirectory = !string.IsNullOrEmpty(directory) && Directory.Exists(directory);
            bool isEmptyDirectory = hasDirectory && Directory.GetFileSystemEntries(directory).Length == 0;
            if (isEmptyDirectory)
            {
                Directory.Delete(directory);
            }
        }

        /// <summary>Bundle 完整路径必须优先采用 FileMgr 权威清单中的外存路径。</summary>
        [Test]
        public void BundleFullPathUsesAuthoritativeExternalPolicy()
        {
            const string bundlePath = "ui/resource_test.assetbundle";
            FakeFileResolvePolicy policy = new FakeFileResolvePolicy();
            policy.isAuthoritative = true;
            policy.externalRelativePath = bundlePath;
            FileMgr.SetResolvePolicy(policy);
            FilePathHelper helper = new FilePathHelper(new FakeResourceConfig(string.Empty));

            string fullPath = helper.GetBundleFullPath(bundlePath);

            Assert.AreEqual(FilePath.persistentDataPath4Res + bundlePath, fullPath);
        }

        /// <summary>Bundle 未命中外存清单时必须回退 StreamingAssets 路径。</summary>
        [Test]
        public void BundleFullPathFallsBackToStreamingAssets()
        {
            const string bundlePath = "ui/missing_bundle.assetbundle";
            FakeFileResolvePolicy policy = new FakeFileResolvePolicy();
            policy.isAuthoritative = true;
            policy.externalRelativePath = "other.assetbundle";
            FileMgr.SetResolvePolicy(policy);
            FilePathHelper helper = new FilePathHelper(new FakeResourceConfig(string.Empty));

            string fullPath = helper.GetBundleFullPath(bundlePath);

            Assert.AreEqual(FilePath.streamingAssetsPath + bundlePath, fullPath);
        }

        /// <summary>配表路径必须优先命中外存清单。</summary>
        [Test]
        public void TablePathUsesAuthoritativeExternalPolicy()
        {
            string fileName = Path.GetFileNameWithoutExtension(m_RelativePath);
            FakeFileResolvePolicy policy = new FakeFileResolvePolicy();
            policy.isAuthoritative = true;
            policy.externalRelativePath = m_RelativePath;
            FileMgr.SetResolvePolicy(policy);
            TableModule tableModule = new TableModule();

            string fullPath = tableModule.GetTablePath(fileName);
            tableModule.DoClose();

            Assert.AreEqual(m_ExternalPath, fullPath);
        }

#if !USE_TABLE_BYTES && !FORCE_TABLE_BYTES_FILE
        /// <summary>ReloadAll 必须把已加载表重新入队，并读取更新后的外存内容。</summary>
        [Test]
        public void ReloadAllReadsModifiedExternalTable()
        {
            string fileName = Path.GetFileNameWithoutExtension(m_RelativePath);
            string directory = Path.GetDirectoryName(m_ExternalPath);
            Directory.CreateDirectory(directory);
            File.WriteAllText(m_ExternalPath, "first-value");
            FakeFileResolvePolicy policy = new FakeFileResolvePolicy();
            policy.isAuthoritative = true;
            policy.externalRelativePath = m_RelativePath;
            FileMgr.SetResolvePolicy(policy);
            TableModule tableModule = new TableModule();
            string parsedText = string.Empty;
            tableModule.RegisterTable(fileName, text => parsedText = text, null);

            tableModule.LoadAll();
            tableModule.DoUpdate();
            string firstText = parsedText;
            File.WriteAllText(m_ExternalPath, "second-value");
            tableModule.ReloadAll();
            tableModule.DoUpdate();
            string secondText = parsedText;
            tableModule.DoClose();

            Assert.AreEqual("first-value", firstText);
            Assert.AreEqual("second-value", secondText);
        }

        /// <summary>快照为 Updated 时 ReloadRes 应重新加载已登记配表。</summary>
        [Test]
        public void ReloadResReloadsRegisteredTableAfterUpdatedOutcome()
        {
            string fileName = Path.GetFileNameWithoutExtension(m_RelativePath);
            string directory = Path.GetDirectoryName(m_ExternalPath);
            Directory.CreateDirectory(directory);
            File.WriteAllText(m_ExternalPath, "reloaded-value");
            FakeFileResolvePolicy policy = new FakeFileResolvePolicy();
            policy.isAuthoritative = true;
            policy.externalRelativePath = m_RelativePath;
            FileMgr.SetResolvePolicy(policy);
            TableModule tableModule = new TableModule();
            string parsedText = string.Empty;
            tableModule.RegisterTable(fileName, text => parsedText = text, null);
            LaunchModule launchModule = new LaunchModule();
            SetResourceOutcome(launchModule, ResourceHotUpdateOutcome.Updated);
            List<ResourceHotUpdateSnapshot> snapshots = new List<ResourceHotUpdateSnapshot>();
            launchModule.resourceUpdateSnapshotChangedEvent.AddListener(snapshot => snapshots.Add(snapshot));
            ReloadResNode node = new ReloadResNode();

            node.Start();
            tableModule.DoUpdate();
            node.DoUpdate();

            Assert.AreEqual(LaunchNodeState.Succeeded, node.state, node.error);
            Assert.AreEqual("reloaded-value", parsedText);
            Assert.AreEqual(3, snapshots.Count);
            Assert.AreEqual(ResourceHotUpdatePhase.ReloadingResources, snapshots[0].phase);
            Assert.AreEqual(ResourceHotUpdatePhase.LoadingTables, snapshots[1].phase);
            Assert.AreEqual(ResourceHotUpdatePhase.Completed, snapshots[2].phase);
            tableModule.DoClose();
        }

        /// <summary>已有加载批次未收敛时必须拒绝重载，避免节点误报完成。</summary>
        [Test]
        public void ReloadResFailsWhenTableBatchIsStillLoading()
        {
            TableModule tableModule = new TableModule();
            tableModule.RegisterTable("still_loading_table", text => { }, null);
            tableModule.LoadAll();
            LaunchModule launchModule = new LaunchModule();
            SetResourceOutcome(launchModule, ResourceHotUpdateOutcome.Updated);
            List<ResourceHotUpdateSnapshot> snapshots = new List<ResourceHotUpdateSnapshot>();
            launchModule.resourceUpdateSnapshotChangedEvent.AddListener(snapshot => snapshots.Add(snapshot));
            ReloadResNode node = new ReloadResNode();

            LogAssert.Expect(LogType.Error, new Regex("ReloadRes 失败：数据表仍在加载"));
            node.Start();
            tableModule.DoClose();

            Assert.AreEqual(LaunchNodeState.Failed, node.state);
            StringAssert.Contains("数据表仍在加载", node.error);
            Assert.AreEqual(2, snapshots.Count);
            Assert.AreEqual(ResourceHotUpdatePhase.Failed, snapshots[1].phase);
            Assert.IsNotNull(snapshots[1].error);
        }
#endif

        /// <summary>ResourceModule 重建后必须复用 Lua 装饰器，避免加载结果被再次转换。</summary>
        [Test]
        public void ResourceModuleReinitializationKeepsSingleLuaDecorator()
        {
            ResourceModule previousModule = ResourceModule.instance;
            ResourceModule resourceModule = new ResourceModule();
            FakeResourceConfig config = new FakeResourceConfig(string.Empty);
            resourceModule.SetConfig(config);

            try
            {
                resourceModule.DoInit();
                resourceModule.DoClose();
                resourceModule.DoInit();

                FieldInfo field = typeof(ResourceModule).GetField(
                    "m_Decorators",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(field);
                ICollection decorators = field.GetValue(resourceModule) as ICollection;
                Assert.IsNotNull(decorators);
                Assert.AreEqual(1, decorators.Count);
            }
            finally
            {
                resourceModule.DoClose();
                RestoreResourceModule(previousModule);
            }
        }

        /// <summary>外部资源阶段完成重载后，音频模块才请求加载热更后的银行。</summary>
        [Test]
        public void ReloadResReloadsAudioBanksAfterResourceUpdate()
        {
            RecordingAudioBackend backend = new RecordingAudioBackend();
            AudioModule audioModule = new AudioModule(backend, true);
            audioModule.DeferBankLoadUntilExternalResourceBootstrap();
            audioModule.DoInit();
            LaunchModule launchModule = new LaunchModule();
            SetResourceOutcome(launchModule, ResourceHotUpdateOutcome.Updated);
            ReloadResNode node = new ReloadResNode();

            try
            {
                Assert.AreEqual(0, backend.loadedPaths.Count);
                node.Start();
                Assert.AreEqual(LaunchNodeState.Succeeded, node.state, node.error);
                Assert.AreEqual(1, backend.loadedPaths.Count);
                Assert.AreEqual("audio/UI_01.bank", backend.loadedPaths[0]);
            }
            finally
            {
                audioModule.DoClose();
            }
        }

        /// <summary>微信等无包内基线平台必须先登记等待外部资源，再由 Update 后的显式初始化读取外存数据库。</summary>
        [Test]
        public void ResourceModuleDeferredInitializationWaitsForExplicitBootstrapCall()
        {
            ResourceModule previousModule = ResourceModule.instance;
            bool previousUseAssetBundle = ResourceModule.useAssetBundle;
            ResourceModule resourceModule = new ResourceModule();
            resourceModule.SetConfig(new FakeResourceConfig(string.Empty));

            try
            {
                ResourceModule.useAssetBundle = false;
                resourceModule.DeferInitializationUntilExternalResourceBootstrap();
                resourceModule.DoInit();

                Assert.IsFalse(resourceModule.isInitialized);
                Assert.IsTrue(resourceModule.isAwaitingExternalResourceBootstrap);
                Assert.IsFalse(resourceModule.hasInitError);
                Assert.IsEmpty(resourceModule.initError);
                Assert.IsNull(resourceModule.LoadResourceSync(
                    "depend/shader_ui.assetbundle",
                    "ShaderContainer",
                    string.Empty,
                    ResourceType.GameObject));

                resourceModule.DoInit();

                Assert.IsTrue(resourceModule.isInitialized);
                Assert.IsFalse(resourceModule.isAwaitingExternalResourceBootstrap);
                Assert.IsFalse(resourceModule.hasInitError);
            }
            finally
            {
                ResourceModule.useAssetBundle = previousUseAssetBundle;
                resourceModule.DoClose();
                RestoreResourceModule(previousModule);
            }
        }

        /// <summary>只有提供器声明没有包内资源基线时，GameWorld 才延迟资源模块初始化。</summary>
        [Test]
        public void GameWorldDefersResourceInitializationForExternalOnlyProvider()
        {
            ResourceModule previousModule = ResourceModule.instance;
            ResourceModule resourceModule = new ResourceModule();
            resourceModule.SetConfig(new FakeResourceConfig(string.Empty));
            LaunchModule launchModule = new LaunchModule();
            launchModule.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(false, null, false));
            List<ILogicModule> modules = new List<ILogicModule>(2);
            modules.Add(resourceModule);
            modules.Add(launchModule);
            GameWorld gameWorld = new GameWorld();

            try
            {
                gameWorld.DoInit(modules);

                Assert.IsTrue(resourceModule.isAwaitingExternalResourceBootstrap);
                Assert.IsFalse(resourceModule.isInitialized);
            }
            finally
            {
                gameWorld.DoClose();
                RestoreResourceModule(previousModule);
            }
        }

        /// <summary>Android、iOS 等带包内基线的提供器必须保持 GameWorld 启动时立即初始化资源模块。</summary>
        [Test]
        public void GameWorldKeepsImmediateResourceInitializationForInternalBaselineProvider()
        {
            ResourceModule previousModule = ResourceModule.instance;
            bool previousUseAssetBundle = ResourceModule.useAssetBundle;
            ResourceModule resourceModule = new ResourceModule();
            resourceModule.SetConfig(new FakeResourceConfig(string.Empty));
            LaunchModule launchModule = new LaunchModule();
            launchModule.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(false, null, true));
            List<ILogicModule> modules = new List<ILogicModule>(2);
            modules.Add(resourceModule);
            modules.Add(launchModule);
            GameWorld gameWorld = new GameWorld();

            try
            {
                ResourceModule.useAssetBundle = false;
                gameWorld.DoInit(modules);

                Assert.IsFalse(resourceModule.isAwaitingExternalResourceBootstrap);
                Assert.IsTrue(resourceModule.isInitialized);
            }
            finally
            {
                ResourceModule.useAssetBundle = previousUseAssetBundle;
                gameWorld.DoClose();
                RestoreResourceModule(previousModule);
            }
        }

        /// <summary>等待外部资源基线时初始 TableLoad 必须跳过，避免读取尚不存在的 StreamingAssets 配表。</summary>
        [Test]
        public void TableLoadSkipsWhenResourceAwaitsExternalBootstrap()
        {
            ResourceModule previousModule = ResourceModule.instance;
            TableModule previousTableModule = TableModule.S;
            bool previousUseAssetBundle = ResourceModule.useAssetBundle;
            ResourceModule resourceModule = new ResourceModule();
            resourceModule.SetConfig(new FakeResourceConfig(string.Empty));
            TableModule tableModule = new TableModule();
            const string missingTable = "deferred_bootstrap_missing_table";
            tableModule.RegisterTable(missingTable, text => { }, null);
            TableLoadNode node = new TableLoadNode();

            try
            {
                ResourceModule.useAssetBundle = false;
                resourceModule.DeferInitializationUntilExternalResourceBootstrap();
                resourceModule.DoInit();

                node.Start();

                Assert.AreEqual(LaunchNodeState.Succeeded, node.state, node.error);
                Assert.IsFalse(tableModule.isLoading);
                Assert.IsFalse(tableModule.IsLoaded(missingTable));
            }
            finally
            {
                ResourceModule.useAssetBundle = previousUseAssetBundle;
                tableModule.DoClose();
                resourceModule.DoClose();
                RestoreResourceModule(previousModule);
                RestoreTableModule(previousTableModule);
            }
        }

#if !USE_TABLE_BYTES && !FORCE_TABLE_BYTES_FILE
        /// <summary>微信二次启动为 UpToDate 时仍须初始化延迟的资源模块并首次加载已登记配表。</summary>
        [Test]
        public void ReloadResInitializesDeferredResourcesAndLoadsTablesOnUpToDate()
        {
            string fileName = Path.GetFileNameWithoutExtension(m_RelativePath);
            string directory = Path.GetDirectoryName(m_ExternalPath);
            Directory.CreateDirectory(directory);
            File.WriteAllText(m_ExternalPath, "bootstrap-value");
            FakeFileResolvePolicy policy = new FakeFileResolvePolicy();
            policy.isAuthoritative = true;
            policy.externalRelativePath = m_RelativePath;
            FileMgr.SetResolvePolicy(policy);

            ResourceModule previousModule = ResourceModule.instance;
            TableModule previousTableModule = TableModule.S;
            bool previousUseAssetBundle = ResourceModule.useAssetBundle;
            ResourceModule resourceModule = new ResourceModule();
            resourceModule.SetConfig(new FakeResourceConfig(string.Empty));
            TableModule tableModule = new TableModule();
            string parsedText = string.Empty;
            tableModule.RegisterTable(fileName, text => parsedText = text, null);
            LaunchModule launchModule = new LaunchModule();
            SetResourceOutcome(launchModule, ResourceHotUpdateOutcome.UpToDate);
            List<ResourceHotUpdateSnapshot> snapshots = new List<ResourceHotUpdateSnapshot>();
            launchModule.resourceUpdateSnapshotChangedEvent.AddListener(snapshot => snapshots.Add(snapshot));
            ReloadResNode node = new ReloadResNode();

            try
            {
                ResourceModule.useAssetBundle = false;
                resourceModule.DeferInitializationUntilExternalResourceBootstrap();
                resourceModule.DoInit();

                node.Start();

                Assert.AreEqual(LaunchNodeState.Running, node.state, node.error);
                Assert.IsTrue(resourceModule.isInitialized);
                Assert.IsFalse(resourceModule.isAwaitingExternalResourceBootstrap);

                tableModule.DoUpdate();
                node.DoUpdate();

                Assert.AreEqual(LaunchNodeState.Succeeded, node.state, node.error);
                Assert.AreEqual("bootstrap-value", parsedText);
                Assert.IsTrue(tableModule.IsLoaded(fileName));
                Assert.GreaterOrEqual(snapshots.Count, 2);
                Assert.AreEqual(ResourceHotUpdatePhase.ReloadingResources, snapshots[0].phase);
                Assert.AreEqual(ResourceHotUpdatePhase.Completed, snapshots[snapshots.Count - 1].phase);
            }
            finally
            {
                ResourceModule.useAssetBundle = previousUseAssetBundle;
                tableModule.DoClose();
                resourceModule.DoClose();
                RestoreResourceModule(previousModule);
                RestoreTableModule(previousTableModule);
            }
        }
#endif

        /// <summary>没有资源更新结论时 ReloadRes 应直接完成。</summary>
        [Test]
        public void ReloadResSkipsWhenNoUpdatedOutcomeExists()
        {
            LaunchModule launchModule = new LaunchModule();
            ReloadResNode node = new ReloadResNode();

            node.Start();

            Assert.AreEqual(LaunchNodeState.Succeeded, node.state, node.error);
        }

        /// <summary>记录银行加载请求，用于确认热更重载节点的调用来源。</summary>
        sealed class RecordingAudioBackend : IAudioBackend
        {
            /// <summary>按请求顺序记录银行逻辑路径。</summary>
            public readonly List<string> loadedPaths = new List<string>();

            /// <summary>记录请求但不完成，便于只验证重载入口是否发起首笔加载。</summary>
            public bool LoadBank(string bankPath, bool loadSamples)
            {
                return false;
            }

            /// <summary>记录微信异步加载请求但不完成。</summary>
            public void LoadBankAsync(string resourcePath, bool loadSamples, Action<bool> onCompleted)
            {
                loadedPaths.Add(resourcePath);
            }

            /// <summary>播放接口在路径加载测试中不产生副作用。</summary>
            public bool PlayUISound(AudioID audioID, string eventPath, float volume)
            {
                return false;
            }

            /// <summary>播放接口在路径加载测试中不产生副作用。</summary>
            public bool PlayEffectSound(string eventPath, float volume)
            {
                return false;
            }

            /// <summary>返回空的监听对象以免测试加载场景资源。</summary>
            public GameObject CreateListener()
            {
                return null;
            }

            /// <summary>银行请求由测试对象持有，无需释放外部资源。</summary>
            public void Release()
            {
            }
        }

        /// <summary>通过反射设置启动模块的资源更新结论。</summary>
        /// <param name="launchModule">目标启动模块。</param>
        /// <param name="outcome">要设置的结论。</param>
        static void SetResourceOutcome(LaunchModule launchModule, ResourceHotUpdateOutcome outcome)
        {
            FieldInfo field = typeof(LaunchModule).GetField(
                "m_ResourceUpdateSnapshot",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            object boxedSnapshot = default(ResourceHotUpdateSnapshot);
            PropertyInfo outcomeProperty = typeof(ResourceHotUpdateSnapshot).GetProperty("outcome");
            Assert.IsNotNull(outcomeProperty);
            outcomeProperty.SetValue(boxedSnapshot, outcome);
            PropertyInfo phaseProperty = typeof(ResourceHotUpdateSnapshot).GetProperty("phase");
            Assert.IsNotNull(phaseProperty);
            phaseProperty.SetValue(boxedSnapshot, ResourceHotUpdatePhase.Completed);
            field.SetValue(launchModule, boxedSnapshot);
        }

        /// <summary>恢复测试开始前的资源模块全局实例，防止反射测试污染其他用例。</summary>
        /// <param name="previousModule">测试开始前的实例，可为空。</param>
        static void RestoreResourceModule(ResourceModule previousModule)
        {
            RestoreStaticInstance(typeof(ResourceModule), "s_Instance", previousModule);
        }

        /// <summary>恢复测试开始前的数据表模块全局实例。</summary>
        /// <param name="previousModule">测试开始前的实例，可为空。</param>
        static void RestoreTableModule(TableModule previousModule)
        {
            RestoreStaticInstance(typeof(TableModule), "s_Instance", previousModule);
        }

        /// <summary>通过反射恢复指定类型的静态单例字段。</summary>
        /// <param name="type">声明静态字段的类型。</param>
        /// <param name="fieldName">字段名称。</param>
        /// <param name="value">要恢复的实例，可为空。</param>
        static void RestoreStaticInstance(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(
                fieldName,
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            field.SetValue(null, value);
        }
    }
}
