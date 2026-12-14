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
        }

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
