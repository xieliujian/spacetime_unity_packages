using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using ST.Core.Launch;
using ST.Core.ResourceHotUpdate;
using ST.Core.Table;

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
            Assert.AreEqual(2, snapshots.Count);
            Assert.AreEqual(ResourceHotUpdatePhase.ReloadingResources, snapshots[0].phase);
            Assert.AreEqual(ResourceHotUpdatePhase.Completed, snapshots[1].phase);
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

        /// <summary>没有资源更新结论时 ReloadRes 应直接完成。</summary>
        [Test]
        public void ReloadResSkipsWhenNoUpdatedOutcomeExists()
        {
            LaunchModule launchModule = new LaunchModule();
            ReloadResNode node = new ReloadResNode();

            node.Start();

            Assert.AreEqual(LaunchNodeState.Succeeded, node.state, node.error);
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
            FieldInfo field = typeof(ResourceModule).GetField(
                "s_Instance",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            field.SetValue(null, previousModule);
        }
    }
}
