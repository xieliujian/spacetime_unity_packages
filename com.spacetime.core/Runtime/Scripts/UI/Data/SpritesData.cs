using System;
using System.Collections.Generic;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core.UI
{
    /// <summary>
    /// 单个 UI 图集的精灵清单，供编辑器生成与运行时按名称访问图集资源。
    /// </summary>
    public class SpritesData : ScriptableObject
    {
        /// <summary>图集名称。</summary>
        [SerializeField]
        string m_AtlasName;

        /// <summary>图集材质引用。</summary>
        [SerializeField]
        Material m_AtlasMat;

        /// <summary>图集包含的 Sprite 列表。</summary>
        [SerializeField]
        List<Sprite> m_SpriteList = new List<Sprite>();

        /// <summary>网格精灵材质引用。</summary>
        [SerializeField]
        Material m_MeshSpriteMat;

        /// <summary>地面网格精灵材质引用。</summary>
        [SerializeField]
        Material m_GroundMeshSpriteMat;

        /// <summary>表情与 Sprite 名称的映射列表。</summary>
        [SerializeField]
        List<EmojiSprites> m_Emojis = new List<EmojiSprites>();

        /// <summary>运行时按 Sprite 名称查询的索引。</summary>
        Dictionary<string, Sprite> m_SpritesMap;

        /// <summary>运行时按表情名称查询的索引。</summary>
        Dictionary<string, EmojiSprites> m_EmojiMap;

        /// <summary>图集名称。</summary>
        public string atlasName
        {
            get { return m_AtlasName; }
            set { m_AtlasName = value; }
        }

        /// <summary>图集材质。</summary>
        public Material atlasMat
        {
            get { return m_AtlasMat; }
            set { m_AtlasMat = value; }
        }

        /// <summary>网格精灵材质。</summary>
        public Material meshSpriteMat
        {
            get { return m_MeshSpriteMat; }
            set { m_MeshSpriteMat = value; }
        }

        /// <summary>地面网格精灵材质。</summary>
        public Material groundMeshSpriteMat
        {
            get { return m_GroundMeshSpriteMat; }
            set { m_GroundMeshSpriteMat = value; }
        }

        /// <summary>图集包含的 Sprite 列表。</summary>
        public List<Sprite> spriteList
        {
            get { return m_SpriteList; }
        }

        /// <summary>表情名称到 Sprite 名称列表的映射。</summary>
        public Dictionary<string, EmojiSprites> emojiMap
        {
            get
            {
                BuildEmojiMap();
                Dictionary<string, EmojiSprites> result = m_EmojiMap;
                return result;
            }
        }

        /// <summary>向清单追加一个 Sprite，空引用和重复名称会被忽略。</summary>
        /// <param name="sprite">待加入清单的 Sprite。</param>
        public void AddSprite(Sprite sprite)
        {
            bool isSpriteNull = sprite == null;
            if (isSpriteNull)
            {
                return;
            }

            bool isSpriteListNull = m_SpriteList == null;
            if (isSpriteListNull)
            {
                m_SpriteList = new List<Sprite>();
            }

            bool isSpritesMapNull = m_SpritesMap == null;
            if (isSpritesMapNull)
            {
                m_SpritesMap = new Dictionary<string, Sprite>();
            }

            string spriteName = sprite.name;
            bool isDuplicate = m_SpritesMap.ContainsKey(spriteName);
            if (isDuplicate)
            {
                return;
            }

            m_SpritesMap.Add(spriteName, sprite);
            m_SpriteList.Add(sprite);
            AddEmojiSprite(spriteName);
        }

        /// <summary>清空 Sprite 与表情映射，保留已配置的图集材质。</summary>
        public void ClearAllSprites()
        {
            bool isSpriteListNull = m_SpriteList == null;
            if (isSpriteListNull)
            {
                m_SpriteList = new List<Sprite>();
            }
            else
            {
                m_SpriteList.Clear();
            }

            bool isSpritesMapNull = m_SpritesMap == null;
            if (isSpritesMapNull)
            {
                m_SpritesMap = new Dictionary<string, Sprite>();
            }
            else
            {
                m_SpritesMap.Clear();
            }

            bool isEmojiListNull = m_Emojis == null;
            if (isEmojiListNull)
            {
                m_Emojis = new List<EmojiSprites>();
            }
            else
            {
                m_Emojis.Clear();
            }

            m_EmojiMap = null;
        }

        /// <summary>按 Sprite 名称查找图集资源。</summary>
        /// <param name="spriteName">Sprite 名称。</param>
        /// <param name="sprite">找到时返回图集 Sprite，否则返回 null。</param>
        /// <param name="mat">找到时返回图集材质，否则返回 null。</param>
        /// <returns>找到对应 Sprite 时返回 true。</returns>
        public bool Find(string spriteName, out Sprite sprite, out Material mat)
        {
            sprite = null;
            mat = null;
            bool isNameInvalid = string.IsNullOrEmpty(spriteName);
            bool isListMissing = m_SpriteList == null;
            bool canFind = !isNameInvalid && !isListMissing;
            bool isFound = false;

            if (canFind)
            {
                bool hasMap = m_SpritesMap != null;
                if (!hasMap)
                {
                    BuildMap();
                }

                Sprite result;
                bool hasSprite = m_SpritesMap.TryGetValue(spriteName, out result);
                if (hasSprite)
                {
                    sprite = result;
                    mat = m_AtlasMat;
                    isFound = true;
                }
            }

            return isFound;
        }

        /// <summary>按表情名称收集需要显示的一组 Sprite 名称。</summary>
        /// <param name="emojiName">表情名称。</param>
        /// <param name="result">接收 Sprite 名称的调用方容器。</param>
        /// <returns>找到表情配置时返回 true。</returns>
        public bool TryGetEmojiSprites(string emojiName, List<string> result)
        {
            bool canQuery = result != null && !string.IsNullOrEmpty(emojiName);
            bool isFound = false;
            if (canQuery)
            {
                result.Clear();
                bool hasEmojiList = m_Emojis != null;
                if (hasEmojiList)
                {
                    BuildEmojiMap();
                    EmojiSprites emojiSprites;
                    bool hasEmoji = m_EmojiMap.TryGetValue(emojiName, out emojiSprites);
                    if (hasEmoji)
                    {
                        result.AddRange(emojiSprites.spriteNameList);
                        isFound = true;
                    }
                }
                else
                {
                    Sprite sprite;
                    Material mat;
                    bool hasSprite = Find(emojiName, out sprite, out mat);
                    bool canUseSprite = hasSprite && sprite != null;
                    if (canUseSprite)
                    {
                        result.Add(sprite.name);
                        isFound = true;
                    }
                }
            }

            return isFound;
        }

        /// <summary>清理表情名称配置。</summary>
        public void ClearEmojiNames()
        {
            m_Emojis = null;
            m_EmojiMap = null;
        }

        /// <summary>输出当前图集名称与全部 Sprite 名称，便于排查清单内容。</summary>
        public void Dump()
        {
            STLogger.LogErrorF("SpritesData: 图集={0}", m_AtlasName);
            bool isSpriteListMissing = m_SpriteList == null;
            if (isSpriteListMissing)
            {
                return;
            }

            for (int i = 0; i < m_SpriteList.Count; ++i)
            {
                Sprite sprite = m_SpriteList[i];
                bool isSpriteNull = sprite == null;
                if (!isSpriteNull)
                {
                    STLogger.LogErrorF("SpritesData: Sprite={0}", sprite.name);
                }
            }
        }

        /// <summary>按当前序列化列表建立 Sprite 名称索引。</summary>
        void BuildMap()
        {
            bool isMapNull = m_SpritesMap == null;
            if (isMapNull)
            {
                m_SpritesMap = new Dictionary<string, Sprite>();
            }
            else
            {
                m_SpritesMap.Clear();
            }

            bool isSpriteListMissing = m_SpriteList == null;
            if (isSpriteListMissing)
            {
                return;
            }

            for (int i = 0; i < m_SpriteList.Count; ++i)
            {
                Sprite sprite = m_SpriteList[i];
                bool isSpriteNull = sprite == null;
                if (isSpriteNull)
                {
                    continue;
                }

                string spriteName = sprite.name;
                bool isDuplicate = m_SpritesMap.ContainsKey(spriteName);
                if (!isDuplicate)
                {
                    m_SpritesMap.Add(spriteName, sprite);
                }
            }
        }

        /// <summary>把表情专用图集中的 Sprite 归入表情映射。</summary>
        /// <param name="spriteName">图集中的 Sprite 名称。</param>
        void AddEmojiSprite(string spriteName)
        {
            string atlasName = m_AtlasName;
            bool isAtlasMissing = atlasName == null;
            bool canAddEmoji = !isAtlasMissing && atlasName.Contains("Emoji");
            if (!canAddEmoji)
            {
                return;
            }

            string emojiName = spriteName;
            bool hasSuffix = spriteName.Length >= 2;
            if (hasSuffix)
            {
                string suffix = spriteName.Substring(spriteName.Length - 2, 2);
                int value;
                bool isNumber = int.TryParse(suffix, out value);
                if (isNumber)
                {
                    emojiName = spriteName.Substring(0, spriteName.Length - 2);
                }
            }

            EmojiSprites emojiSprites = GetEmojiSprites(emojiName);
            emojiSprites.spriteNameList.Add(spriteName);
            emojiSprites.spriteNameList.Sort();
            m_EmojiMap = null;
        }

        /// <summary>取得或创建指定表情的序列化数据。</summary>
        /// <param name="emojiName">表情名称。</param>
        /// <returns>对应的表情数据。</returns>
        EmojiSprites GetEmojiSprites(string emojiName)
        {
            bool isEmojiListNull = m_Emojis == null;
            if (isEmojiListNull)
            {
                m_Emojis = new List<EmojiSprites>();
            }

            EmojiSprites result = null;
            for (int i = 0; i < m_Emojis.Count; ++i)
            {
                EmojiSprites item = m_Emojis[i];
                bool isSameName = item != null && item.emojiName == emojiName;
                if (isSameName)
                {
                    result = item;
                    break;
                }
            }

            bool isResultNull = result == null;
            if (isResultNull)
            {
                result = new EmojiSprites();
                result.emojiName = emojiName;
                m_Emojis.Add(result);
            }

            return result;
        }

        /// <summary>按当前表情列表建立名称索引。</summary>
        void BuildEmojiMap()
        {
            if (m_EmojiMap != null)
            {
                return;
            }

            m_EmojiMap = new Dictionary<string, EmojiSprites>();
            bool isEmojiListMissing = m_Emojis == null;
            if (isEmojiListMissing)
            {
                return;
            }

            for (int i = 0; i < m_Emojis.Count; ++i)
            {
                EmojiSprites item = m_Emojis[i];
                bool isItemNull = item == null;
                if (isItemNull)
                {
                    continue;
                }

                m_EmojiMap[item.emojiName] = item;
            }
        }

        /// <summary>表情名称及其对应的 Sprite 名称集合。</summary>
        [Serializable]
        public class EmojiSprites
        {
            /// <summary>表情名称。</summary>
            [SerializeField]
            public string emojiName;

            /// <summary>属于当前表情的 Sprite 名称列表。</summary>
            [SerializeField]
            public List<string> spriteNameList = new List<string>();
        }
    }
}
