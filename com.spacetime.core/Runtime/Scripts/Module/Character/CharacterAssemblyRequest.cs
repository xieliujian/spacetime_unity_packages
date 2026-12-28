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

        /// <summary>外部挂件的 avatar 串列表，每个串使用各自模块名，例如 f401|bodyp|f401_bodyp00046_t1。</summary>
        public List<string> externalAvatarStrings = new List<string>();

        /// <summary>角色根节点名称；为空时保留 prefab 根节点名。</summary>
        public string rootName = string.Empty;
    }
}
