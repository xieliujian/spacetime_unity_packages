using ST.Core.Logging;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.UI
{
    /// <summary>
    /// 默认 UI 材质 Shader 注册，由 UI 模块初始化时调用，编辑器与打包后的运行环境走同一条路径。
    /// </summary>
    public static class UIDefaultShader
    {
        /// <summary>把 core 包内的 UI Shader 注册为 UGUI 默认材质。</summary>
        public static void Register()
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

