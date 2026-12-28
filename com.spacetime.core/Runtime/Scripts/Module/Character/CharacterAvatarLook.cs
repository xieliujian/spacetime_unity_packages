using System.Collections.Generic;

namespace ST.Core
{
    /// <summary>一份 avatar 串解析后的角色外观数据，包含角色模块名与按槽位去重后的部件列表。</summary>
    public sealed class CharacterAvatarLook
    {
        /// <summary>解析得到的角色模块名（avatar 串首段），例如 c001。</summary>
        public string characterName = string.Empty;

        /// <summary>解析得到的部件列表，保持 avatar 串中的首次出现顺序。</summary>
        public List<CharacterAvatarPart> parts = new List<CharacterAvatarPart>(8);

        /// <summary>清空上一次解析结果，供复用同一外观对象时调用。</summary>
        public void Reset()
        {
            characterName = string.Empty;
            parts.Clear();
        }
    }
}
