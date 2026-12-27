using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// 角色 zout 导出器（partial）：把动画 FBX 的片段导出为独立 .anim，
    /// 并按片段清单生成通用动作控制器 com_controller.controller。
    /// </summary>
    public static partial class CharacterZoutExporter
    {
        /// <summary>把 animation/com 下的动画 FBX 片段导出为独立 .anim。</summary>
        /// <param name="animDir">动画 FBX 源目录。</param>
        /// <param name="animOutputDir">zout 动画输出目录。</param>
        /// <returns>按导出顺序排列的片段名列表。</returns>
        static List<string> ExportAnimations(string animDir, string animOutputDir)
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
                string clipPath = animOutputDir + "/" + clipName + CharacterZoutDefine.EXT_ANIM;
                AnimationClip clipCopy = CreateAnimationClipCopy(sourceClip, clipName);

                // 旧版导出用 Instantiate 生成的是 PreviewAnimationClip（类 1108），无法进包，这里删除重建
                bool isLegacyPreviewClip = IsLegacyPreviewAnimationClip(clipPath);
                if (isLegacyPreviewClip)
                {
                    AssetDatabase.DeleteAsset(clipPath);
                }

                // 已存在时原地覆盖内容，保留原 GUID 与 Bundle 名，避免重跑导出改 meta
                AnimationClip existingClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                bool hasExisting = existingClip != null;
                if (hasExisting)
                {
                    EditorUtility.CopySerialized(clipCopy, existingClip);
                    EditorUtility.SetDirty(existingClip);
                    UnityEngine.Object.DestroyImmediate(clipCopy);
                }
                else
                {
                    AssetDatabase.CreateAsset(clipCopy, clipPath);
                }

                clipNames.Add(clipName);
            }

            return clipNames;
        }

        /// <summary>把动画 FBX 里的片段复制成可独立保存为资产的 AnimationClip。</summary>
        /// <param name="sourceClip">动画 FBX 里的源片段。</param>
        /// <param name="clipName">输出片段名。</param>
        /// <returns>可写入 .anim 资产的动画片段副本。</returns>
        static AnimationClip CreateAnimationClipCopy(AnimationClip sourceClip, string clipName)
        {
            // 不能用 Object.Instantiate 或 CopySerialized：导入片段两者都拿不到曲线数据，
            // Instantiate 得到的是编辑器预览类 PreviewAnimationClip（打包时被丢弃），CopySerialized 得到空片段
            AnimationClip clipCopy = new AnimationClip();
            clipCopy.name = clipName;
            clipCopy.frameRate = sourceClip.frameRate;
            clipCopy.wrapMode = sourceClip.wrapMode;
            clipCopy.legacy = sourceClip.legacy;

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(sourceClip);
            AnimationUtility.SetAnimationClipSettings(clipCopy, settings);

            // 逐条搬运曲线绑定（位移 / 旋转 / 缩放 / 浮点）与对象引用曲线
            EditorCurveBinding[] curveBindings = AnimationUtility.GetCurveBindings(sourceClip);
            for (int i = 0; i < curveBindings.Length; ++i)
            {
                EditorCurveBinding binding = curveBindings[i];
                AnimationCurve curve = AnimationUtility.GetEditorCurve(sourceClip, binding);
                AnimationUtility.SetEditorCurve(clipCopy, binding, curve);
            }

            EditorCurveBinding[] referenceBindings = AnimationUtility.GetObjectReferenceCurveBindings(sourceClip);
            for (int i = 0; i < referenceBindings.Length; ++i)
            {
                EditorCurveBinding binding = referenceBindings[i];
                ObjectReferenceKeyframe[] keyframes = AnimationUtility.GetObjectReferenceCurve(sourceClip, binding);
                AnimationUtility.SetObjectReferenceCurve(clipCopy, binding, keyframes);
            }

            AnimationEvent[] events = AnimationUtility.GetAnimationEvents(sourceClip);
            bool hasEvents = events.Length > 0;
            if (hasEvents)
            {
                AnimationUtility.SetAnimationEvents(clipCopy, events);
            }

            return clipCopy;
        }

        /// <summary>判断 .anim 资产是否为旧版导出留下的 PreviewAnimationClip（无法进包，需要删除重建）。</summary>
        /// <param name="clipPath">.anim 资产路径。</param>
        /// <returns>是旧版预览片段时返回 true。</returns>
        static bool IsLegacyPreviewAnimationClip(string clipPath)
        {
            string metaPath = clipPath + ".meta";
            bool hasMeta = File.Exists(metaPath);
            if (!hasMeta)
            {
                return false;
            }

            string metaContent = File.ReadAllText(metaPath);
            bool isRealClip = metaContent.IndexOf(
                CharacterZoutDefine.ANIMATION_CLIP_ID_MARK,
                StringComparison.Ordinal) >= 0;
            bool isLegacy = !isRealClip;
            return isLegacy;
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
        /// <param name="animOutputDir">zout 动画目录（控制器与片段同目录）。</param>
        /// <param name="animationNames">已导出的片段名列表。</param>
        static void ExportAnimatorController(string animOutputDir, List<string> animationNames)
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
                AnimatorState entryState = AddControllerState(stateMachine, animOutputDir, animationNames[entryIndex]);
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

                AddControllerState(stateMachine, animOutputDir, animationNames[i]);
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

        /// <summary>为控制器基础层追加一个状态，并把 zout 动画片段绑定为它的 Motion。</summary>
        /// <param name="stateMachine">目标状态机。</param>
        /// <param name="clipDir">zout 动画片段所在目录。</param>
        /// <param name="clipName">片段名。</param>
        /// <returns>新建的状态。</returns>
        static AnimatorState AddControllerState(AnimatorStateMachine stateMachine, string clipDir, string clipName)
        {
            string clipPath = clipDir + "/" + clipName + CharacterZoutDefine.EXT_ANIM;
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool isClipNull = clip == null;
            if (isClipNull)
            {
                throw new Exception(CharacterZoutDefine.ERR_ANIM_CLIP_MISSING + clipPath);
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
