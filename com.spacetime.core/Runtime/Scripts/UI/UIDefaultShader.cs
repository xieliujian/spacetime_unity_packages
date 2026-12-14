using ST.Core.Logging;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.UI
{
    /// <summary>默认 UI Shader 注册器，从共享 Shader Bundle 加载后一次性更新 UGUI 默认材质。</summary>
    public static class UIDefaultShader
    {
        /// <summary>UI Shader 所在的共享 Bundle。</summary>
        const string UI_SHADER_BUNDLE = "depend/shader_ui.assetbundle"; // Shader 共享包

        /// <summary>ShaderContainer 资源名。</summary>
        const string SHADER_CONTAINER_ASSET = "ShaderContainer"; // 大类容器预制体资源名

        /// <summary>默认 UI Shader 名。</summary>
        const string UI_DEFAULT_SHADER_NAME = "SpaceTime/UI/Default"; // 目标默认 UI Shader

        static Shader s_OriginalShader; // 注册前共享默认材质使用的 Shader
        static bool s_IsRegistered; // 是否已成功注册

        /// <summary>从资源模块加载 UI Shader 并完成一次性注册。</summary>
        /// <param name="resourceModule">已初始化的资源模块。</param>
        public static void Register(ResourceModule resourceModule)
        {
            bool isRegistered = s_IsRegistered;
            if (isRegistered)
            {
                return;
            }

#if UNITY_EDITOR
            bool isEditorAssetDatabaseMode = !ResourceModule.useAssetBundle;
            if (isEditorAssetDatabaseMode)
            {
                return;
            }

#endif

            bool hasResourceModule = resourceModule != null;
            if (!hasResourceModule)
            {
                STLogger.LogError("注册默认 UI Shader 失败：ResourceModule 为空。");
                return;
            }

            object loadedContainer = resourceModule.LoadResourceSync(UI_SHADER_BUNDLE,
                SHADER_CONTAINER_ASSET, string.Empty, ResourceType.GameObject);
            GameObject containerObject = loadedContainer as GameObject;
            bool hasContainerObject = containerObject != null;
            ShaderContainer container = null;
            if (hasContainerObject)
            {
                container = containerObject.GetComponent<ShaderContainer>();
            }

            bool hasContainer = container != null;
            Shader shader = null;
            if (hasContainer)
            {
                shader = container.FindShader(UI_DEFAULT_SHADER_NAME);
            }

            bool hasShader = shader != null;
            if (!hasShader)
            {
                STLogger.LogErrorF("注册默认 UI Shader 失败：{0} 中找不到 {1}。",
                    UI_SHADER_BUNDLE, UI_DEFAULT_SHADER_NAME);
                return;
            }

            RegisterShader(shader);
        }

        /// <summary>使用已加载的 Shader 更新 UGUI 共享默认材质。</summary>
        /// <param name="shader">目标 UI Shader。</param>
        public static void RegisterShader(Shader shader)
        {
            bool hasShader = shader != null;
            if (!hasShader)
            {
                STLogger.LogError("注册默认 UI Shader 失败：Shader 为空。");
                return;
            }

            Material defaultMaterial = Graphic.defaultGraphicMaterial;
            bool hasDefaultMaterial = defaultMaterial != null;
            if (!hasDefaultMaterial)
            {
                STLogger.LogError("注册默认 UI Shader 失败：默认 UI 材质为空。");
                return;
            }

            bool isFirstRegister = !s_IsRegistered;
            if (isFirstRegister)
            {
                s_OriginalShader = defaultMaterial.shader;
            }

            Graphic.SetDefaultGraphicShader(shader);
            s_IsRegistered = true;
        }

        /// <summary>恢复注册前的 UGUI 默认 Shader。</summary>
        public static void Reset()
        {
            bool isRegistered = s_IsRegistered;
            if (!isRegistered)
            {
                return;
            }

            Material defaultMaterial = Graphic.defaultGraphicMaterial;
            bool hasDefaultMaterial = defaultMaterial != null;
            bool hasOriginalShader = s_OriginalShader != null;
            if (hasDefaultMaterial && hasOriginalShader)
            {
                Graphic.SetDefaultGraphicShader(s_OriginalShader);
            }

            s_OriginalShader = null;
            s_IsRegistered = false;
        }
    }
}
