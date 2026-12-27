using System;
using System.Collections.Generic;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// 角色部件骨骼名清单（bonenames.asset）：记录每个部件网格渲染器的根骨骼名与骨骼名顺序，
    /// 运行时据此把 zout 网格重新绑定到 characterbase 的骨骼节点。
    /// </summary>
    [Serializable]
    public class PartBoneNamesHolder : ScriptableObject
    {
        /// <summary>单个部件的骨骼名记录。</summary>
        [Serializable]
        public struct Info
        {
            /// <summary>部件名，与 SkinnedMeshRenderer 所在节点名一致。</summary>
            public string partName;

            /// <summary>根骨骼节点名，没有根骨骼时为空串。</summary>
            public string rootBoneName;

            /// <summary>骨骼名数组，顺序与网格的 bindposes 一一对应。</summary>
            public string[] boneNames;
        }

        /// <summary>全部部件的骨骼名记录。</summary>
        [SerializeField]
        List<Info> m_Infos = new List<Info>();

        /// <summary>新增或替换一个部件的骨骼名记录。</summary>
        /// <param name="partName">部件名。</param>
        /// <param name="smr">部件的蒙皮网格渲染器。</param>
        public void AddOrReplace(string partName, SkinnedMeshRenderer smr)
        {
            bool isParamInvalid = string.IsNullOrEmpty(partName) || smr == null;
            if (isParamInvalid)
            {
                return;
            }

            Info info = BuildInfo(partName, smr);
            for (int i = 0; i < m_Infos.Count; i++)
            {
                bool isSamePart = m_Infos[i].partName == partName;
                if (isSamePart)
                {
                    m_Infos[i] = info;
                    return;
                }
            }

            m_Infos.Add(info);
        }

        /// <summary>按部件名取骨骼名数组。</summary>
        /// <param name="partName">部件名。</param>
        /// <returns>骨骼名数组；部件不存在时返回 null。</returns>
        public string[] GetBoneNames(string partName)
        {
            for (int i = 0; i < m_Infos.Count; ++i)
            {
                bool isSamePart = m_Infos[i].partName == partName;
                if (isSamePart)
                {
                    return m_Infos[i].boneNames;
                }
            }

            return null;
        }

        /// <summary>按部件名取根骨骼名。</summary>
        /// <param name="partName">部件名。</param>
        /// <returns>根骨骼节点名；部件不存在时返回空串。</returns>
        public string GetBoneRootName(string partName)
        {
            for (int i = 0; i < m_Infos.Count; ++i)
            {
                bool isSamePart = m_Infos[i].partName == partName;
                if (isSamePart)
                {
                    return m_Infos[i].rootBoneName;
                }
            }

            return string.Empty;
        }

        /// <summary>根据部件名与渲染器组装一条骨骼名记录。</summary>
        /// <param name="partName">部件名。</param>
        /// <param name="smr">部件的蒙皮网格渲染器。</param>
        /// <returns>组装好的骨骼名记录。</returns>
        static Info BuildInfo(string partName, SkinnedMeshRenderer smr)
        {
            Info info = new Info();
            info.partName = partName;
            Transform rootBone = smr.rootBone;
            bool isRootBoneNull = rootBone == null;
            string rootBoneName = isRootBoneNull ? string.Empty : rootBone.name;
            info.rootBoneName = rootBoneName;

            Transform[] bones = smr.bones;
            string[] boneNames = new string[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                Transform bone = bones[i];
                bool isBoneNull = bone == null;
                boneNames[i] = isBoneNull ? string.Empty : bone.name;
            }

            info.boneNames = boneNames;
            return info;
        }
    }
}
