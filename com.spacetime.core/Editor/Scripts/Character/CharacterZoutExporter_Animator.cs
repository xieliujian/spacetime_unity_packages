using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// 角色 zout 导出器（partial）：收集动画 FBX 内的正式片段，
    /// 并按片段清单生成直接引用 FBX 子片段的通用动作控制器 com_controller.controller。
    /// </summary>
    public static partial class CharacterZoutExporter
    {
        /// <summary>收集 animation/com 下动画 FBX 的正式片段名，不复制曲线到独立 .anim。</summary>
        /// <param name="animDir">动画 FBX 源目录。</param>
        /// <returns>按 FBX 顺序排列的片段名列表。</returns>
        static List<string> CollectAnimationClipNames(string animDir)
        {
            List<string> clipNames = new List<string>();
            bool isDirExists = AssetDatabase.IsValidFolder(animDir);
            if (!isDirExists)
            {
                return clipNames;
            }

            List<string> fbxPaths = CollectFbxFiles(animDir);
            for (int i = 0; i < fbxPaths.Count; ++i)
            {
                string fbxPath = fbxPaths[i];
                AnimationClip sourceClip = FindFirstAnimationClip(fbxPath);
                bool isClipNull = sourceClip == null;
                if (isClipNull)
                {
                    Debug.LogWarning(CharacterZoutDefine.LOG_ANIMATION_CLIP_MISSING + fbxPath);
                    continue;
                }

                string clipName = Path.GetFileNameWithoutExtension(fbxPath);
                clipNames.Add(clipName);
            }

            return clipNames;
        }

        /// <summary>删除 zout 动画目录中旧版导出的独立 .anim 资产，避免重复打包与仓库膨胀。</summary>
        /// <param name="animOutputDir">zout 动画输出目录。</param>
        /// <returns>实际删除的独立 .anim 资产数量。</returns>
        static int RemoveGeneratedAnimationClipAssets(string animOutputDir)
        {
            string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { animOutputDir });
            int removedCount = 0;
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                bool isAnimAsset = assetPath.EndsWith(
                    CharacterZoutDefine.EXT_ANIM,
                    StringComparison.OrdinalIgnoreCase);
                if (!isAnimAsset)
                {
                    continue;
                }

                bool isDeleted = AssetDatabase.DeleteAsset(assetPath);
                if (isDeleted)
                {
                    removedCount++;
                }
            }

            return removedCount;
        }

        /// <summary>
        /// 在 FBX 子资产中查找正式 AnimationClip：跳过导入器附带的 __preview__ 预览片段，
        /// 优先取与 FBX 同名的片段，找不到同名片段时退回第一个非预览片段。
        /// </summary>
        /// <param name="fbxPath">动画 FBX 的资源路径。</param>
        /// <returns>正式动画片段；没有时返回 null。</returns>
        static AnimationClip FindFirstAnimationClip(string fbxPath)
        {
            string expectedName = Path.GetFileNameWithoutExtension(fbxPath);
            AnimationClip selectedClip = null;
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            for (int i = 0; i < assets.Length; ++i)
            {
                AnimationClip clip = assets[i] as AnimationClip;
                bool isClip = clip != null;
                if (!isClip)
                {
                    continue;
                }

                bool isPreviewClip = clip.name.StartsWith(
                    CharacterZoutDefine.ANIMATION_PREVIEW_CLIP_PREFIX,
                    StringComparison.Ordinal);
                if (isPreviewClip)
                {
                    continue;
                }

                bool isExpectedName = clip.name == expectedName;
                if (isExpectedName)
                {
                    selectedClip = clip;
                    break;
                }

                bool hasSelected = selectedClip != null;
                if (!hasSelected)
                {
                    selectedClip = clip;
                }
            }

            return selectedClip;
        }

        /// <summary>
        /// 生成通用动作控制器：Base 层内每个片段一个状态，状态名取片段名去掉角色前缀，
        /// 默认状态优先取 com idle01，没有时退回第一个片段。
        /// </summary>
        /// <param name="animDir">动画 FBX 源目录。</param>
        /// <param name="animOutputDir">zout 动画目录（控制器输出目录）。</param>
        /// <param name="animationNames">动画片段名列表。</param>
        static void ExportAnimatorController(string animDir, string animOutputDir, List<string> animationNames)
        {
            string controllerPath = animOutputDir + "/" + CharacterZoutDefine.FILE_CONTROLLER;
            string metaPath = controllerPath + ".meta";
            string previousMeta = string.Empty;
            bool hasPreviousMeta = File.Exists(metaPath);
            if (hasPreviousMeta)
            {
                previousMeta = File.ReadAllText(metaPath);
            }

            AnimatorController existingController = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            bool hasExisting = existingController != null;
            if (hasExisting)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorControllerLayer[] layers = controller.layers;
            AnimatorControllerLayer baseLayer = layers[0];
            baseLayer.name = CharacterZoutDefine.CONTROLLER_LAYER_BASE;
            layers[0] = baseLayer;
            controller.layers = layers;

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            int entryIndex = FindControllerEntryClipIndex(animationNames);
            int stateCount = 0;
            if (entryIndex >= 0)
            {
                AnimatorState entryState = AddControllerState(stateMachine, animDir, animationNames[entryIndex]);
                stateMachine.defaultState = entryState;
                stateCount++;
            }

            for (int i = 0; i < animationNames.Count; ++i)
            {
                bool isEntry = i == entryIndex;
                if (isEntry)
                {
                    continue;
                }

                AddControllerState(stateMachine, animDir, animationNames[i]);
                stateCount++;
            }

            AssetDatabase.SaveAssets();

            // CreateAnimatorControllerAtPath 会重建 .meta，这里还原旧 .meta 以保持 GUID 与 Bundle 名不变
            if (hasPreviousMeta)
            {
                File.WriteAllText(metaPath, previousMeta);
                AssetDatabase.ImportAsset(controllerPath);
            }

            string message = string.Format(
                CharacterZoutDefine.LOG_CONTROLLER_SUMMARY,
                CharacterZoutDefine.FILE_CONTROLLER,
                stateCount);
            Debug.Log(message);
        }

        /// <summary>为控制器基础层追加一个状态，并把动画 FBX 内的正式片段绑定为它的 Motion。</summary>
        /// <param name="stateMachine">目标状态机。</param>
        /// <param name="animDir">动画 FBX 源目录。</param>
        /// <param name="clipName">片段名。</param>
        /// <returns>新建的状态。</returns>
        static AnimatorState AddControllerState(AnimatorStateMachine stateMachine, string animDir, string clipName)
        {
            string fbxPath = animDir + "/" + clipName + CharacterZoutDefine.EXT_FBX;
            AnimationClip clip = FindFirstAnimationClip(fbxPath);
            bool isClipNull = clip == null;
            if (isClipNull)
            {
                throw new Exception(CharacterZoutDefine.ERR_ANIM_CLIP_MISSING + fbxPath);
            }

            string stateName = GetStateNameByClipName(clipName);
            AnimatorState state = stateMachine.AddState(stateName);
            state.motion = clip;
            state.writeDefaultValues = true;
            return state;
        }

        /// <summary>取片段名去掉角色前缀后的状态名（例如 c001_com_idle01 → com_idle01）。</summary>
        /// <param name="clipName">片段名。</param>
        /// <returns>控制器状态名。</returns>
        static string GetStateNameByClipName(string clipName)
        {
            int underscoreIndex = clipName.IndexOf("_", StringComparison.Ordinal);
            bool hasUnderscore = underscoreIndex >= 0;
            if (!hasUnderscore)
            {
                return clipName;
            }

            string stateName = clipName.Substring(underscoreIndex + 1);
            return stateName;
        }

        /// <summary>在片段清单里找默认状态用的片段下标（优先 com idle01，没有时取第一个）。</summary>
        /// <param name="animationNames">片段名列表。</param>
        /// <returns>片段下标；清单为空时返回 -1。</returns>
        static int FindControllerEntryClipIndex(List<string> animationNames)
        {
            for (int i = 0; i < animationNames.Count; ++i)
            {
                string clipName = animationNames[i];
                int keywordIndex = clipName.IndexOf(
                    CharacterZoutDefine.CONTROLLER_ENTRY_CLIP_KEY,
                    StringComparison.Ordinal);
                bool isEntryClip = keywordIndex >= 0;
                if (isEntryClip)
                {
                    return i;
                }
            }

            bool hasAnyClip = animationNames.Count > 0;
            if (hasAnyClip)
            {
                return 0;
            }

            return -1;
        }
    }
}
