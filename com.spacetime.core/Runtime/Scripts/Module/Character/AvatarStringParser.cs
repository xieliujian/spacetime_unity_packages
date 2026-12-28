using System.Collections.Generic;
using ST.Core.Logging;

namespace ST.Core
{
    /// <summary>
    /// avatar 模型串解析工具：串格式为「角色模块名|部件名|材质名1,材质名2|部件名|材质名...」，
    /// 负责拆分部件、推导网格名并按部件槽位去重，不读取任何游戏配表。
    /// </summary>
    public static class AvatarStringParser
    {
        /// <summary>解析 avatar 串并写入调用方提供的外观对象，解析前会先清空结果。</summary>
        /// <param name="avatarString">完整 avatar 串，首段为角色模块名。</param>
        /// <param name="result">接收解析结果的复用外观对象。</param>
        /// <returns>解析出至少一个部件时返回 true。</returns>
        public static bool Parse(string avatarString, CharacterAvatarLook result)
        {
            bool isResultNull = result == null;
            if (isResultNull)
            {
                return false;
            }

            result.Reset();

            bool isAvatarEmpty = string.IsNullOrEmpty(avatarString);
            if (isAvatarEmpty)
            {
                return false;
            }

            string[] tokens = avatarString.Split(CharacterAssetDefine.AVATAR_SEGMENT_SEPARATOR);
            int tokenCount = tokens.Length;
            bool isTokenCountValid = tokenCount >= 3 && ((tokenCount - 1) % 2) == 0;
            if (!isTokenCountValid)
            {
                STLogger.LogWarningF("[AvatarStringParser] avatar 串段数不合法：{0}", avatarString);
                return false;
            }

            string characterName = tokens[0];
            bool isCharacterNameEmpty = string.IsNullOrEmpty(characterName);
            if (isCharacterNameEmpty)
            {
                STLogger.LogWarningF("[AvatarStringParser] avatar 串缺少角色模块名：{0}", avatarString);
                return false;
            }

            result.characterName = characterName;

            for (int i = 1; i < tokenCount; i += 2)
            {
                string partName = tokens[i];
                string materialListText = tokens[i + 1];
                bool isPartNameEmpty = string.IsNullOrEmpty(partName);
                if (isPartNameEmpty)
                {
                    continue;
                }

                string primaryMaterialName = GetFirstMaterialName(materialListText);
                string meshName = GetPartNameFromMaterialName(primaryMaterialName);

                CharacterAvatarPart part = new CharacterAvatarPart();
                part.partName = partName;
                part.meshName = meshName;
                part.materialListText = materialListText;
                SetPart(result.parts, part);
            }

            bool hasParts = result.parts.Count > 0;
            return hasParts;
        }

        /// <summary>取部件材质列表中的第一个非空材质名。</summary>
        /// <param name="materialListText">逗号分隔的材质名列表原文。</param>
        /// <returns>首个材质名；列表为空时返回空串。</returns>
        public static string GetFirstMaterialName(string materialListText)
        {
            bool isEmpty = string.IsNullOrEmpty(materialListText);
            if (isEmpty)
            {
                return string.Empty;
            }

            int commaIndex = materialListText.IndexOf(CharacterAssetDefine.AVATAR_MATERIAL_SEPARATOR);
            bool hasComma = commaIndex >= 0;
            string firstName = hasComma ? materialListText.Substring(0, commaIndex) : materialListText;
            string trimmedName = firstName.Trim();
            return trimmedName;
        }

        /// <summary>把逗号分隔的部件材质列表拆分到调用方提供的列表中。</summary>
        /// <param name="materialListText">逗号分隔的材质名列表原文。</param>
        /// <param name="result">接收材质名的复用列表，调用前会先清空。</param>
        public static void GetMaterialNames(string materialListText, List<string> result)
        {
            bool isResultNull = result == null;
            if (isResultNull)
            {
                return;
            }

            result.Clear();

            bool isEmpty = string.IsNullOrEmpty(materialListText);
            if (isEmpty)
            {
                return;
            }

            int startIndex = 0;
            int textLength = materialListText.Length;
            for (int i = 0; i <= textLength; ++i)
            {
                bool isEnd = i == textLength;
                bool isSeparator = !isEnd && materialListText[i] == CharacterAssetDefine.AVATAR_MATERIAL_SEPARATOR;
                bool isBoundary = isEnd || isSeparator;
                if (!isBoundary)
                {
                    continue;
                }

                int tokenLength = i - startIndex;
                bool hasToken = tokenLength > 0;
                if (hasToken)
                {
                    string token = materialListText.Substring(startIndex, tokenLength).Trim();
                    bool isTokenEmpty = string.IsNullOrEmpty(token);
                    if (!isTokenEmpty)
                    {
                        result.Add(token);
                    }
                }

                startIndex = i + 1;
            }
        }

        /// <summary>从材质名中截取部件（网格）名，例如 c001_bodyp00003_t1 返回 bodyp00003。</summary>
        /// <param name="materialName">材质资源名。</param>
        /// <returns>部件网格名；材质名缺少模块或后缀分隔符时返回空串。</returns>
        public static string GetPartNameFromMaterialName(string materialName)
        {
            string partName = string.Empty;
            bool isMaterialNameEmpty = string.IsNullOrEmpty(materialName);
            if (isMaterialNameEmpty)
            {
                return partName;
            }

            int startIndex = materialName.IndexOf(CharacterAssetDefine.NAME_SEPARATOR);
            int endIndex = materialName.LastIndexOf(CharacterAssetDefine.NAME_SEPARATOR);
            bool hasPartSection = startIndex >= 0 && endIndex > (startIndex + 1);
            if (hasPartSection)
            {
                int partLength = endIndex - startIndex - 1;
                partName = materialName.Substring(startIndex + 1, partLength);
            }

            return partName;
        }

        /// <summary>把同一部件槽位的旧记录替换为新记录，未出现过的槽位直接追加。</summary>
        /// <param name="parts">外观对象的部件列表。</param>
        /// <param name="part">待写入的部件记录。</param>
        static void SetPart(List<CharacterAvatarPart> parts, CharacterAvatarPart part)
        {
            bool isPartsNull = parts == null;
            if (isPartsNull)
            {
                return;
            }

            for (int i = 0; i < parts.Count; ++i)
            {
                CharacterAvatarPart current = parts[i];
                bool isSameSlot = current.partName == part.partName;
                if (isSameSlot)
                {
                    parts[i] = part;
                    return;
                }
            }

            parts.Add(part);
        }
    }
}
