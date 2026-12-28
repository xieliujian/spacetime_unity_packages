using System;
using System.Collections.Generic;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core
{
    /// <summary>已装配完成的角色实例视图，持有根节点、Animator、部件渲染器与运行时 Avatar 的释放职责。</summary>
    public sealed class CharacterView
    {
        /// <summary>角色根节点，未装配或已销毁时为 null。</summary>
        GameObject m_Root;

        /// <summary>根节点上的 Animator，用于播放控制器状态。</summary>
        Animator m_Animator;

        /// <summary>装配时创建的运行时 Avatar；销毁视图时一并释放。</summary>
        Avatar m_Avatar;

        /// <summary>按网格名索引的部件蒙皮渲染器，供后续外观调整查询。</summary>
        readonly Dictionary<string, SkinnedMeshRenderer> m_Renderers =
            new Dictionary<string, SkinnedMeshRenderer>(16, StringComparer.Ordinal);

        /// <summary>角色根节点；未装配或已销毁时返回 null。</summary>
        public GameObject gameObject
        {
            get { return m_Root; }
        }

        /// <summary>角色根节点 Transform；未装配或已销毁时返回 null。</summary>
        public Transform transform
        {
            get
            {
                bool hasRoot = m_Root != null;
                Transform rootTransform = hasRoot ? m_Root.transform : null;
                return rootTransform;
            }
        }

        /// <summary>角色根节点上的 Animator；未装配或已销毁时返回 null。</summary>
        public Animator animator
        {
            get { return m_Animator; }
        }

        /// <summary>已绑定成功的部件渲染器数量。</summary>
        public int rendererCount
        {
            get { return m_Renderers.Count; }
        }

        /// <summary>创建角色视图，仅供 <see cref="CharacterAssembler"/> 在装配完成后调用。</summary>
        /// <param name="root">角色根节点。</param>
        /// <param name="animator">根节点上的 Animator。</param>
        /// <param name="avatar">运行时创建的 Avatar，可为 null。</param>
        internal CharacterView(GameObject root, Animator animator, Avatar avatar)
        {
            m_Root = root;
            m_Animator = animator;
            m_Avatar = avatar;
        }

        /// <summary>登记一个已绑定完成的部件渲染器。</summary>
        /// <param name="meshName">部件网格名。</param>
        /// <param name="renderer">已设置网格、材质与骨骼的蒙皮渲染器。</param>
        internal void RegisterRenderer(string meshName, SkinnedMeshRenderer renderer)
        {
            bool isValueInvalid = string.IsNullOrEmpty(meshName) || renderer == null;
            if (isValueInvalid)
            {
                return;
            }

            m_Renderers[meshName] = renderer;
        }

        /// <summary>按网格名查询部件渲染器。</summary>
        /// <param name="meshName">部件网格名，例如 bodyp00003。</param>
        /// <returns>对应的蒙皮渲染器；不存在时返回 null。</returns>
        public SkinnedMeshRenderer GetRenderer(string meshName)
        {
            SkinnedMeshRenderer renderer = null;
            bool hasMeshName = !string.IsNullOrEmpty(meshName);
            bool isRootValid = m_Root != null;
            if (hasMeshName && isRootValid)
            {
                m_Renderers.TryGetValue(meshName, out renderer);
            }

            return renderer;
        }

        /// <summary>播放图层 0 的指定控制器状态。</summary>
        /// <param name="stateName">控制器状态名，例如 com_idle01。</param>
        /// <param name="normalizedTime">起始归一化时间，0 表示从片段开头播放。</param>
        /// <returns>状态存在且成功调用 Play 时返回 true。</returns>
        public bool PlayState(string stateName, float normalizedTime = 0f)
        {
            bool isPlayed = false;
            bool hasAnimator = m_Animator != null;
            bool hasStateName = !string.IsNullOrEmpty(stateName);
            bool hasController = hasAnimator && m_Animator.runtimeAnimatorController != null;
            bool canPlay = hasController && hasStateName;
            if (canPlay)
            {
                int stateHash = Animator.StringToHash(stateName);
                bool hasState = m_Animator.HasState(0, stateHash);
                if (hasState)
                {
                    m_Animator.Play(stateHash, 0, normalizedTime);
                    isPlayed = true;
                }
                else
                {
                    STLogger.LogWarningF("[CharacterView] 动画控制器缺少状态：{0}", stateName);
                }
            }

            return isPlayed;
        }

        /// <summary>销毁角色根节点与运行时创建的 Avatar，并清空视图引用。</summary>
        public void Destroy()
        {
            bool hasRoot = m_Root != null;
            if (hasRoot)
            {
                GameObject rootObject = m_Root;
                DestroyObject(rootObject);
            }

            bool hasAvatar = m_Avatar != null;
            if (hasAvatar)
            {
                Avatar avatar = m_Avatar;
                DestroyObject(avatar);
            }

            m_Root = null;
            m_Animator = null;
            m_Avatar = null;
            m_Renderers.Clear();
        }

        /// <summary>按运行模式选择延迟销毁或立即销毁 Unity 对象。</summary>
        /// <param name="target">待销毁对象。</param>
        static void DestroyObject(UnityEngine.Object target)
        {
            bool isTargetNull = target == null;
            if (isTargetNull)
            {
                return;
            }

            bool isPlaying = Application.isPlaying;
            if (isPlaying)
            {
                UnityEngine.Object.Destroy(target);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
