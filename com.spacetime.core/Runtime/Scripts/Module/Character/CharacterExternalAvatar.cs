using UnityEngine;

namespace ST.Core
{
    /// <summary>一个外部挂件的装配参数：外观串、主角色挂点骨骼名与可选局部变换。</summary>
    public sealed class CharacterExternalAvatar
    {
        /// <summary>外部挂件的 avatar 串，首段为挂件模块名，例如 f401|bodyp|f401_bodyp00046_t1。</summary>
        public string avatarString = string.Empty;

        /// <summary>挂载到主角色骨架上的节点名，对应 bind_pos 的 BoneName，默认 Dummy_Head001。</summary>
        public string bindBoneName = CharacterAssetDefine.BIND_NODE_HEAD;

        /// <summary>挂点局部位置偏移，默认零。</summary>
        public Vector3 offsetPosition = Vector3.zero;

        /// <summary>挂点局部欧拉角偏移，默认零。</summary>
        public Vector3 offsetEulerAngles = Vector3.zero;

        /// <summary>挂件根节点缩放，小于等于 0 时按 1 处理。</summary>
        public float scale = 1f;
    }
}
