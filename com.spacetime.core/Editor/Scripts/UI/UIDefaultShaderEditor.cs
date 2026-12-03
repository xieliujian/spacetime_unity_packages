using ST.Core.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.Editor.UI
{
    /// <summary>
    /// 编辑器非运行状态下的默认 UI Shader 注册，保证 Scene 与 Game 视图预览和打包后一致。
    /// </summary>
    public static class UIDefaultShaderEditor
    {
        /// <summary>编辑器脚本加载后延迟注册，等资源导入完成再查找 Shader。</summary>
        [InitializeOnLoadMethod]
        static void RegisterOnEditorLoad()
        {
            EditorApplication.delayCall -= Register;
            EditorApplication.delayCall += Register;
        }

        static void Register()
        {
            EditorApplication.delayCall -= Register;
            UIDefaultShader.Register();
            RefreshGraphics();
        }

        static void RefreshGraphics()
        {
            Graphic[] graphics = Object.FindObjectsOfType<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic != null)
                {
                    graphic.SetMaterialDirty();
                }
            }

            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
        }
    }
}

