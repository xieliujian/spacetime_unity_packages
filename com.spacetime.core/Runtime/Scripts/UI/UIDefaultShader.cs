using ST.Core.Logging;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.UI
{
    /// <summary>
    /// 默认 UI 材质 Shader 注册，在场景加载前把 UGUI 默认材质指向 core 包内的 UI Shader。
    /// </summary>
    public static class UIDefaultShader
    {
        /// <summary>场景加载前注册默认 UI Shader，保证首个 UI 创建前生效。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Shader uiShader = Shader.Find(UIDefine.UI_DEFAULT_SHADER_NAME);
            if (uiShader == null)
            {
                STLogger.LogWarningF("默认 UI Shader 未找到: {0}", UIDefine.UI_DEFAULT_SHADER_NAME);
                return;
            }

            Graphic.SetDefaultGraphicShader(uiShader);
        }
    }
}

