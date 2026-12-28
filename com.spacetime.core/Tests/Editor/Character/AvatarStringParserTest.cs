using System.Collections.Generic;
using NUnit.Framework;

namespace ST.Core.Tests
{
    /// <summary>验证 avatar 模型串的解析、部件槽位去重、材质拆分与网格名推导规则。</summary>
    public sealed class AvatarStringParserTest
    {
        /// <summary>默认剑士男 avatar 串应解析出角色模块名与 8 个部件。</summary>
        [NUnit.Framework.Test]
        public void ParseDefaultAvatarResolvesCharacterAndParts()
        {
            string avatarString =
                "c001|bodyp|c001_bodyp00003_t1|bodys|c001_bodys00003_t1|head|c001_head00001_t1"
                + "|eye|c001_eye0008_t1|mouth|c001_mouth0005_t1|eyebrow|c001_eyebrow0004_t1"
                + "|hair|c001_hair10011_t1|ear|c001_ear00001_t1";
            CharacterAvatarLook look = new CharacterAvatarLook();

            bool isParsed = AvatarStringParser.Parse(avatarString, look);

            Assert.IsTrue(isParsed);
            Assert.AreEqual("c001", look.characterName);
            Assert.AreEqual(8, look.parts.Count);

            CharacterAvatarPart bodyPart = FindPart(look, "bodyp");
            Assert.AreEqual("bodyp00003", bodyPart.meshName);
            Assert.AreEqual("c001_bodyp00003_t1", bodyPart.materialListText);

            CharacterAvatarPart eyePart = FindPart(look, "eye");
            Assert.AreEqual("eye0008", eyePart.meshName);
            Assert.AreEqual("c001_eye0008_t1", eyePart.materialListText);
        }

        /// <summary>同一部件槽位重复出现时后出现的材质列表覆盖先前的记录。</summary>
        [NUnit.Framework.Test]
        public void ParseDuplicateSlotKeepsLastEntry()
        {
            string avatarString = "c001|bodyp|c001_bodyp00003_t1|bodyp|c001_bodyp11005_t1";
            CharacterAvatarLook look = new CharacterAvatarLook();

            bool isParsed = AvatarStringParser.Parse(avatarString, look);

            Assert.IsTrue(isParsed);
            Assert.AreEqual(1, look.parts.Count);
            CharacterAvatarPart bodyPart = FindPart(look, "bodyp");
            Assert.AreEqual("bodyp11005", bodyPart.meshName);
            Assert.AreEqual("c001_bodyp11005_t1", bodyPart.materialListText);
        }

        /// <summary>缺段或空串的 avatar 串应解析失败并清空旧结果。</summary>
        [NUnit.Framework.Test]
        public void ParseRejectsMalformedAvatarString()
        {
            CharacterAvatarLook look = new CharacterAvatarLook();
            bool isFirstParsed = AvatarStringParser.Parse("c001|bodyp|c001_bodyp00003_t1", look);
            bool isSecondParsed = AvatarStringParser.Parse("c001|bodyp", look);

            Assert.IsTrue(isFirstParsed);
            Assert.IsFalse(isSecondParsed);
            Assert.AreEqual(string.Empty, look.characterName);
            Assert.AreEqual(0, look.parts.Count);
        }

        /// <summary>材质列表解析应跳过空项并保留逗号分隔的多个材质名。</summary>
        [NUnit.Framework.Test]
        public void GetMaterialNamesSplitsCommaSeparatedList()
        {
            List<string> names = new List<string>();

            AvatarStringParser.GetMaterialNames("c001_eye0008_t1, c001_eye000801_t1,,", names);

            Assert.AreEqual(2, names.Count);
            Assert.AreEqual("c001_eye0008_t1", names[0]);
            Assert.AreEqual("c001_eye000801_t1", names[1]);
        }

        /// <summary>材质名中的部件段应直接映射为 zout 网格名，非法材质名返回空串。</summary>
        [NUnit.Framework.Test]
        public void GetPartNameFromMaterialNameExtractsMeshName()
        {
            string bodyMeshName = AvatarStringParser.GetPartNameFromMaterialName("c001_bodyp00003_t1");
            string accessoryMeshName = AvatarStringParser.GetPartNameFromMaterialName("f401_bodyp00046_t1");
            string invalidMeshName = AvatarStringParser.GetPartNameFromMaterialName("invalid");

            Assert.AreEqual("bodyp00003", bodyMeshName);
            Assert.AreEqual("bodyp00046", accessoryMeshName);
            Assert.AreEqual(string.Empty, invalidMeshName);
        }

        /// <summary>按槽位名查找测试外观中的部件。</summary>
        /// <param name="look">已解析的外观数据。</param>
        /// <param name="partName">部件槽位名。</param>
        /// <returns>匹配的部件描述。</returns>
        static CharacterAvatarPart FindPart(CharacterAvatarLook look, string partName)
        {
            for (int i = 0; i < look.parts.Count; ++i)
            {
                CharacterAvatarPart part = look.parts[i];
                bool isMatch = part.partName == partName;
                if (isMatch)
                {
                    return part;
                }
            }

            return default;
        }
    }
}
