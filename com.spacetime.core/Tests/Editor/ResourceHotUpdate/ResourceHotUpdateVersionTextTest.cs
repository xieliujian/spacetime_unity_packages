using System.Reflection;
using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 登录面板与热更下载面板共用的资源版本文本格式测试。
    /// </summary>
    public sealed class ResourceHotUpdateVersionTextTest
    {
        /// <summary>热更未启用时只保留客户端版本，与 Editor 现状一致。</summary>
        [Test]
        public void FormatWithoutHotUpdateKeepsClientVersionOnly()
        {
            ResourceHotUpdateSnapshot snapshot = CreateSnapshot(13, 14, 15);
            string text = ResourceHotUpdateVersionText.Format("v0.0.1", false, snapshot);

            Assert.AreEqual("v0.0.1", text);
        }

        /// <summary>热更启用时按 客户端版本 加 两空格 加资源版本 拼接，待更新版本追加 sr 后缀。</summary>
        [Test]
        public void FormatWithHotUpdateCombinesClientAndResourceVersion()
        {
            ResourceHotUpdateSnapshot pendingSnapshot = CreateSnapshot(13, 14, 15);
            ResourceHotUpdateSnapshot settledSnapshot = CreateSnapshot(13, 15, 15);
            string pendingText = ResourceHotUpdateVersionText.Format("v0.0.1", true, pendingSnapshot);
            string settledText = ResourceHotUpdateVersionText.Format("v0.0.1", true, settledSnapshot);

            Assert.AreEqual("v0.0.1  r13-14 sr:15", pendingText);
            Assert.AreEqual("v0.0.1  r13-15", settledText);
        }

        /// <summary>快照还没有任何资源版本时，即使启用热更也只显示客户端版本。</summary>
        [Test]
        public void FormatWithEmptySnapshotKeepsClientVersionOnly()
        {
            ResourceHotUpdateSnapshot snapshot = new ResourceHotUpdateSnapshot();
            string text = ResourceHotUpdateVersionText.Format("v0.0.1", true, snapshot);

            Assert.AreEqual("v0.0.1", text);
        }

        /// <summary>客户端版本文本为空时回落到占位版本。</summary>
        [Test]
        public void FormatWithNullClientVersionFallsBackToPlaceholder()
        {
            ResourceHotUpdateSnapshot snapshot = new ResourceHotUpdateSnapshot();
            string text = ResourceHotUpdateVersionText.Format(null, true, snapshot);

            Assert.AreEqual("v0.0.0", text);
        }

        /// <summary>包内版本与当前生效版本按 r包内-生效 格式显示。</summary>
        [Test]
        public void FormatResourceVersionShowsPackageAndActive()
        {
            string text = ResourceHotUpdateVersionText.FormatResourceVersion(13, 14, 0);

            Assert.AreEqual("r13-14", text);
        }

        /// <summary>服务器目标版本与当前生效版本不同时追加 sr:目标版本，且不带小数。</summary>
        [Test]
        public void FormatResourceVersionAppendsPendingTarget()
        {
            string text = ResourceHotUpdateVersionText.FormatResourceVersion(13, 14, 15);

            Assert.AreEqual("r13-14 sr:15", text);
        }

        /// <summary>目标版本等于当前生效版本时说明已经更新到位，不再追加 sr 后缀。</summary>
        [Test]
        public void FormatResourceVersionSkipsSuffixWhenTargetIsActive()
        {
            string text = ResourceHotUpdateVersionText.FormatResourceVersion(13, 15, 15);

            Assert.AreEqual("r13-15", text);
        }

        /// <summary>首次安装尚未更新时包内版本与生效版本相同。</summary>
        [Test]
        public void FormatResourceVersionShowsSameVersionOnFirstInstall()
        {
            string text = ResourceHotUpdateVersionText.FormatResourceVersion(13, 13, 0);

            Assert.AreEqual("r13-13", text);
        }

        /// <summary>快照里没有任何资源版本数据时不输出资源版本片段。</summary>
        [Test]
        public void FormatResourceVersionReturnsEmptyWithoutVersionData()
        {
            string text = ResourceHotUpdateVersionText.FormatResourceVersion(0, 0, 0);

            Assert.AreEqual(string.Empty, text);
        }

        /// <summary>iOS Debug 空基线测试包的包内版本为 0 时照常显示，并保留目标版本提示。</summary>
        [Test]
        public void FormatResourceVersionKeepsZeroPackageBaseline()
        {
            string pendingText = ResourceHotUpdateVersionText.FormatResourceVersion(0, 0, 15);
            string completedText = ResourceHotUpdateVersionText.FormatResourceVersion(0, 15, 15);

            Assert.AreEqual("r0-0 sr:15", pendingText);
            Assert.AreEqual("r0-15", completedText);
        }

        /// <summary>客户端版本号为空时回落到占位版本，非空时补 v 前缀。</summary>
        [Test]
        public void FormatClientVersionHandlesEmptyAndValue()
        {
            string emptyText = ResourceHotUpdateVersionText.FormatClientVersion(string.Empty);
            string valueText = ResourceHotUpdateVersionText.FormatClientVersion("0.0.1");

            Assert.AreEqual("v0.0.0", emptyText);
            Assert.AreEqual("v0.0.1", valueText);
        }

        /// <summary>构造测试用快照；快照版本属性只有程序集内部可写，这里写入装箱后的结构体副本。</summary>
        /// <param name="packageVersion">包内资源基线版本。</param>
        /// <param name="activeVersion">当前生效资源版本。</param>
        /// <param name="targetVersion">服务端目标资源版本。</param>
        /// <returns>带指定版本号的资源更新快照。</returns>
        static ResourceHotUpdateSnapshot CreateSnapshot(int packageVersion, int activeVersion, int targetVersion)
        {
            ResourceHotUpdateSnapshot snapshot = new ResourceHotUpdateSnapshot();
            object boxedSnapshot = snapshot;
            SetSnapshotVersion(boxedSnapshot, "packageVersion", packageVersion);
            SetSnapshotVersion(boxedSnapshot, "activeVersion", activeVersion);
            SetSnapshotVersion(boxedSnapshot, "targetVersion", targetVersion);
            snapshot = (ResourceHotUpdateSnapshot)boxedSnapshot;
            return snapshot;
        }

        /// <summary>通过反射写入快照的 internal set 版本属性。</summary>
        /// <param name="boxedSnapshot">装箱后的快照实例。</param>
        /// <param name="propertyName">快照版本属性名。</param>
        /// <param name="value">写入的版本号。</param>
        static void SetSnapshotVersion(object boxedSnapshot, string propertyName, int value)
        {
            PropertyInfo property = typeof(ResourceHotUpdateSnapshot).GetProperty(propertyName);
            Assert.IsNotNull(property, propertyName);
            property.SetValue(boxedSnapshot, value);
        }
    }
}