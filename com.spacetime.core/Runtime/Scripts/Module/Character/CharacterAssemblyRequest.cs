using UnityEngine;
using System.Collections.Generic;

namespace ST.Core
{
    /// <summary>一次角色组装的输入参数：外观串、挂载父节点与可选根节点名称。</summary>
    public sealed class CharacterAssemblyRequest
    {
        /// <summary>完整 avatar 模型串，首段为角色模块名，例如 c001。</summary>
        public string avatarString = string.Empty;

        /// <summary>角色根节点的父级；为 null 时放在场景根。</summary>
        public Transform parent;

        /// <summary>外部挂件装配参数列表，每项包含挂件 avatar 串与主角色挂点骨骼名。</summary>
        public List<CharacterExternalAvatar> externalAvatars = new List<CharacterExternalAvatar>();

        /// <summary>角色根节点名称；为空时保留 prefab 根节点名。</summary>
        public string rootName = string.Empty;
    }
}
