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
        static bool s_IsRegistered; // 默认 UI Shader 是否已成功注册
        static bool s_IsImageEffectRegistered; // ImageEffect Shader 是否已成功注册

        /// <summary>从资源模块加载 UI Shader 并完成一次性注册。</summary>
        /// <param name="resourceModule">已初始化的资源模块。</param>
        public static void Register(ResourceModule resourceModule)
        {
            #region LR Modify xlj 注册UIImageEffect Shader
            // 原先只检查默认 UI Shader 的注册状态。 【旧】
            bool isDefaultShaderRegistered = s_IsRegistered; // 【新】
            bool isImageEffectRegistered = s_IsImageEffectRegistered; // 【新】
            bool areAllShadersRegistered = isDefaultShaderRegistered && isImageEffectRegistered; // 【新】
            if (areAllShadersRegistered)
            {
                return;
            }
            #endregion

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
                #region LR Modify xlj 注册UIImageEffect Shader
                // 【旧】STLogger.LogError("注册默认 UI Shader 失败：ResourceModule 为空。");
                STLogger.LogError("注册 UI Shader 失败：ResourceModule 为空。"); // 【新】
                #endregion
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
            #region LR Modify xlj 注册UIImageEffect Shader
            // 原先只要默认 UI Shader 缺失就直接返回。 【旧】
            // 【新】默认 Shader 与 ImageEffect Shader 独立判断，已由编辑器注册过的默认 Shader 不重复查找。
            bool shouldRegisterDefaultShader = !isDefaultShaderRegistered; // 【新】
            Shader shader = null;
            if (hasContainer && shouldRegisterDefaultShader)
            {
                shader = container.FindShader(UI_DEFAULT_SHADER_NAME);
            }

            bool hasShader = shader != null;
            // Shader 从 WebGL Bundle 加载后仍需检查 isSupported；若资源目标不兼容，
            // 例如生成 GLSL ES 3.10，则保留 UGUI 原默认 Shader，避免整页替换为不可用 Shader 后变洋红。
            bool isDefaultShaderSupported = hasShader && shader.isSupported;
            STLogger.LogInfoF("[UI] 默认 UI Shader 载入：{0}，Found={1}，Supported={2}",
                UI_DEFAULT_SHADER_NAME, hasShader, isDefaultShaderSupported);
            if (shouldRegisterDefaultShader)
            {
                if (isDefaultShaderSupported)
                {
                    RegisterShader(shader);
                }
                else if (hasShader)
                {
                    STLogger.LogErrorF("注册默认 UI Shader 跳过：{0} 在当前 GPU 不受支持，继续使用原默认 Shader。",
                        UI_DEFAULT_SHADER_NAME);
                }
                else
                {
                    STLogger.LogErrorF("注册默认 UI Shader 失败：{0} 中找不到 {1}。",
                        UI_SHADER_BUNDLE, UI_DEFAULT_SHADER_NAME);
                }
            }
            #endregion

            #region LR Modify xlj 注册UIImageEffect Shader
            // 原先加载 UI 容器后未注册 ImageEffect Shader。 【旧】
            // 【新】Bundle 模式下显式注入同一 ShaderContainer 中的 ImageEffect Shader。
            bool shouldRegisterImageEffectShader = !isImageEffectRegistered;
            if (shouldRegisterImageEffectShader)
            {
                Shader imageEffectShader = null;
                if (hasContainer)
                {
                    imageEffectShader = container.FindShader(UIImageEffect.SHADER_NAME);
                }

                bool hasImageEffectShader = imageEffectShader != null;
                // ImageEffect 同样只在当前 GPU 支持时注入，避免将无效材质 Shader 注册到运行时静态入口。
                bool isImageEffectSupported = hasImageEffectShader && imageEffectShader.isSupported;
                STLogger.LogInfoF("[UI] ImageEffect Shader 载入：{0}，Found={1}，Supported={2}",
                    UIImageEffect.SHADER_NAME, hasImageEffectShader, isImageEffectSupported);
                if (isImageEffectSupported)
                {
                    UIImageEffect.RegisterShader(imageEffectShader);
                    s_IsImageEffectRegistered = true;
                }
                else if (hasImageEffectShader)
                {
                    STLogger.LogErrorF("注册 UI ImageEffect Shader 跳过：{0} 在当前 GPU 不受支持。",
                        UIImageEffect.SHADER_NAME);
                }
                else
                {
                    STLogger.LogErrorF("注册 UI ImageEffect Shader 失败：{0} 中找不到 {1}。",
                        UI_SHADER_BUNDLE, UIImageEffect.SHADER_NAME);
                }
            }
            #endregion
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
            #region LR Modify xlj 重置UIImageEffect Shader注册
            // 原先仅恢复 UGUI 默认 Shader。 【旧】
            // 【新】Shader Bundle 卸载前同步清理 ImageEffect 的静态引用。
            UIImageEffect.ResetRegisteredShader();
            s_IsImageEffectRegistered = false;
            #endregion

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
