using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using ST.Core.ResourceHotUpdate;

namespace ST.Core.Tests
{
    /// <summary>
    /// 资源热更测试共用的协议数据构造和 MD5 工具。
    /// </summary>
    internal static class ResourceHotUpdateTestData
    {
        /// <summary>测试资源内容 A 的 UTF-8 字节。</summary>
        internal static readonly byte[] s_ContentA = Encoding.UTF8.GetBytes("alpha-content");

        /// <summary>测试资源内容 B 的 UTF-8 字节。</summary>
        internal static readonly byte[] s_ContentB = Encoding.UTF8.GetBytes("beta-content");

        /// <summary>
        /// 计算测试字节的小写 MD5。
        /// </summary>
        /// <param name="content">待计算内容。</param>
        /// <returns>32 位小写 MD5 文本。</returns>
        internal static string ComputeMd5(byte[] content)
        {
            byte[] hash;
            using (MD5 algorithm = MD5.Create())
            {
                hash = algorithm.ComputeHash(content);
            }

            StringBuilder builder = new StringBuilder(32);
            for (int index = 0; index < hash.Length; ++index)
            {
                builder.Append(hash[index].ToString("x2", CultureInfo.InvariantCulture));
            }

            string md5 = builder.ToString();
            return md5;
        }

        /// <summary>
        /// 构造一行合法的测试资源记录文本。
        /// </summary>
        /// <param name="name">逻辑路径。</param>
        /// <param name="version">行版本。</param>
        /// <param name="content">原始内容，用于计算 MD5。</param>
        /// <param name="compressed">是否使用压缩 URL。</param>
        /// <param name="size">传输大小；小于零时使用内容长度。</param>
        /// <returns>六字段记录文本。</returns>
        internal static string CreateRow(
            string name,
            int version,
            byte[] content,
            bool compressed = false,
            int size = -1)
        {
            int transferSize = size >= 0 ? size : content.Length;
            string md5 = ComputeMd5(content);
            string transferName = compressed ? name + ".zip" : name;
            string url = string.Format(CultureInfo.InvariantCulture, "version_{0}/{1}", version, transferName);
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0}\t{1}\t{2}\t{3}\t{4}\t0",
                name,
                version,
                transferSize,
                md5,
                url);
        }

        /// <summary>
        /// 用记录文本构造协议文件集合。
        /// </summary>
        /// <param name="rows">六字段记录数组。</param>
        /// <returns>协议编号为 1 的测试清单集合。</returns>
        internal static ResourceFileList CreateFileList(params string[] rows)
        {
            string text = rows.Length == 0 ? string.Empty : string.Join("\n", rows) + "\n";
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            bool parsed = ResourceHotUpdateProtocol.TryParseInternalFileList(
                bytes,
                out ResourceFileList files,
                out ResourceHotUpdateError error);
            Assert.IsTrue(parsed, error == null ? "fixture parse failed" : error.message);
            return files;
        }

        /// <summary>
        /// 用记录文本构造服务端完整清单。
        /// </summary>
        /// <param name="fileListNo">顶层清单版本。</param>
        /// <param name="rows">六字段记录数组。</param>
        /// <returns>测试服务端清单。</returns>
        internal static ResourceServerManifest CreateServerManifest(int fileListNo, params string[] rows)
        {
            string text = rows.Length == 0 ? string.Empty : string.Join("\n", rows) + "\n";
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            bool parsed = ResourceHotUpdateProtocol.TryParseServerManifest(
                bytes,
                fileListNo,
                out ResourceServerManifest manifest,
                out ResourceHotUpdateError error);
            Assert.IsTrue(parsed, error == null ? "fixture parse failed" : error.message);
            return manifest;
        }

        /// <summary>
        /// 构造单条资源记录对象，供外存事务测试使用。
        /// </summary>
        /// <param name="name">逻辑路径。</param>
        /// <param name="version">行版本。</param>
        /// <param name="content">原始内容。</param>
        /// <param name="compressed">是否使用压缩 URL。</param>
        /// <param name="size">传输大小。</param>
        /// <returns>单条资源记录。</returns>
        internal static ResourceFileInfo CreateFileInfo(
            string name,
            int version,
            byte[] content,
            bool compressed = false,
            int size = -1)
        {
            ResourceFileList files = CreateFileList(CreateRow(name, version, content, compressed, size));
            ResourceFileInfo fileInfo = files.files[0];
            return fileInfo;
        }

        /// <summary>
        /// 创建只有一个指定成员的 ZIP 字节。
        /// </summary>
        /// <param name="memberName">ZIP 内唯一成员名。</param>
        /// <param name="content">成员原始内容。</param>
        /// <returns>完整 ZIP 字节。</returns>
        internal static byte[] CreateZipBytes(string memberName, byte[] content)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
                {
                    ZipArchiveEntry entry = archive.CreateEntry(memberName);
                    using (Stream entryStream = entry.Open())
                    {
                        entryStream.Write(content, 0, content.Length);
                    }
                }

                byte[] data = stream.ToArray();
                return data;
            }
        }

        /// <summary>
        /// 在 EditMode 测试中同步驱动可能嵌套协程枚举器的辅助方法。
        /// </summary>
        /// <param name="root">待执行的根协程。</param>
        internal static void RunCoroutine(IEnumerator root)
        {
            Stack<IEnumerator> stack = new Stack<IEnumerator>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                IEnumerator current = stack.Peek();
                bool hasNext = current.MoveNext();
                if (!hasNext)
                {
                    stack.Pop();
                    continue;
                }

                IEnumerator nested = current.Current as IEnumerator;
                if (nested != null)
                {
                    stack.Push(nested);
                }
            }
        }
    }
}
