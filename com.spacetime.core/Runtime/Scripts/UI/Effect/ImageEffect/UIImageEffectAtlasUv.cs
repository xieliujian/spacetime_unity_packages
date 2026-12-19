using ST.Core.Logging;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace ST.Core.UI
{
    /// <summary>
    /// 将 Sprite 在纹理中的像素区域转换为 Shader 使用的规范化图集 UV 范围。
    /// </summary>
    [ExecuteInEditMode]
    [DisallowMultipleComponent]
    [AddComponentMenu("SpaceTime/UI/Image Effect Atlas UV")]
    public sealed class UIImageEffectAtlasUv : MonoBehaviour
    {
        // 缓存四个图集范围属性 ID，避免刷新时重复计算。
        static readonly int s_MinXPropertyId = Shader.PropertyToID("_MinXUV");
        static readonly int s_MaxXPropertyId = Shader.PropertyToID("_MaxXUV");
        static readonly int s_MinYPropertyId = Shader.PropertyToID("_MinYUV");
        static readonly int s_MaxYPropertyId = Shader.PropertyToID("_MaxYUV");

        // 控制运行时是否在每帧开始前重新写入图集 UV。
        [SerializeField] bool m_UpdateEveryFrame;

        // 允许渲染目标在运行时生成材质实例，避免修改共享材质资产。
        [Tooltip("使用 SpriteRenderer 或 UGUI Image 时，运行时是否改用独立材质实例写入 UV。")]
        [SerializeField] bool m_UseMaterialInstanceIfPossible = true;

        // 缓存的 Renderer 引用，用于读写 SpriteRenderer 的材质。
        Renderer m_Renderer;

        // 缓存的 SpriteRenderer 引用，用于读取当前 Sprite。
        SpriteRenderer m_SpriteRenderer;

        // 缓存的 UGUI Image 引用，用于读取当前 Sprite 并写入独立材质。
        Image m_Image;

        // 缓存的 ImageEffect 引用，存在时直接写入其 UGUI 修改材质。
        UIImageEffect m_UiEffect;

        // UGUI Image 运行时创建的私有材质实例，避免污染共享材质。
        Material m_ImageMaterialInstance;

        // 创建私有材质前缓存的 Image 原始共享材质，销毁组件时恢复。
        Material m_OriginalImageMaterial;

        // 标记当前目标是否为 UGUI Image，以选择对应的材质写入路径。
        bool m_IsUiImage;

        // 记录单次刷新是否已完成，避免编辑模式下关闭组件导致预制体状态变化。
        [System.NonSerialized] bool m_HasCompletedOneShotRefresh;

        /// <summary>初始化时解析并缓存同节点上的渲染组件。</summary>
        void Awake()
        {
            ResolveRenderTarget();
        }

        /// <summary>逐帧模式启用后立即同步一次，单次模式等待 LateUpdate 读取动态材质。</summary>
        void Start()
        {
            m_HasCompletedOneShotRefresh = false;
            bool shouldRefreshImmediately = m_UpdateEveryFrame;
            if (shouldRefreshImmediately)
            {
                RefreshAtlasUvs();
            }
        }

        /// <summary>每次重新启用组件时允许再执行一次单次刷新。</summary>
        void OnEnable()
        {
            m_HasCompletedOneShotRefresh = false;
        }

        /// <summary>在编辑器添加组件时缓存渲染目标，实际刷新延后到材质准备完成。</summary>
        void Reset()
        {
            ResolveRenderTarget();
        }

        /// <summary>按配置在每帧刷新图集 UV。</summary>
        void Update()
        {
            bool shouldRefreshAtlasUvs = m_UpdateEveryFrame;
            if (shouldRefreshAtlasUvs)
            {
                RefreshAtlasUvs();
            }
        }

        /// <summary>单次刷新延后到所有 Update 之后，确保 UIImageEffect 已创建动态材质。</summary>
        void LateUpdate()
        {
            bool shouldRefreshOnce = !m_UpdateEveryFrame && !m_HasCompletedOneShotRefresh;
            if (!shouldRefreshOnce)
            {
                return;
            }

            RefreshAtlasUvs();
            m_HasCompletedOneShotRefresh = true;
            bool shouldDisableAfterRuntimeRefresh = Application.isPlaying;
            if (shouldDisableAfterRuntimeRefresh)
            {
                enabled = false;
            }
        }

        /// <summary>销毁运行时私有材质实例并恢复 Image 原始材质引用。</summary>
        void OnDestroy()
        {
            Material imageMaterialInstance = m_ImageMaterialInstance;
            m_ImageMaterialInstance = null;
            bool hasImageMaterialInstance = imageMaterialInstance != null;
            if (!hasImageMaterialInstance)
            {
                return;
            }

            bool hasImage = m_Image != null;
            if (hasImage)
            {
                m_Image.material = m_OriginalImageMaterial;
            }

            DestroyPrivateMaterial(imageMaterialInstance);
        }

        /// <summary>重新计算当前 Sprite 的图集 UV 并写入目标材质。</summary>
        /// <returns>成功写入图集 UV 时返回 true。</returns>
        public bool RefreshAtlasUvs()
        {
            bool hasRenderTarget = ResolveRenderTarget();
            if (!hasRenderTarget)
            {
                LogMissingRenderTarget();
                return false;
            }

            Sprite targetSprite = GetTargetSprite();
            bool isSpriteMissing = targetSprite == null;
            if (isSpriteMissing)
            {
                STLogger.LogWarningF("UIImageEffectAtlasUv 节点 {0} 没有可用的 Sprite。", gameObject.name);
                return false;
            }

            Texture spriteTexture = targetSprite.texture;
            bool isSpriteTextureMissing = spriteTexture == null;
            if (isSpriteTextureMissing)
            {
                STLogger.LogWarningF("UIImageEffectAtlasUv 节点 {0} 的 Sprite 缺少纹理。", gameObject.name);
                return false;
            }

            Material targetMaterial = GetTargetMaterial();
            bool isTargetMaterialMissing = targetMaterial == null;
            if (isTargetMaterialMissing)
            {
                STLogger.LogWarningF("UIImageEffectAtlasUv 节点 {0} 缺少可写入图集 UV 的独立材质。", gameObject.name);
                return false;
            }

            Vector4 outerUv = DataUtility.GetOuterUV(targetSprite);
            float minX = outerUv.x;
            float maxX = outerUv.z;
            float minY = outerUv.y;
            float maxY = outerUv.w;
            targetMaterial.SetFloat(s_MinXPropertyId, minX);
            targetMaterial.SetFloat(s_MaxXPropertyId, maxX);
            targetMaterial.SetFloat(s_MinYPropertyId, minY);
            targetMaterial.SetFloat(s_MaxYPropertyId, maxY);
            bool isAtlasUvApplied = true;
            return isAtlasUvApplied;
        }

        /// <summary>将目标材质上的图集 UV 恢复为完整纹理范围。</summary>
        [ContextMenu("重置图集 UV")]
        public void ResetAtlasUvs()
        {
            bool hasRenderTarget = ResolveRenderTarget();
            if (!hasRenderTarget)
            {
                LogMissingRenderTarget();
                return;
            }

            Material targetMaterial = GetTargetMaterial();
            bool isTargetMaterialMissing = targetMaterial == null;
            if (isTargetMaterialMissing)
            {
                STLogger.LogWarningF("UIImageEffectAtlasUv 节点 {0} 缺少可重置图集 UV 的独立材质。", gameObject.name);
                return;
            }

            targetMaterial.SetFloat(s_MinXPropertyId, 0f);
            targetMaterial.SetFloat(s_MaxXPropertyId, 1f);
            targetMaterial.SetFloat(s_MinYPropertyId, 0f);
            targetMaterial.SetFloat(s_MaxYPropertyId, 1f);
        }

        /// <summary>设置是否逐帧刷新图集 UV，开启时立即刷新并重新启用组件。</summary>
        /// <param name="everyFrame">true 表示每帧刷新，false 表示仅在 Start 等时机刷新。</param>
        public void SetUpdateEveryFrame(bool everyFrame)
        {
            m_UpdateEveryFrame = everyFrame;
            m_HasCompletedOneShotRefresh = false;
            bool shouldRefreshNow = everyFrame;
            bool isComponentDisabled = !enabled;
            if (isComponentDisabled)
            {
                enabled = true;
            }

            if (!shouldRefreshNow)
            {
                return;
            }

            RefreshAtlasUvs();
        }

        /// <summary>解析并缓存 SpriteRenderer 或 UGUI Image 目标。</summary>
        /// <returns>找到可用于读取 Sprite 的渲染目标时返回 true。</returns>
        bool ResolveRenderTarget()
        {
            bool hasCachedSpriteRenderer = m_SpriteRenderer != null;
            if (hasCachedSpriteRenderer)
            {
                bool hasCachedRenderer = m_Renderer != null;
                if (!hasCachedRenderer)
                {
                    m_Renderer = GetComponent<Renderer>();
                }

                m_IsUiImage = false;
                bool hasResolvedRenderer = m_Renderer != null;
                return hasResolvedRenderer;
            }

            bool hasCachedImage = m_Image != null;
            if (hasCachedImage)
            {
                bool hasCachedUiEffect = m_UiEffect != null;
                if (!hasCachedUiEffect)
                {
                    m_UiEffect = GetComponent<UIImageEffect>();
                }
                m_IsUiImage = true;
                return true;
            }

            m_SpriteRenderer = GetComponent<SpriteRenderer>();
            bool hasSpriteRenderer = m_SpriteRenderer != null;
            if (hasSpriteRenderer)
            {
                m_Renderer = GetComponent<Renderer>();
                m_IsUiImage = false;
                m_UiEffect = null;
                bool hasRenderer = m_Renderer != null;
                return hasRenderer;
            }

            m_Image = GetComponent<Image>();
            m_UiEffect = GetComponent<UIImageEffect>();
            m_IsUiImage = m_Image != null;
            bool hasImage = m_IsUiImage;
            return hasImage;
        }

        /// <summary>读取当前渲染目标上的 Sprite。</summary>
        /// <returns>当前 Sprite，目标缺失时返回 null。</returns>
        Sprite GetTargetSprite()
        {
            bool isUiTarget = m_IsUiImage;
            if (isUiTarget)
            {
                Sprite imageSprite = m_Image.sprite;
                return imageSprite;
            }

            Sprite rendererSprite = m_SpriteRenderer.sprite;
            return rendererSprite;
        }

        /// <summary>获取当前目标应写入的材质，运行时按配置避免直接修改共享资产。</summary>
        /// <returns>可用于写入图集 UV 的材质，无有效材质时返回 null。</returns>
        Material GetTargetMaterial()
        {
            bool isUiTarget = m_IsUiImage;
            if (isUiTarget)
            {
                Material imageMaterial = ResolveImageMaterial();
                bool isImageMaterialMissing = imageMaterial == null;
                if (isImageMaterialMissing)
                {
                    return null;
                }

                return imageMaterial;
            }

            bool shouldUseMaterialInstance = m_UseMaterialInstanceIfPossible && Application.isPlaying;
            if (shouldUseMaterialInstance)
            {
                Material rendererMaterial = m_Renderer.material;
                return rendererMaterial;
            }

            Material sharedMaterial = m_Renderer.sharedMaterial;
            return sharedMaterial;
        }

        /// <summary>解析 Image 当前应写入的修改材质或运行时私有实例材质。</summary>
        /// <returns>可写入图集 UV 的材质，仅使用默认共享材质时返回 null。</returns>
        Material ResolveImageMaterial()
        {
            bool hasUiEffect = m_UiEffect != null;
            if (hasUiEffect)
            {
                Material modifiedMaterial = m_Image.materialForRendering;
                Material imageMaterial = m_Image.material;
                bool isModifierMaterialReady = modifiedMaterial != null && modifiedMaterial != imageMaterial;
                if (isModifierMaterialReady)
                {
                    return modifiedMaterial;
                }
            }

            Material existingInstance = m_ImageMaterialInstance;
            bool hasExistingInstance = existingInstance != null;
            if (hasExistingInstance)
            {
                return existingInstance;
            }

            Material sourceMaterial = m_Image.material;
            bool isSourceMissing = sourceMaterial == null;
            bool isDefaultGraphicMaterial =
                !isSourceMissing && sourceMaterial == Graphic.defaultGraphicMaterial;
            bool cannotUseSourceMaterial = isSourceMissing || isDefaultGraphicMaterial;
            if (cannotUseSourceMaterial)
            {
                return null;
            }

            bool shouldCreateRuntimeInstance = m_UseMaterialInstanceIfPossible && Application.isPlaying;
            if (!shouldCreateRuntimeInstance)
            {
                return sourceMaterial;
            }

            m_OriginalImageMaterial = sourceMaterial;
            Material createdInstance = new Material(sourceMaterial);
            createdInstance.hideFlags = HideFlags.HideAndDontSave;
            m_ImageMaterialInstance = createdInstance;
            m_Image.material = createdInstance;
            return createdInstance;
        }

        /// <summary>按当前运行状态销毁 Image 私有材质实例。</summary>
        /// <param name="material">准备销毁的私有材质。</param>
        void DestroyPrivateMaterial(Material material)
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

        /// <summary>记录缺少 SpriteRenderer 或 Image 的错误信息。</summary>
        void LogMissingRenderTarget()
        {
            STLogger.LogWarningF("UIImageEffectAtlasUv 节点 {0} 需要 SpriteRenderer 或 UGUI Image。", gameObject.name);
        }
    }
}
