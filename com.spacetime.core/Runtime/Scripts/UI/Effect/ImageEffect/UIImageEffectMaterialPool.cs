using System.Collections.Generic;
using UnityEngine;

namespace ST.Core.UI
{
    /// <summary>
    /// 管理 UIImageEffect 使用的临时材质，减少频繁开关效果时的材质创建开销。
    /// </summary>
    internal static class UIImageEffectMaterialPool
    {
        // 限制池内保留的材质数量，避免大量组件销毁后长期占用显存。
        const int MAX_POOLED_MATERIAL_COUNT = 32;

        // 按后进先出顺序复用材质，优先命中最近归还的实例。
        static readonly Stack<Material> s_MaterialPool = new Stack<Material>();

        // 保存 Shader 默认材质模板，回收复用时先恢复贴图与参数默认值，避免跨组件串值。
        static Material s_DefaultMaterialTemplate;

        /// <summary>进入新运行会话时清空可能遗留的无引用材质。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPoolOnRuntimeLoad()
        {
            ClearPool();
        }

        /// <summary>获取与目标 Shader 匹配的可用材质。</summary>
        /// <param name="shader">动态材质使用的 Shader。</param>
        /// <param name="sourceTemplate">调用方提供的配置模板，允许为空。</param>
        /// <returns>可用的动态材质，Shader 为空时返回 null。</returns>
        internal static Material AcquireMaterial(Shader shader, Material sourceTemplate)
        {
            bool isShaderMissing = shader == null;
            if (isShaderMissing)
            {
                return null;
            }

            bool isSourceTemplateMatched =
                sourceTemplate != null && sourceTemplate.shader == shader;
            Material templateMaterial = sourceTemplate;
            if (!isSourceTemplateMatched)
            {
                templateMaterial = GetOrCreateDefaultMaterial(shader);
            }

            bool isTemplateMaterialMissing = templateMaterial == null;
            if (isTemplateMaterialMissing)
            {
                return null;
            }

            Material reusableMaterial = PopMatchingMaterial(shader);
            bool hasReusableMaterial = reusableMaterial != null;
            if (hasReusableMaterial)
            {
                // 归还的材质会保留上一组件写入的贴图，复用前恢复到该 Shader 的默认状态。
                reusableMaterial.CopyPropertiesFromMaterial(templateMaterial);
                return reusableMaterial;
            }

            Material createdMaterial = new Material(templateMaterial);
            createdMaterial.hideFlags = HideFlags.HideAndDontSave;
            return createdMaterial;
        }

        /// <summary>清理并归还动态材质。</summary>
        /// <param name="material">准备归还的动态材质。</param>
        internal static void ReleaseMaterial(Material material)
        {
            bool isMaterialMissing = material == null;
            if (isMaterialMissing)
            {
                return;
            }

            int pooledMaterialCount = s_MaterialPool.Count;
            bool isPoolFull = pooledMaterialCount >= MAX_POOLED_MATERIAL_COUNT;
            if (isPoolFull)
            {
                DestroyMaterial(material);
                return;
            }

            UIImageEffect.ResetEffectKeywords(material);
            s_MaterialPool.Push(material);
        }

        /// <summary>销毁池内全部材质与默认模板，供运行会话重置或测试隔离使用。</summary>
        internal static void ClearPool()
        {
            while (s_MaterialPool.Count > 0)
            {
                Material pooledMaterial = s_MaterialPool.Pop();
                bool isMaterialMissing = pooledMaterial == null;
                if (isMaterialMissing)
                {
                    continue;
                }

                DestroyMaterial(pooledMaterial);
            }

            Material templateMaterial = s_DefaultMaterialTemplate;
            s_DefaultMaterialTemplate = null;
            bool hasTemplateMaterial = templateMaterial != null;
            if (hasTemplateMaterial)
            {
                DestroyMaterial(templateMaterial);
            }
        }

        /// <summary>获取指定 Shader 的默认材质模板，Shader 切换时替换旧模板。</summary>
        /// <param name="shader">需要创建默认材质模板的 Shader。</param>
        /// <returns>默认材质模板，Shader 为空时返回 null。</returns>
        static Material GetOrCreateDefaultMaterial(Shader shader)
        {
            Material existingTemplate = s_DefaultMaterialTemplate;
            bool hasExistingTemplate = existingTemplate != null;
            bool hasMatchingShader = hasExistingTemplate && existingTemplate.shader == shader;
            if (hasMatchingShader)
            {
                return existingTemplate;
            }

            if (hasExistingTemplate)
            {
                s_DefaultMaterialTemplate = null;
                DestroyMaterial(existingTemplate);
            }

            Material createdTemplate = new Material(shader);
            createdTemplate.hideFlags = HideFlags.HideAndDontSave;
            s_DefaultMaterialTemplate = createdTemplate;
            return createdTemplate;
        }

        /// <summary>从池中取出 Shader 相同的材质，并销毁不匹配的旧材质。</summary>
        /// <param name="shader">本次需要匹配的 Shader。</param>
        /// <returns>匹配的材质，池内无可用实例时返回 null。</returns>
        static Material PopMatchingMaterial(Shader shader)
        {
            while (s_MaterialPool.Count > 0)
            {
                Material pooledMaterial = s_MaterialPool.Pop();
                bool isMaterialMissing = pooledMaterial == null;
                if (isMaterialMissing)
                {
                    continue;
                }

                bool hasExpectedShader = pooledMaterial.shader == shader;
                if (hasExpectedShader)
                {
                    return pooledMaterial;
                }

                // Shader 注册发生变化时不再复用旧材质，防止材质与关键字集合不匹配。
                DestroyMaterial(pooledMaterial);
            }

            return null;
        }

        /// <summary>按当前运行环境选择同步或延迟方式销毁材质。</summary>
        /// <param name="material">待销毁的材质。</param>
        static void DestroyMaterial(Material material)
        {
#if UNITY_EDITOR
            bool shouldDestroyImmediately = !Application.isPlaying;
            if (shouldDestroyImmediately)
            {
                Object.DestroyImmediate(material);
                return;
            }
#endif
            Object.Destroy(material);
        }
    }
}
