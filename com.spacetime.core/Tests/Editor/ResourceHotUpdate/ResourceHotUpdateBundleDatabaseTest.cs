using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ST.Core.Launch;
using ST.Core.ResourceHotUpdate;
using UnityEngine;
using UnityEngine.TestTools;

namespace ST.Core.Tests
{
    /// <summary>
    /// 资源热更重载时 AssetBundle 依赖数据库初始化结果与启动节点失败收敛测试。
    /// </summary>
    public sealed class ResourceHotUpdateBundleDatabaseTest
    {
        /// <summary>测试创建的数据库相对路径。</summary>
        string m_DatabaseRelativePath;

        /// <summary>测试创建的数据库绝对路径。</summary>
        string m_DatabaseFullPath;

        /// <summary>测试前的资源模块实例。</summary>
        ResourceModule m_PreviousResourceModule;

        /// <summary>测试前的编辑器 Bundle 模式开关。</summary>
        bool m_PreviousUseAssetBundle;

        /// <summary>创建隔离数据库文件名并保存全局状态。</summary>
        [SetUp]
        public void SetUp()
        {
            m_DatabaseRelativePath = "assetbundledb_hotupdate_" + Guid.NewGuid().ToString("N") + ".txt";
            m_DatabaseFullPath = FilePath.persistentDataPath4Res + m_DatabaseRelativePath;
            m_PreviousResourceModule = ResourceModule.instance;
            m_PreviousUseAssetBundle = ResourceModule.useAssetBundle;
            FileMgr.SetResolvePolicy(null);
        }

        /// <summary>清理测试文件并恢复全局资源状态。</summary>
        [TearDown]
        public void TearDown()
        {
            FileMgr.SetResolvePolicy(null);
            ResourceModule.useAssetBundle = m_PreviousUseAssetBundle;
            bool exists = File.Exists(m_DatabaseFullPath);
            if (exists)
            {
                File.Delete(m_DatabaseFullPath);
            }

            ResourceModule currentModule = ResourceModule.instance;
            bool hasCurrentModule = currentModule != null;
            if (hasCurrentModule)
            {
                currentModule.DoClose();
            }

            RestoreResourceModule(m_PreviousResourceModule);
        }

        /// <summary>合法依赖数据库必须初始化成功并返回全部 Bundle 名称。</summary>
        [Test]
        public void AssetBundleLoadInitializesValidDatabase()
        {
            WriteDatabase("ui/login.assetbundle\t0\n");
            FakeFileResolvePolicy policy = CreatePolicyForDatabase();
            FileMgr.SetResolvePolicy(policy);
            FakeResourceConfig config = CreateConfig();
            FilePathHelper helper = new FilePathHelper(config);
            AssetBundleLoad loader = new AssetBundleLoad(helper, config);

            bool initialized = loader.DoInit();

            Assert.IsTrue(initialized, loader.initError);
            Assert.IsNotNull(loader.GetBundle("ui/login.assetbundle"));
            Assert.IsEmpty(loader.initError);
        }

        /// <summary>缺少依赖数据库时必须返回失败并保留明确错误。</summary>
        [Test]
        public void AssetBundleLoadFailsWhenDatabaseIsMissing()
        {
            FakeFileResolvePolicy policy = new FakeFileResolvePolicy();
            policy.isAuthoritative = true;
            policy.externalRelativePath = "absent-database.txt";
            FileMgr.SetResolvePolicy(policy);
            FakeResourceConfig config = CreateConfig();
            FilePathHelper helper = new FilePathHelper(config);
            AssetBundleLoad loader = new AssetBundleLoad(helper, config);
            LogAssert.Expect(LogType.Error, new Regex("AssetBundle 数据库"));

            bool initialized = loader.DoInit();

            Assert.IsFalse(initialized);
            StringAssert.Contains("AssetBundle 数据库", loader.initError);
        }

        /// <summary>重载期间数据库初始化失败时 ReloadRes 必须停留在失败终态。</summary>
        [Test]
        public void ReloadResFailsWhenResourceDatabaseInitializationFails()
        {
            FakeResourceConfig config = CreateConfig();
            FakeFileResolvePolicy policy = new FakeFileResolvePolicy();
            policy.isAuthoritative = true;
            policy.externalRelativePath = "absent-database.txt";
            FileMgr.SetResolvePolicy(policy);
            ResourceModule.useAssetBundle = true;
            ResourceModule resourceModule = new ResourceModule();
            resourceModule.SetConfig(config);
            LaunchModule launchModule = new LaunchModule();
            SetResourceOutcome(launchModule, ResourceHotUpdateOutcome.Updated);
            ReloadResNode node = new ReloadResNode();
            LogAssert.Expect(LogType.Error, new Regex("AssetBundle 数据库"));

            node.Start();

            Assert.AreEqual(LaunchNodeState.Failed, node.state);
            StringAssert.Contains("AssetBundle 数据库", node.error);
        }

        /// <summary>写入测试依赖数据库。</summary>
        /// <param name="content">UTF-8 数据库文本。</param>
        void WriteDatabase(string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(m_DatabaseFullPath));
            File.WriteAllText(m_DatabaseFullPath, content, new UTF8Encoding(false));
        }

        /// <summary>创建只命中外存测试数据库的权威策略。</summary>
        /// <returns>文件解析策略。</returns>
        FakeFileResolvePolicy CreatePolicyForDatabase()
        {
            FakeFileResolvePolicy policy = new FakeFileResolvePolicy();
            policy.isAuthoritative = true;
            policy.externalRelativePath = m_DatabaseRelativePath;
            return policy;
        }

        /// <summary>创建使用隔离数据库文件名的资源配置。</summary>
        /// <returns>资源配置。</returns>
        FakeResourceConfig CreateConfig()
        {
            FakeResourceConfig config = new FakeResourceConfig(string.Empty, m_DatabaseRelativePath);
            return config;
        }

        /// <summary>通过反射设置启动模块的资源更新结论。</summary>
        /// <param name="launchModule">目标启动模块。</param>
        /// <param name="outcome">待设置结论。</param>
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
            field.SetValue(launchModule, boxedSnapshot);
        }

        /// <summary>恢复测试前的资源模块全局实例。</summary>
        /// <param name="previousModule">之前的实例，可为空。</param>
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
