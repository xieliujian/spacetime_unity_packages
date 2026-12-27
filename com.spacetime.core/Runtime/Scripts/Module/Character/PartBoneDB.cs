using System;
using System.Collections.Generic;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// 角色骨骼索引表：挂在 zout 骨骼模板（bonetemplate.prefab）与角色骨架根（characterbase.prefab）上，
    /// 记录每个骨骼节点、骨骼名以及父节点在数组中的下标，供运行时按名字查找骨骼或反查骨骼名。
    /// </summary>
    [Serializable]
    public class PartBoneDB : MonoBehaviour
    {
        /// <summary>单根骨骼记录：骨骼节点、骨骼名与父节点下标。</summary>
        [Serializable]
        public struct Info
        {
            /// <summary>骨骼节点引用。</summary>
            public Transform boneTrans;

            /// <summary>骨骼节点名，按名字查找时使用。</summary>
            public string boneName;

            /// <summary>父节点在记录数组中的下标，-1 表示没有父节点。</summary>
            public int parentIndex;
        }

        /// <summary>全部骨骼记录，顺序与 Collect 遍历 Transform 的顺序一致。</summary>
        [SerializeField]
        Info[] m_Infos = new Info[0];

        /// <summary>全部骨骼记录，供运行时遍历。</summary>
        public Info[] infos
        {
            get { return m_Infos; }
        }

        /// <summary>按骨骼节点反查骨骼名。</summary>
        /// <param name="bone">要查询的骨骼节点。</param>
        /// <returns>骨骼名；节点不在表内时返回空串。</returns>
        public string GetBoneName(Transform bone)
        {
            for (int i = 0; i < m_Infos.Length; i++)
            {
                bool isMatch = m_Infos[i].boneTrans == bone;
                if (isMatch)
                {
                    return m_Infos[i].boneName;
                }
            }

            return string.Empty;
        }

        /// <summary>按骨骼名查找骨骼节点。</summary>
        /// <param name="boneName">骨骼名。</param>
        /// <returns>匹配的骨骼节点；不存在时返回 null。</returns>
        public Transform GetBone(string boneName)
        {
            for (int i = 0; i < m_Infos.Length; i++)
            {
                bool isMatch = m_Infos[i].boneName == boneName;
                if (isMatch)
                {
                    return m_Infos[i].boneTrans;
                }
            }

            return null;
        }

        /// <summary>把全部骨骼记录写入调用方传入的字典，写入前先清空字典。</summary>
        /// <param name="result">调用方提供的骨骼节点到骨骼名的映射字典。</param>
        public void GetBoneNameMap(Dictionary<Transform, string> result)
        {
            bool isResultNull = result == null;
            if (isResultNull)
            {
                return;
            }

            result.Clear();
            for (int i = 0; i < m_Infos.Length; i++)
            {
                result.Add(m_Infos[i].boneTrans, m_Infos[i].boneName);
            }
        }

#if UNITY_EDITOR

        /// <summary>编辑器导出阶段使用：扫描自身及全部子节点的 Transform 并填充骨骼记录。</summary>
        public void Collect()
        {
            List<Transform> children = new List<Transform>(gameObject.GetComponentsInChildren<Transform>(true));
            m_Infos = new Info[children.Count];
            for (int i = 0; i < m_Infos.Length; i++)
            {
                Transform bone = children[i];
                Info info = new Info();
                info.boneTrans = bone;
                info.boneName = bone.name;
                info.parentIndex = children.IndexOf(bone.parent);
                m_Infos[i] = info;
            }
        }

#endif
    }
}
