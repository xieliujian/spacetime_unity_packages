using ST.Core.Logging;
using ST.Core.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.Editor.UI
{
    /// <summary>编辑器预览用默认 UI Shader 注册，不进入播放器运行时。</summary>
    public static class UIDefaultShaderEditor
    {
        /// <summary>core 包内默认 UI Shader 路径。</summary>
        const string UI_DEFAULT_SHADER_PATH =
            "Packages/com.spacetime.core/Shaders/UI/Default/UIDefault.shader";

        /// <summary>编辑器脚本加载后延迟注册，等待 AssetDatabase 完成资源导入。</summary>
        [InitializeOnLoadMethod]
        static void RegisterOnEditorLoad()
        {
            EditorApplication.delayCall -= Register;
            EditorApplication.delayCall += Register;

            #region LR Modify xlj 退出播放后恢复编辑器默认 Shader 预览
            // 【新】播放器关闭时会恢复原 Shader，回到编辑态后重新注册包内 Shader。
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            #endregion
        }

        #region LR Modify xlj 退出播放后恢复编辑器默认 Shader 预览
        /// <summary>进入编辑态后重新注册 AssetDatabase 中的默认 UI Shader。</summary>
        /// <param name="state">播放模式状态变化。</param>
        static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            bool isEnteredEditMode = state == PlayModeStateChange.EnteredEditMode;
            if (!isEnteredEditMode)
            {
                return;
            }

            EditorApplication.delayCall -= Register;
            EditorApplication.delayCall += Register;
        }
        #endregion

        /// <summary>加载 core Shader 并更新编辑器共享默认材质。</summary>
        static void Register()
        {
            EditorApplication.delayCall -= Register;
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(UI_DEFAULT_SHADER_PATH);
            bool isShaderNull = shader == null;
            if (isShaderNull)
            {
                STLogger.LogWarningF("编辑器默认 UI Shader 缺失: {0}", UI_DEFAULT_SHADER_PATH);
                return;
            }

            UIDefaultShader.RegisterShader(shader);
            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
        }
    }
}
