using System;
using NUnit.Framework;
using ST.Core;

namespace ST.Core.Tests
{
    /// <summary>
    /// 通用参数读取器的分隔、切片、数值和无分配读取行为测试。
    /// </summary>
    public sealed class ParamReaderTest
    {
        /// <summary>默认分隔符必须按顺序解析整数、浮点、长整数和字符串。</summary>
        [Test]
        public void DefaultSeparatorsParsePrimitiveValuesInOrder()
        {
            ParamReader reader = default(ParamReader);
            reader.SetStr("12,-34;+56|7:8.5,9223372036854775807,hello");

            int count = reader.Count();
            int remaining = reader.remainCount;
            bool firstParsed = reader.TryReadInt32(out int first);
            int second = reader.ReadInt();
            int third = reader.ReadInt();
            int fourth = reader.ReadInt();
            float fifth = reader.ReadFloat();
            long sixth = reader.ReadInt64();
            string seventh = reader.ReadString();
            bool hasRemaining = reader.HasData();
            int currentPosition = reader.GetCurPos();
            char currentSplit = reader.GetCurSplitChar();
            char nextSplit = reader.GetNextSplitChar();

            Assert.AreEqual(7, count);
            Assert.AreEqual(7, remaining);
            Assert.IsTrue(firstParsed);
            Assert.AreEqual(12, first);
            Assert.AreEqual(-34, second);
            Assert.AreEqual(56, third);
            Assert.AreEqual(7, fourth);
            Assert.AreEqual(8.5f, fifth);
            Assert.AreEqual(long.MaxValue, sixth);
            Assert.AreEqual("hello", seventh);
            Assert.IsFalse(hasRemaining);
            Assert.AreEqual("12,-34;+56|7:8.5,9223372036854775807,hello".Length + 1, currentPosition);
            Assert.AreEqual('\0', currentSplit);
            Assert.AreEqual('\0', nextSplit);
        }

        /// <summary>自定义单字符分隔必须保留中间与末尾空分段，并支持零分配切片读取。</summary>
        [Test]
        public void CustomSeparatorSupportsEmptyTrailingSegmentAndSlice()
        {
            ParamReader reader = default(ParamReader);
            reader.SetStr("alpha\t42\t\t-7\t", '\t');

            int count = reader.Count();
            bool skipped = reader.SkipTo(2);
            bool emptyRead = reader.TryReadSpan(out ReadOnlySpan<char> emptySpan);
            int negative = reader.ReadInt();
            bool trailingRead = reader.ReadSegment(
                out int trailingStart,
                out int trailingLength);
            bool hasRemaining = reader.HasData();
            int currentPosition = reader.GetCurPos();

            Assert.AreEqual(5, count);
            Assert.IsTrue(skipped);
            Assert.IsTrue(emptyRead);
            Assert.AreEqual(0, emptySpan.Length);
            Assert.AreEqual(-7, negative);
            Assert.IsTrue(trailingRead);
            Assert.AreEqual(0, trailingLength);
            Assert.AreEqual("alpha\t42\t\t-7\t".Length, trailingStart);
            Assert.IsFalse(hasRemaining);
            Assert.AreEqual("alpha\t42\t\t-7\t".Length + 1, currentPosition);
        }

        /// <summary>源区间读取不得越过边界，非法和溢出数值必须失败且不会创建子字符串。</summary>
        [Test]
        public void SourceSliceRejectsInvalidAndOverflowNumbers()
        {
            const string content = "12,abc,2147483648,3.5,4.5";
            string source = string.Concat("prefix:", content, ":suffix");
            ParamReader reader = default(ParamReader);
            reader.SetStr(source, "prefix:".Length, content.Length, ',');

            bool firstParsed = reader.TryReadInt32(out int first);
            bool invalidParsed = reader.TryReadInt32(out int invalid);
            bool overflowParsed = reader.TryReadInt32(out int overflow);
            bool floatParsed = reader.TryReadSingle(out float floatValue);
            bool secondFloatParsed = reader.TryReadSingle(out float secondFloat);
            reader.SetStr("NaN,Infinity", ',');
            bool nanParsed = reader.TryReadSingle(out float nanValue);
            bool infinityParsed = reader.TryReadSingle(out float infinityValue);

            Assert.IsTrue(firstParsed);
            Assert.AreEqual(12, first);
            Assert.IsFalse(invalidParsed);
            Assert.AreEqual(0, invalid);
            Assert.IsFalse(overflowParsed);
            Assert.AreEqual(0, overflow);
            Assert.IsTrue(floatParsed);
            Assert.AreEqual(3.5f, floatValue);
            Assert.IsTrue(secondFloatParsed);
            Assert.AreEqual(4.5f, secondFloat);
            Assert.IsFalse(nanParsed);
            Assert.AreEqual(0f, nanValue);
            Assert.IsFalse(infinityParsed);
            Assert.AreEqual(0f, infinityValue);
        }

        /// <summary>方便读取方法遇到无效数值时必须返回 0 并继续消耗该分段。</summary>
        [Test]
        public void ConvenienceReadersReturnZeroAndAdvanceOnInvalidValue()
        {
            ParamReader reader = default(ParamReader);
            reader.SetStr("bad,17", ',');

            int invalid = reader.ReadInt();
            int valid = reader.ReadInt();

            Assert.AreEqual(0, invalid);
            Assert.AreEqual(17, valid);
            Assert.IsFalse(reader.HasData());

            reader.SetStr("1,2", ',');
            bool skippedAll = reader.SkipTo(2);
            int stillFirst = reader.ReadInt();

            Assert.IsFalse(skippedAll);
            Assert.AreEqual(1, stillFirst);
        }

        /// <summary>预热后的分段、切片和数值解析循环不得产生托管堆分配。</summary>
        [Test]
        public void PrimitiveParsingDoesNotAllocateManagedMemory()
        {
            const string source = "1,2,3,4,5,6,7,8,12.5,-34,9223372036854775807";
            ParamReader reader = default(ParamReader);
            ReadPrimitiveValues(ref reader, source);
            GC.GetAllocatedBytesForCurrentThread();
            long beforeBytes = GC.GetAllocatedBytesForCurrentThread();

            for (int iteration = 0; iteration < 200; ++iteration)
            {
                ReadPrimitiveValues(ref reader, source);
            }

            long afterBytes = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(beforeBytes, afterBytes);
        }

        /// <summary>驱动一次不创建字符串的分段数值读取流程。</summary>
        /// <param name="reader">复用的参数读取器。</param>
        /// <param name="source">固定参数文本。</param>
        static void ReadPrimitiveValues(ref ParamReader reader, string source)
        {
            reader.SetStr(source, ',');
            for (int index = 0; index < 8; ++index)
            {
                reader.TryReadInt32(out _);
            }

            reader.TryReadSingle(out _);
            reader.TryReadInt32(out _);
            reader.TryReadInt64(out _);
        }
    }
}
