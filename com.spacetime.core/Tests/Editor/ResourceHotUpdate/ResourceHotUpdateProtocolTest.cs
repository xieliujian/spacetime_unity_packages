using System;
using System.IO;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// VersionEntry、六字段清单、ZIP 与 URL 组合的严格协议测试。
    /// </summary>
    public sealed class ResourceHotUpdateProtocolTest
    {
        /// <summary>合法入口 JSON 应完整解析出四个字段。</summary>
        [Test]
        public void ParseVersionEntryAcceptsCurrentProtocol()
        {
            string json = "{\"file_list_base_url\":\"http://192.168.5.62:8090/hotupdate/android\"," +
                "\"schema_version\":1,\"encoding\":\"utf-8\",\"file_list_no\":101}";
            bool parsed = ResourceHotUpdateProtocol.TryParseVersionEntry(
                Encoding.UTF8.GetBytes(json),
                out ResourceVersionEntry entry,
                out ResourceHotUpdateError error);

            Assert.IsTrue(parsed, error == null ? string.Empty : error.message);
            Assert.AreEqual("utf-8", entry.encoding);
            Assert.AreEqual("http://192.168.5.62:8090/hotupdate/android", entry.fileListBaseUrl);
            Assert.AreEqual(101, entry.fileListNo);
            Assert.AreEqual(1, entry.schemaVersion);
        }

        /// <summary>入口出现重复、未知、错误类型、错误版本和尾随数据时必须拒绝。</summary>
        [Test]
        public void ParseVersionEntryRejectsInvalidPayloads()
        {
            string valid = "{\"encoding\":\"utf-8\",\"file_list_base_url\":\"http://host/hotupdate/android\"," +
                "\"file_list_no\":2,\"schema_version\":1}";
            byte[] bomPayload = new byte[] { 0xEF, 0xBB, 0xBF, (byte)'{', (byte)'}' };
            string[] invalidPayloads =
            {
                string.Empty,
                "[]",
                "{\"encoding\":\"utf-8\",\"encoding\":\"utf-8\",\"file_list_base_url\":\"http://host/a\"," +
                    "\"file_list_no\":2,\"schema_version\":1}",
                "{\"encoding\":\"utf-8\",\"file_list_base_url\":\"http://host/a\"," +
                    "\"file_list_no\":2,\"schema_version\":1,\"extra\":1}",
                "{\"encoding\":\"utf-8\",\"file_list_base_url\":\"http://host/a\"," +
                    "\"file_list_no\":2,\"schema_version\":2}",
                "{\"encoding\":\"utf-8\",\"file_list_base_url\":\"http://host/a\"," +
                    "\"file_list_no\":2.0,\"schema_version\":1}",
                "{\"encoding\":\"utf-8\",\"file_list_base_url\":\"http://host/a\"," +
                    "\"file_list_no\":0,\"schema_version\":1}",
                "{\"encoding\":\"utf-8\",\"file_list_base_url\":\"ftp://host/a\"," +
                    "\"file_list_no\":2,\"schema_version\":1}",
                "{\"encoding\":\"utf-8\",\"file_list_base_url\":\"http://host/a?token=x\"," +
                    "\"file_list_no\":2,\"schema_version\":1}",
                valid + "{}",
            };
            for (int index = 0; index < invalidPayloads.Length; ++index)
            {
                bool parsed = ResourceHotUpdateProtocol.TryParseVersionEntry(
                    Encoding.UTF8.GetBytes(invalidPayloads[index]),
                    out ResourceVersionEntry entry,
                    out ResourceHotUpdateError error);

                Assert.IsFalse(parsed, "invalid payload index " + index);
                Assert.IsNotNull(error);
                Assert.IsNull(entry);
            }

            bool bomParsed = ResourceHotUpdateProtocol.TryParseVersionEntry(bomPayload, out _, out _);
            Assert.IsFalse(bomParsed);

            byte[] invalidUtf8 = new byte[] { (byte)'{', 0xFF, (byte)'}' };
            bool invalidUtf8Parsed = ResourceHotUpdateProtocol.TryParseVersionEntry(invalidUtf8, out _, out _);
            Assert.IsFalse(invalidUtf8Parsed);
        }

        /// <summary>完整清单应接受引用历史版本目录的增量和压缩记录。</summary>
        [Test]
        public void ParseServerManifestAcceptsIncrementalAndCompressedRows()
        {
            string changed = ResourceHotUpdateTestData.CreateRow(
                "config/item.txt",
                2,
                ResourceHotUpdateTestData.s_ContentA,
                true,
                120);
            string unchanged = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentB);
            string manifestText = string.Join("\n", new[] { changed, unchanged }) + "\n";
            byte[] bytes = Encoding.UTF8.GetBytes(manifestText);

            bool parsed = ResourceHotUpdateProtocol.TryParseServerManifest(
                bytes,
                2,
                out ResourceServerManifest manifest,
                out ResourceHotUpdateError error);

            Assert.IsTrue(parsed, error == null ? string.Empty : error.message);
            Assert.AreEqual(2, manifest.fileListNo);
            Assert.AreEqual(2, manifest.files.count);
            Assert.IsTrue(manifest.files.TryGet("config/item.txt", out ResourceFileInfo item));
            Assert.IsTrue(item.isCompressed);
            Assert.AreEqual(2, item.fileVersion);
            Assert.IsTrue(manifest.files.TryGet("ui/login.assetbundle", out ResourceFileInfo login));
            Assert.IsFalse(login.isCompressed);
            Assert.AreEqual(1, login.fileVersion);
        }

        /// <summary>坏列、错误换行、版本越界、非零分包和错误 URL 必须整份拒绝。</summary>
        [Test]
        public void ParseServerManifestRejectsProtocolViolations()
        {
            string valid = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentA);
            string duplicateObjectOne = ResourceHotUpdateTestData.CreateRow(
                "assetbundledb_x.txt",
                2,
                ResourceHotUpdateTestData.s_ContentA,
                true);
            string duplicateObjectTwo = ResourceHotUpdateTestData.CreateRow(
                "assetbundledb_x.txt.zip",
                2,
                ResourceHotUpdateTestData.s_ContentB,
                false);
            string[] invalidManifests =
            {
                string.Join("\n", new[] { valid, valid }) + "\n",
                valid.Replace("\t0", "\t1") + "\n",
                valid.Replace("version_2/ui/login.assetbundle", "version_1/ui/login.assetbundle") + "\n",
                valid.Replace("ui/login.assetbundle", "../login.assetbundle") + "\n",
                valid.Replace("ui/login.assetbundle", "/ui/login.assetbundle") + "\n",
                valid.Replace("ui/login.assetbundle", "ui\\login.assetbundle") + "\n",
                string.Join("\n", new[] { duplicateObjectOne, duplicateObjectTwo }) + "\n",
                valid + "\r\n",
                valid,
                valid.Replace("\t2\t", "\t3\t") + "\n",
                ResourceHotUpdateTestData.CreateRow(
                    "WritingBin.txt",
                    2,
                    ResourceHotUpdateTestData.s_ContentA) + "\n",
                ResourceHotUpdateTestData.CreateRow(
                    "external_file_list.txt/ui.assetbundle",
                    2,
                    ResourceHotUpdateTestData.s_ContentA) + "\n",
                ResourceHotUpdateTestData.CreateRow(
                    "hotupdate_active_version.txt",
                    2,
                    ResourceHotUpdateTestData.s_ContentA) + "\n",
                ResourceHotUpdateTestData.CreateRow(
                    "ui/login.hotupdate.install.tmp",
                    2,
                    ResourceHotUpdateTestData.s_ContentA) + "\n",
            };
            for (int index = 0; index < invalidManifests.Length; ++index)
            {
                bool parsed = ResourceHotUpdateProtocol.TryParseServerManifest(
                    Encoding.UTF8.GetBytes(invalidManifests[index]),
                    2,
                    out ResourceServerManifest manifest,
                    out ResourceHotUpdateError error);

                Assert.IsFalse(parsed, "invalid manifest index " + index);
                Assert.IsNotNull(error);
                Assert.IsNull(manifest);
            }

            string[] fields = valid.Split('\t');
            fields[2] = "99999999999";
            string overflowManifest = string.Join("\t", fields) + "\n";
            byte[] bomManifest = new byte[] { 0xEF, 0xBB, 0xBF };
            string validLine = valid + "\n";
            byte[] bomAndValid = new byte[bomManifest.Length + Encoding.UTF8.GetByteCount(validLine)];
            Array.Copy(bomManifest, 0, bomAndValid, 0, bomManifest.Length);
            byte[] validRowBytes = Encoding.UTF8.GetBytes(validLine);
            Array.Copy(validRowBytes, 0, bomAndValid, bomManifest.Length, validRowBytes.Length);
            string uppercaseMd5 = valid.Replace(
                ResourceHotUpdateTestData.ComputeMd5(ResourceHotUpdateTestData.s_ContentA),
                ResourceHotUpdateTestData.ComputeMd5(ResourceHotUpdateTestData.s_ContentA).ToUpperInvariant()) + "\n";
            byte[][] extraInvalidManifests =
            {
                Encoding.UTF8.GetBytes(overflowManifest),
                bomAndValid,
                Encoding.UTF8.GetBytes(uppercaseMd5),
            };
            for (int index = 0; index < extraInvalidManifests.Length; ++index)
            {
                bool parsed = ResourceHotUpdateProtocol.TryParseServerManifest(
                    extraInvalidManifests[index],
                    2,
                    out ResourceServerManifest manifest,
                    out ResourceHotUpdateError error);
                Assert.IsFalse(parsed, "extra invalid manifest index " + index);
                Assert.IsNotNull(error);
                Assert.IsNull(manifest);
            }
        }

        /// <summary>Unicode 逻辑路径必须匹配发布器规则生成的大写百分号编码 URL。</summary>
        [Test]
        public void ParseServerManifestAcceptsUnicodeLogicalPathEncoding()
        {
            string md5 = ResourceHotUpdateTestData.ComputeMd5(ResourceHotUpdateTestData.s_ContentA);
            string row = string.Format(
                CultureInfo.InvariantCulture,
                "ui/测试 资源.assetbundle\t1\t11\t{0}\t{1}\t0\n",
                md5,
                "version_1/ui/%E6%B5%8B%E8%AF%95%20%E8%B5%84%E6%BA%90.assetbundle");

            bool parsed = ResourceHotUpdateProtocol.TryParseServerManifest(
                Encoding.UTF8.GetBytes(row),
                1,
                out ResourceServerManifest manifest,
                out ResourceHotUpdateError error);

            Assert.IsTrue(parsed, error == null ? string.Empty : error.message);
            Assert.IsTrue(manifest.files.TryGet("ui/测试 资源.assetbundle", out ResourceFileInfo fileInfo));
            Assert.IsFalse(fileInfo.isCompressed);
        }

        /// <summary>外存追加日志允许同名记录，按最后出现的完整记录生效。</summary>
        [Test]
        public void ParseExternalListUsesLastRecordForDuplicateName()
        {
            string first = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            string second = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentB);
            string externalLogText = string.Join("\n", new[] { first, second }) + "\n";
            byte[] bytes = Encoding.UTF8.GetBytes(externalLogText);

            bool parsed = ResourceHotUpdateProtocol.TryParseExternalFileList(
                bytes,
                out ResourceFileList files,
                out ResourceHotUpdateError error);

            Assert.IsTrue(parsed, error == null ? string.Empty : error.message);
            Assert.AreEqual(1, files.count);
            Assert.IsTrue(files.TryGet("ui/login.assetbundle", out ResourceFileInfo fileInfo));
            Assert.AreEqual(2, fileInfo.fileVersion);
            string expectedMd5 = ResourceHotUpdateTestData.ComputeMd5(ResourceHotUpdateTestData.s_ContentB);
            Assert.AreEqual(expectedMd5, fileInfo.fileMd5);
        }

        /// <summary>清单序列化应稳定排序并可被协议解析器原样恢复。</summary>
        [Test]
        public void SerializeFileListSortsAndRoundTrips()
        {
            string zRow = ResourceHotUpdateTestData.CreateRow(
                "z/last.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentA);
            string aRow = ResourceHotUpdateTestData.CreateRow(
                "a/first.assetbundle",
                1,
                ResourceHotUpdateTestData.s_ContentB);
            ResourceFileList files = ResourceHotUpdateTestData.CreateFileList(zRow, aRow);

            bool serialized = ResourceHotUpdateProtocol.TrySerializeFileList(
                files,
                true,
                out byte[] data,
                out ResourceHotUpdateError serializeError);
            bool parsed = ResourceHotUpdateProtocol.TryParseInternalFileList(
                data,
                out ResourceFileList roundTrip,
                out ResourceHotUpdateError parseError);

            Assert.IsTrue(serialized, serializeError == null ? string.Empty : serializeError.message);
            Assert.IsTrue(parsed, parseError == null ? string.Empty : parseError.message);
            Assert.AreEqual("a/first.assetbundle", roundTrip.files[0].name);
            Assert.AreEqual("z/last.assetbundle", roundTrip.files[1].name);
        }

        /// <summary>清单 ZIP 必须只包含 file_list.txt 且版本与入口一致。</summary>
        [Test]
        public void ParseManifestZipAcceptsSingleMemberAndRejectsInvalidArchive()
        {
            string row = ResourceHotUpdateTestData.CreateRow(
                "ui/login.assetbundle",
                2,
                ResourceHotUpdateTestData.s_ContentA);
            byte[] manifestBytes = Encoding.UTF8.GetBytes(row + "\n");
            byte[] validZip = CreateZip(new[] { "file_list.txt" }, new[] { manifestBytes });
            byte[] wrongNameZip = CreateZip(new[] { "other.txt" }, new[] { manifestBytes });
            byte[] multiMemberZip = CreateZip(
                new[] { "file_list.txt", "extra.txt" },
                new[] { manifestBytes, new byte[] { 1 } });

            bool parsed = ResourceHotUpdateProtocol.TryParseManifestZip(
                validZip,
                2,
                out ResourceServerManifest manifest,
                out ResourceHotUpdateError error);
            bool wrongParsed = ResourceHotUpdateProtocol.TryParseManifestZip(wrongNameZip, 2, out _, out _);
            bool multiParsed = ResourceHotUpdateProtocol.TryParseManifestZip(multiMemberZip, 2, out _, out _);

            Assert.IsTrue(parsed, error == null ? string.Empty : error.message);
            Assert.AreEqual(1, manifest.files.count);
            Assert.IsFalse(wrongParsed);
            Assert.IsFalse(multiParsed);
        }

        /// <summary>入口和资源相对 URL 应组合成客户端最终下载地址。</summary>
        [Test]
        public void BuildFileUrlCombinesEntryAndRelativeObjectUrl()
        {
            string json = string.Join(
                string.Empty,
                new[]
                {
                    "{\"encoding\":\"utf-8\",",
                    "\"file_list_base_url\":\"http://192.168.5.62:8090/hotupdate/android/\",",
                    "\"file_list_no\":2,\"schema_version\":1}",
                });
            Assert.IsTrue(ResourceHotUpdateProtocol.TryParseVersionEntry(
                Encoding.UTF8.GetBytes(json),
                out ResourceVersionEntry entry,
                out _));
            ResourceFileInfo fileInfo = ResourceHotUpdateTestData.CreateFileInfo(
                "config/item.txt",
                2,
                ResourceHotUpdateTestData.s_ContentA,
                true,
                12);

            bool built = ResourceHotUpdateProtocol.TryBuildFileUrl(
                entry,
                fileInfo,
                out string url,
                out ResourceHotUpdateError error);

            Assert.IsTrue(built, error == null ? string.Empty : error.message);
            Assert.AreEqual("http://192.168.5.62:8090/hotupdate/android/version_2/config/item.txt.zip", url);
        }

        /// <summary>创建测试用 ZIP 字节。</summary>
        /// <param name="memberNames">成员名称数组。</param>
        /// <param name="contents">对应成员内容数组。</param>
        /// <returns>ZIP 字节。</returns>
        static byte[] CreateZip(string[] memberNames, byte[][] contents)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
                {
                    for (int index = 0; index < memberNames.Length; ++index)
                    {
                        ZipArchiveEntry entry = archive.CreateEntry(memberNames[index]);
                        using (Stream entryStream = entry.Open())
                        {
                            entryStream.Write(contents[index], 0, contents[index].Length);
                        }
                    }
                }

                byte[] data = stream.ToArray();
                return data;
            }
        }
    }
}
