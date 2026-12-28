using System;
using System.Collections.Generic;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core
{
    /// <summary>角色组装器的骨骼部分：从部件骨架 prefab 补齐 characterbase 缺失的骨骼，并创建运行时通用 Avatar。</summary>
    public sealed partial class CharacterAssembler
    {
        /// <summary>按 avatar 串中实际使用的部件，把各自缺少的骨骼分支合并进活骨架。</summary>
        /// <param name="root">角色根节点（characterbase 实例）的 Transform。</param>
        /// <param name="moduleName">角色模块名。</param>
        /// <param name="boneNamesHolder">部件骨骼名清单。</param>
        /// <returns>骨架根有效时返回 true；根节点为空时返回 false。</returns>
        bool MergeRequiredBones(Transform root, string moduleName, PartBoneNamesHolder boneNamesHolder)
        {
            bool isRootNull = root == null;
            if (isRootNull)
            {
                STLogger.LogErrorF(CharacterAssetDefine.LOG_ASSEMBLE_FAILED, "characterbase 根节点为空");
                return false;
            }

            m_BoneByName.Clear();
            m_BoneSourceMaps.Clear();
            m_BoneSourceRoots.Clear();

            // 先登记 characterbase 现成的全部骨骼，后续只补齐缺失的部件骨骼。
            m_TempTransforms.Clear();
            root.GetComponentsInChildren(true, m_TempTransforms);
            for (int i = 0; i < m_TempTransforms.Count; ++i)
            {
                Transform bone = m_TempTransforms[i];
                string boneName = bone.name;
                bool isNameEmpty = string.IsNullOrEmpty(boneName);
                if (!isNameEmpty)
                {
                    m_BoneByName[boneName] = bone;
                }
            }

            int partCount = m_MainLook.parts.Count;
            for (int i = 0; i < partCount; ++i)
            {
                CharacterAvatarPart part = m_MainLook.parts[i];
                bool isSuppressed = string.IsNullOrEmpty(part.materialListText);
                if (isSuppressed)
                {
                    continue;
                }

                string[] boneNames = boneNamesHolder.GetBoneNames(part.meshName);
                bool hasBoneNames = boneNames != null;
                if (!hasBoneNames)
                {
                    LogPartSkipped(part.meshName, "bonenames 缺少该部件的骨骼记录");
                    continue;
                }

                string bonePrefabName = ResolveBonePrefabName(part.partName, part.meshName);
                bool isSourceLoaded = TryEnsureBoneSourceLoaded(moduleName, bonePrefabName);
                if (!isSourceLoaded)
                {
                    continue;
                }

                Dictionary<string, Transform> sourceMap = m_BoneSourceMaps[bonePrefabName];
                Transform sourceRoot = m_BoneSourceRoots[bonePrefabName];
                for (int j = 0; j < boneNames.Length; ++j)
                {
                    string boneName = boneNames[j];
                    bool isBoneNameEmpty = string.IsNullOrEmpty(boneName);
                    if (isBoneNameEmpty)
                    {
                        continue;
                    }

                    bool hasLiveBone = m_BoneByName.ContainsKey(boneName);
                    if (hasLiveBone)
                    {
                        continue;
                    }

                    Transform sourceBone;
                    bool hasSourceBone = sourceMap.TryGetValue(boneName, out sourceBone);
                    if (!hasSourceBone)
                    {
                        STLogger.LogWarningF(
                            "[CharacterAssembler] 部件骨架 {0} 缺少骨骼 {1}", bonePrefabName, boneName);
                        continue;
                    }

                    EnsureBoneChain(sourceBone, sourceRoot, root, m_BoneByName);
                }
            }

            return true;
        }

        /// <summary>加载并索引一个部件骨架 prefab；已在本轮装配加载过时直接复用。</summary>
        /// <param name="moduleName">角色模块名。</param>
        /// <param name="bonePrefabName">部件骨架 prefab 名。</param>
        /// <returns>骨架 prefab 可用时返回 true。</returns>
        bool TryEnsureBoneSourceLoaded(string moduleName, string bonePrefabName)
        {
            bool hasSource = m_BoneSourceMaps.ContainsKey(bonePrefabName);
            if (hasSource)
            {
                return true;
            }

            GameObject prefab = LoadBonePrefabAsset(moduleName, bonePrefabName);
            bool isPrefabNull = prefab == null;
            if (isPrefabNull)
            {
                STLogger.LogWarningF(
                    "[CharacterAssembler] 缺少部件骨架 prefab：{0}/{1}", moduleName, bonePrefabName);
                return false;
            }

            m_TempTransforms.Clear();
            prefab.GetComponentsInChildren(true, m_TempTransforms);
            int transformCount = m_TempTransforms.Count;
            Dictionary<string, Transform> sourceMap =
                new Dictionary<string, Transform>(transformCount, StringComparer.Ordinal);
            for (int i = 0; i < transformCount; ++i)
            {
                Transform sourceTransform = m_TempTransforms[i];
                string transformName = sourceTransform.name;
                bool isNameEmpty = string.IsNullOrEmpty(transformName);
                bool hasSameName = sourceMap.ContainsKey(transformName);
                if (isNameEmpty || hasSameName)
                {
                    continue;
                }

                sourceMap.Add(transformName, sourceTransform);
            }

            m_BoneSourceMaps[bonePrefabName] = sourceMap;
            m_BoneSourceRoots[bonePrefabName] = prefab.transform;
            return true;
        }

        /// <summary>
        /// 把源骨架中缺失的骨骼及其父链按名称补进活骨架；遇到已存在的同名骨骼时复用，
        /// 复制局部变换以保持绑定姿势。
        /// </summary>
        /// <param name="sourceBone">源骨架中的目标骨骼。</param>
        /// <param name="sourceRoot">源骨架 prefab 根节点。</param>
        /// <param name="liveRoot">活骨架根节点。</param>
        /// <param name="liveMap">活骨架骨骼名映射，新增骨骼会写回该表。</param>
        /// <returns>活骨架中与源骨骼对应的 Transform。</returns>
        Transform EnsureBoneChain(
            Transform sourceBone,
            Transform sourceRoot,
            Transform liveRoot,
            Dictionary<string, Transform> liveMap)
        {
            bool isAtRoot = sourceBone == null || sourceBone == sourceRoot;
            if (isAtRoot)
            {
                return liveRoot;
            }

            string boneName = sourceBone.name;
            Transform existingBone;
            bool hasExisting = liveMap.TryGetValue(boneName, out existingBone);
            if (hasExisting)
            {
                return existingBone;
            }

            Transform sourceParent = sourceBone.parent;
            bool isParentRoot = sourceParent == null || sourceParent == sourceRoot;
            Transform liveParent = liveRoot;
            bool hasSourceParent = !isParentRoot;
            if (hasSourceParent)
            {
                liveParent = EnsureBoneChain(sourceParent, sourceRoot, liveRoot, liveMap);
            }

            GameObject newBoneObject = new GameObject(boneName);
            Transform newBone = newBoneObject.transform;
            newBone.SetParent(liveParent, false);
            newBone.localPosition = sourceBone.localPosition;
            newBone.localRotation = sourceBone.localRotation;
            newBone.localScale = sourceBone.localScale;
            liveMap[boneName] = newBone;
            return newBone;
        }

        /// <summary>根据部件槽位与网格名确定对应的部件骨架 prefab 名。</summary>
        /// <param name="partName">部件槽位名，例如 bodyp、eye、hair。</param>
        /// <param name="meshName">网格资源名。</param>
        /// <returns>部件骨架 prefab 名；眼、嘴、眉毛共用 exp 骨架。</returns>
        static string ResolveBonePrefabName(string partName, string meshName)
        {
            bool isEyeSlot = string.Equals(partName, "eye", StringComparison.Ordinal);
            bool isMouthSlot = string.Equals(partName, "mouth", StringComparison.Ordinal);
            bool isEyebrowSlot = string.Equals(partName, "eyebrow", StringComparison.Ordinal);
            bool isExpSlot = isEyeSlot || isMouthSlot || isEyebrowSlot;
            string bonePrefabName = isExpSlot ? CharacterAssetDefine.BONE_PREFAB_EXP : meshName;
            return bonePrefabName;
        }

        /// <summary>用组装完成的骨架创建运行时通用 Avatar。</summary>
        /// <param name="root">角色根节点（含 Animator 与全部骨骼）。</param>
        /// <returns>创建成功的 Avatar；失败时返回 null。</returns>
        static Avatar BuildRuntimeAvatar(GameObject root)
        {
            Avatar avatar = AvatarBuilder.BuildGenericAvatar(root, string.Empty);
            bool isAvatarNull = avatar == null;
            if (isAvatarNull)
            {
                STLogger.LogWarning("[CharacterAssembler] 运行时通用 Avatar 创建失败，角色将保持静态外观。");
            }

            return avatar;
        }
    }
}
