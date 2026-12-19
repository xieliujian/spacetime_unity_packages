using System.Collections.Generic;

using ST.Core.Logging;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.UI
{
    /// <summary>
    /// 挂在 UGUI Image 上的 ImageEffect 运行时控制器，负责切换动态材质并逐项写入效果参数。
    /// </summary>
    [ExecuteInEditMode]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    [AddComponentMenu("SpaceTime/UI/Image Effect")]
    public partial class UIImageEffect : MonoBehaviour, IMaterialModifier
    {
        /// <summary>打包和编辑器模式的 Shader 名称。</summary>
        public const string SHADER_NAME = "SpaceTime/UI/ImageEffect";

        /// <summary>由 ShaderContainer 或资源加载流程注入的私有 Shader 引用。</summary>
        static Shader s_RegisteredShader;

        /// <summary>当前节点上的 UGUI Image。</summary>
        Image m_Image;

        /// <summary>应用效果前保存的原始材质，默认材质按空值记录。</summary>
        Material m_OriginalMaterial;

        /// <summary>当前组件独占的动态材质实例。</summary>
        Material m_EffectMaterial;

        /// <summary>上一帧已应用的效果开关位图，用于判断是否需要清空旧关键字。</summary>
        ulong m_AppliedEffectMask;

        /// <summary>外部随机种子组件是否已经为当前节点生成随机数。</summary>
        bool m_HasRandomSeed;

        /// <summary>等待写入动态材质的节点随机相位。</summary>
        float m_RandomSeed;

        /// <summary>当前组件使用的动态材质实例，供动画或调试代码读取。</summary>
        public Material effectMaterial
        {
            get { return m_EffectMaterial; }
        }

        /// <summary>注册从 ShaderContainer 中解析出的 ImageEffect Shader。</summary>
        /// <param name="shader">目标 Shader，允许传入空值清除注册。</param>
        public static void RegisterShader(Shader shader)
        {
            s_RegisteredShader = shader;
        }

        /// <summary>清除静态 Shader 注册，供模块销毁或测试隔离使用。</summary>
        public static void ResetRegisteredShader()
        {
            s_RegisteredShader = null;
        }

        /// <summary>设置并暂存节点随机种子，动态材质重建后会自动恢复。</summary>
        /// <param name="randomSeed">节点独立随机动画相位。</param>
        public void SetRandomSeed(float randomSeed)
        {
            m_RandomSeed = randomSeed;
            m_HasRandomSeed = true;
            Material currentEffectMaterial = m_EffectMaterial;
            bool hasEffectMaterial = currentEffectMaterial != null;
            if (hasEffectMaterial)
            {
                currentEffectMaterial.SetFloat(s_RandomSeedPropertyId, m_RandomSeed);
            }
        }

        /// <summary>向 UGUI 提供组件独占的效果材质，不修改 Image 序列化的原始材质引用。</summary>
        /// <param name="baseMaterial">Image 当前的原始或前置修改材质。</param>
        /// <returns>启用效果时返回动态材质，否则返回传入材质。</returns>
        public Material GetModifiedMaterial(Material baseMaterial)
        {
            Material modifiedMaterial = baseMaterial;
            bool isEffectActive = isActiveAndEnabled;
            if (isEffectActive)
            {
                RefreshEffect(baseMaterial);
                Material currentEffectMaterial = m_EffectMaterial;
                bool hasEffectMaterial = currentEffectMaterial != null;
                if (hasEffectMaterial)
                {
                    modifiedMaterial = currentEffectMaterial;
                }
            }

            return modifiedMaterial;
        }

        /// <summary>主动刷新全部效果参数，供外部状态变化后立即生效。</summary>
        public void RefreshEffect()
        {
            Material sourceTemplate = m_OriginalMaterial;
            RefreshEffect(sourceTemplate);
        }

        /// <summary>使用指定模板材质刷新效果，模板可携带混合、深度和子模式关键字。</summary>
        /// <param name="sourceTemplate">优先作为动态材质模板的原始材质。</param>
        void RefreshEffect(Material sourceTemplate)
        {
            bool isImageMissing = m_Image == null;
            if (isImageMissing)
            {
                return;
            }

            ulong enabledEffectMask = GetEnabledEffectMask();
            bool hasEnabledEffects = enabledEffectMask != 0UL;
            if (!hasEnabledEffects)
            {
                ReleaseEffectMaterial();
                return;
            }

            bool hasEffectMaterial = EnsureEffectMaterial(sourceTemplate);
            if (!hasEffectMaterial)
            {
                return;
            }

            bool isEffectMaskChanged = enabledEffectMask != m_AppliedEffectMask;
            if (isEffectMaskChanged)
            {
                ResetEffectKeywords(m_EffectMaterial);
                m_AppliedEffectMask = enabledEffectMask;
            }

            ApplyAllEffects();
        }

        /// <summary>判断当前是否至少启用了一项 ImageEffect 效果。</summary>
        /// <returns>存在启用效果时返回 true。</returns>
        public bool AnyKeywordEnabled()
        {
            ulong enabledEffectMask = GetEnabledEffectMask();
            bool hasEnabledEffects = enabledEffectMask != 0UL;
            return hasEnabledEffects;
        }

        /// <summary>把当前启用的效果关键字写入调用方容器。</summary>
        /// <param name="result">接收关键字列表的容器，允许为空。</param>
        public void GetEnabledKeywords(List<string> result)
        {
            bool isResultNull = result == null;
            if (isResultNull)
            {
                return;
            }

            result.Clear();
            AppendFirstHalfKeywords(result);
            AppendSecondHalfKeywords(result);
        }

        /// <summary>把旧版序列化字段名映射为对应的 Shader 关键字。</summary>
        /// <param name="fieldName">旧版效果开关字段名。</param>
        /// <returns>对应关键字，无法识别时返回空字符串。</returns>
        public static string GetShaderKeyword(string fieldName)
        {
            string keyword = GetFirstHalfLegacyKeyword(fieldName);
            bool hasKeyword = keyword.Length > 0;
            if (hasKeyword)
            {
                return keyword;
            }

            string remainingKeyword = GetSecondHalfLegacyKeyword(fieldName);
            return remainingKeyword;
        }

        /// <summary>初始化 Image 引用并缓存原始材质。</summary>
        void Awake()
        {
            m_Image = GetComponent<Image>();
            bool isImageMissing = m_Image == null;
            if (isImageMissing)
            {
                return;
            }

            m_OriginalMaterial = m_Image.material;
            bool isDefaultMaterial = m_OriginalMaterial != null
                && m_OriginalMaterial == Graphic.defaultGraphicMaterial;
            if (isDefaultMaterial)
            {
                m_OriginalMaterial = null;
            }
        }

        /// <summary>每帧同步已启用效果的关键字、颜色、贴图和 UV 参数。</summary>
        void Update()
        {
            RefreshEffect();
        }

        /// <summary>组件重新启用时通知 UGUI 重新获取 ImageEffect 修改材质。</summary>
        void OnEnable()
        {
            bool hasImage = m_Image != null;
            if (hasImage)
            {
                m_Image.SetMaterialDirty();
            }
        }

        /// <summary>禁用组件时归还动态材质并通知 UGUI 恢复原始材质绘制。</summary>
        void OnDisable()
        {
            ReleaseEffectMaterial();
        }

        /// <summary>销毁组件时归还动态材质，避免节点残留组件独占材质。</summary>
        void OnDestroy()
        {
            ReleaseEffectMaterial();
        }

        /// <summary>保存前释放动态材质，兼容旧工具显式调用的保存流程。</summary>
        public void OnSave()
        {
            ReleaseEffectMaterial();
        }

        /// <summary>按需获取与当前 Shader 匹配的动态材质并保留模板中的高级配置。</summary>
        /// <param name="sourceTemplate">UGUI 传入的当前基础材质。</param>
        /// <returns>动态材质可用时返回 true。</returns>
        bool EnsureEffectMaterial(Material sourceTemplate)
        {
            Shader effectShader = ResolveShader();
            bool isShaderMissing = effectShader == null;
            if (isShaderMissing)
            {
                STLogger.LogErrorF("UIImageEffect 找不到 Shader：{0}", SHADER_NAME);
                return false;
            }

            bool hasEffectMaterial = m_EffectMaterial != null;
            bool hasExpectedShader = hasEffectMaterial && m_EffectMaterial.shader == effectShader;
            if (hasExpectedShader)
            {
                return true;
            }

            Material templateMaterial = ResolveTemplateMaterial(effectShader, sourceTemplate);
            Material previousMaterial = m_EffectMaterial;
            Material acquiredMaterial =
                UIImageEffectMaterialPool.AcquireMaterial(effectShader, templateMaterial);
            bool isAcquiredMaterialMissing = acquiredMaterial == null;
            if (isAcquiredMaterialMissing)
            {
                STLogger.LogErrorF("UIImageEffect 无法创建 Shader 材质：{0}", SHADER_NAME);
                return false;
            }

            m_EffectMaterial = acquiredMaterial;
            m_AppliedEffectMask = 0UL;
            bool hasPreviousMaterial = previousMaterial != null;
            if (hasPreviousMaterial)
            {
                UIImageEffectMaterialPool.ReleaseMaterial(previousMaterial);
            }

            ResetEffectKeywords(m_EffectMaterial);
            // UGUI Image 的网格 UV 是图集纹理坐标，动态材质必须启用归一化后才能运行效果。
            m_EffectMaterial.EnableKeyword(ATLAS_ON);
            bool hasRandomSeed = m_HasRandomSeed;
            if (hasRandomSeed)
            {
                m_EffectMaterial.SetFloat(s_RandomSeedPropertyId, m_RandomSeed);
            }
            m_Image.SetMaterialDirty();
            return true;
        }

        /// <summary>从 UGUI 传入材质或 Image 原始材质中选择同 Shader 的模板。</summary>
        /// <param name="effectShader">动态材质使用的 Shader。</param>
        /// <param name="sourceTemplate">UGUI 当前传递的基础材质。</param>
        /// <returns>可用模板材质，无匹配模板时返回 null。</returns>
        Material ResolveTemplateMaterial(Shader effectShader, Material sourceTemplate)
        {
            Material selectedTemplate = null;
            bool isSourceTemplateMatched = sourceTemplate != null && sourceTemplate.shader == effectShader;
            if (isSourceTemplateMatched)
            {
                selectedTemplate = sourceTemplate;
            }
            else
            {
                Material originalMaterial = m_OriginalMaterial;
                bool isOriginalMaterialMatched =
                    originalMaterial != null && originalMaterial.shader == effectShader;
                if (isOriginalMaterialMatched)
                {
                    selectedTemplate = originalMaterial;
                }
            }

            return selectedTemplate;
        }

        /// <summary>回收当前独占材质并通知 UGUI 重新选择原始材质绘制。</summary>
        void ReleaseEffectMaterial()
        {
            Material materialToRelease = m_EffectMaterial;
            m_EffectMaterial = null;
            m_AppliedEffectMask = 0UL;
            bool hasMaterialToRelease = materialToRelease != null;
            if (hasMaterialToRelease)
            {
                UIImageEffectMaterialPool.ReleaseMaterial(materialToRelease);

                bool hasImage = m_Image != null;
                if (hasImage)
                {
                    m_Image.SetMaterialDirty();
                }
            }
        }

        /// <summary>依次写入图集 UV 和 46 项效果参数，未启用的效果由对应方法快速返回。</summary>
        void ApplyAllEffects()
        {
            OverrideCom();
            OverrideGlow();
            OverrideFade();
            OverrideOutline();
            OverrideAlphaOutline();
            OverrideInnerOutline();
            OverrideGradientRadialGradient();
            OverrideColorSwap();
            OverrideHueShift();
            OverrideChange1Color();
            OverrideColorRamp();
            OverrideHitEffect();
            OverrideNegative();
            OverridePixelate();
            OverrideGreyScale();
            OverridePosterize();
            OverrideBlur();
            OverrideMotionBlur();
            OverrideGhost();
            OverrideHologram();
            OverrideChromaticAberration();
            OverrideGlitch();
            OverrideFlicker();
            OverrideShadow();
            OverrideShine();
            OverrideContrastBrightness();
            OverrideOverlayTexture();
            OverrideAlphaCutoff();
            OverrideAlphaRound();
            OverrideHandDrawn();
            OverrideGrassMovement();
            OverrideWave();
            OverrideRoundWave();
            OverrideRectSize();
            OverrideOffset();
            OverrideClipping();
            OverrideRadialClipping();
            OverrideTextureScroll();
            OverrideZoom();
            OverrideDistortion();
            OverrideWarpDistortion();
            OverrideTwist();
            OverrideRotate();
            OverridePolarCoordinates();
            OverrideFishEye();
            OverridePinch();
            OverrideShake();
        }

        /// <summary>计算当前已启用效果的 64 位开关位图。</summary>
        /// <returns>每位对应一个效果开关的位图。</returns>
        ulong GetEnabledEffectMask()
        {
            ulong firstHalfMask = GetFirstHalfEffectMask();
            ulong secondHalfMask = GetSecondHalfEffectMask();
            ulong enabledEffectMask = firstHalfMask | secondHalfMask;
            return enabledEffectMask;
        }

        /// <summary>计算后半部分效果开关位图。</summary>
        /// <returns>当前分组内已启用效果对应的位图。</returns>
        ulong GetFirstHalfEffectMask()
        {
            ulong enabledEffectMask = 0UL;
            if (m_GlowEnabled)
            {
                enabledEffectMask |= 1UL << 0;
            }
            if (m_FadeEnabled)
            {
                enabledEffectMask |= 1UL << 1;
            }
            if (m_OutlineEnabled)
            {
                enabledEffectMask |= 1UL << 2;
            }
            if (m_AlphaOutlineEnabled)
            {
                enabledEffectMask |= 1UL << 3;
            }
            if (m_InnerOutlineEnabled)
            {
                enabledEffectMask |= 1UL << 4;
            }
            if (m_GradientRadialGradientEnabled)
            {
                enabledEffectMask |= 1UL << 5;
            }
            if (m_ColorSwapEnabled)
            {
                enabledEffectMask |= 1UL << 6;
            }
            if (m_HueShiftEnabled)
            {
                enabledEffectMask |= 1UL << 7;
            }
            if (m_Change1ColorEnabled)
            {
                enabledEffectMask |= 1UL << 8;
            }
            if (m_ColorRampEnabled)
            {
                enabledEffectMask |= 1UL << 9;
            }
            if (m_HitEffectEnabled)
            {
                enabledEffectMask |= 1UL << 10;
            }
            if (m_NegativeEnabled)
            {
                enabledEffectMask |= 1UL << 11;
            }
            if (m_PixelateEnabled)
            {
                enabledEffectMask |= 1UL << 12;
            }
            if (m_GreyScaleEnabled)
            {
                enabledEffectMask |= 1UL << 13;
            }
            if (m_PosterizeEnabled)
            {
                enabledEffectMask |= 1UL << 14;
            }
            if (m_BlurEnabled)
            {
                enabledEffectMask |= 1UL << 15;
            }
            if (m_MotionBlurEnabled)
            {
                enabledEffectMask |= 1UL << 16;
            }
            if (m_GhostEnabled)
            {
                enabledEffectMask |= 1UL << 17;
            }
            if (m_HologramEnabled)
            {
                enabledEffectMask |= 1UL << 18;
            }
            if (m_ChromaticAberrationEnabled)
            {
                enabledEffectMask |= 1UL << 19;
            }
            if (m_GlitchEnabled)
            {
                enabledEffectMask |= 1UL << 20;
            }
            if (m_FlickerEnabled)
            {
                enabledEffectMask |= 1UL << 21;
            }
            if (m_ShadowEnabled)
            {
                enabledEffectMask |= 1UL << 22;
            }
            return enabledEffectMask;
        }

        /// <summary>计算后半部分效果开关位图。</summary>
        /// <returns>当前分组内已启用效果对应的位图。</returns>
        ulong GetSecondHalfEffectMask()
        {
            ulong enabledEffectMask = 0UL;
            if (m_ShineEnabled)
            {
                enabledEffectMask |= 1UL << 23;
            }
            if (m_ContrastBrightnessEnabled)
            {
                enabledEffectMask |= 1UL << 24;
            }
            if (m_OverlayTextureEnabled)
            {
                enabledEffectMask |= 1UL << 25;
            }
            if (m_AlphaCutoffEnabled)
            {
                enabledEffectMask |= 1UL << 26;
            }
            if (m_AlphaRoundEnabled)
            {
                enabledEffectMask |= 1UL << 27;
            }
            if (m_HandDrawnEnabled)
            {
                enabledEffectMask |= 1UL << 28;
            }
            if (m_GrassMovementEnabled)
            {
                enabledEffectMask |= 1UL << 29;
            }
            if (m_WaveEnabled)
            {
                enabledEffectMask |= 1UL << 30;
            }
            if (m_RoundWaveEnabled)
            {
                enabledEffectMask |= 1UL << 31;
            }
            if (m_RectSizeEnabled)
            {
                enabledEffectMask |= 1UL << 32;
            }
            if (m_OffsetEnabled)
            {
                enabledEffectMask |= 1UL << 33;
            }
            if (m_ClippingEnabled)
            {
                enabledEffectMask |= 1UL << 34;
            }
            if (m_RadialClippingEnabled)
            {
                enabledEffectMask |= 1UL << 35;
            }
            if (m_TextureScrollEnabled)
            {
                enabledEffectMask |= 1UL << 36;
            }
            if (m_ZoomEnabled)
            {
                enabledEffectMask |= 1UL << 37;
            }
            if (m_DistortionEnabled)
            {
                enabledEffectMask |= 1UL << 38;
            }
            if (m_WarpDistortionEnabled)
            {
                enabledEffectMask |= 1UL << 39;
            }
            if (m_TwistEnabled)
            {
                enabledEffectMask |= 1UL << 40;
            }
            if (m_RotateEnabled)
            {
                enabledEffectMask |= 1UL << 41;
            }
            if (m_PolarCoordinatesEnabled)
            {
                enabledEffectMask |= 1UL << 42;
            }
            if (m_FishEyeEnabled)
            {
                enabledEffectMask |= 1UL << 43;
            }
            if (m_PinchEnabled)
            {
                enabledEffectMask |= 1UL << 44;
            }
            if (m_ShakeEnabled)
            {
                enabledEffectMask |= 1UL << 45;
            }
            return enabledEffectMask;
        }

        /// <summary>追加后半部分已启用效果的关键字。</summary>
        /// <param name="result">接收关键字列表的容器。</param>
        void AppendFirstHalfKeywords(List<string> result)
        {
            if (m_GlowEnabled)
            {
                result.Add(GLOW_ON);
            }
            if (m_FadeEnabled)
            {
                result.Add(FADE_ON);
            }
            if (m_OutlineEnabled)
            {
                result.Add(OUTBASE_ON);
            }
            if (m_AlphaOutlineEnabled)
            {
                result.Add(ALPHAOUTLINE_ON);
            }
            if (m_InnerOutlineEnabled)
            {
                result.Add(INNEROUTLINE_ON);
            }
            if (m_GradientRadialGradientEnabled)
            {
                result.Add(GRADIENT_ON);
            }
            if (m_ColorSwapEnabled)
            {
                result.Add(COLORSWAP_ON);
            }
            if (m_HueShiftEnabled)
            {
                result.Add(HSV_ON);
            }
            if (m_Change1ColorEnabled)
            {
                result.Add(CHANGECOLOR_ON);
            }
            if (m_ColorRampEnabled)
            {
                result.Add(COLORRAMP_ON);
            }
            if (m_HitEffectEnabled)
            {
                result.Add(HITEFFECT_ON);
            }
            if (m_NegativeEnabled)
            {
                result.Add(NEGATIVE_ON);
            }
            if (m_PixelateEnabled)
            {
                result.Add(PIXELATE_ON);
            }
            if (m_GreyScaleEnabled)
            {
                result.Add(GREYSCALE_ON);
            }
            if (m_PosterizeEnabled)
            {
                result.Add(POSTERIZE_ON);
            }
            if (m_BlurEnabled)
            {
                result.Add(BLUR_ON);
            }
            if (m_MotionBlurEnabled)
            {
                result.Add(MOTIONBLUR_ON);
            }
            if (m_GhostEnabled)
            {
                result.Add(GHOST_ON);
            }
            if (m_HologramEnabled)
            {
                result.Add(HOLOGRAM_ON);
            }
            if (m_ChromaticAberrationEnabled)
            {
                result.Add(CHROMABERR_ON);
            }
            if (m_GlitchEnabled)
            {
                result.Add(GLITCH_ON);
            }
            if (m_FlickerEnabled)
            {
                result.Add(FLICKER_ON);
            }
            if (m_ShadowEnabled)
            {
                result.Add(SHADOW_ON);
            }
        }

        /// <summary>追加后半部分已启用效果的关键字。</summary>
        /// <param name="result">接收关键字列表的容器。</param>
        void AppendSecondHalfKeywords(List<string> result)
        {
            if (m_ShineEnabled)
            {
                result.Add(SHINE_ON);
            }
            if (m_ContrastBrightnessEnabled)
            {
                result.Add(CONTRAST_ON);
            }
            if (m_OverlayTextureEnabled)
            {
                result.Add(OVERLAY_ON);
            }
            if (m_AlphaCutoffEnabled)
            {
                result.Add(ALPHACUTOFF_ON);
            }
            if (m_AlphaRoundEnabled)
            {
                result.Add(ALPHAROUND_ON);
            }
            if (m_HandDrawnEnabled)
            {
                result.Add(DOODLE_ON);
            }
            if (m_GrassMovementEnabled)
            {
                result.Add(WIND_ON);
            }
            if (m_WaveEnabled)
            {
                result.Add(WAVEUV_ON);
            }
            if (m_RoundWaveEnabled)
            {
                result.Add(ROUNDWAVEUV_ON);
            }
            if (m_RectSizeEnabled)
            {
                result.Add(RECTSIZE_ON);
            }
            if (m_OffsetEnabled)
            {
                result.Add(OFFSETUV_ON);
            }
            if (m_ClippingEnabled)
            {
                result.Add(CLIPPING_ON);
            }
            if (m_RadialClippingEnabled)
            {
                result.Add(RADIALCLIPPING_ON);
            }
            if (m_TextureScrollEnabled)
            {
                result.Add(TEXTURESCROLL_ON);
            }
            if (m_ZoomEnabled)
            {
                result.Add(ZOOMUV_ON);
            }
            if (m_DistortionEnabled)
            {
                result.Add(DISTORT_ON);
            }
            if (m_WarpDistortionEnabled)
            {
                result.Add(WARP_ON);
            }
            if (m_TwistEnabled)
            {
                result.Add(TWISTUV_ON);
            }
            if (m_RotateEnabled)
            {
                result.Add(ROTATEUV_ON);
            }
            if (m_PolarCoordinatesEnabled)
            {
                result.Add(POLARUV_ON);
            }
            if (m_FishEyeEnabled)
            {
                result.Add(FISHEYE_ON);
            }
            if (m_PinchEnabled)
            {
                result.Add(PINCH_ON);
            }
            if (m_ShakeEnabled)
            {
                result.Add(SHAKEUV_ON);
            }
        }

        /// <summary>在后半部分旧版字段名中查找关键字。</summary>
        /// <param name="fieldName">旧版效果开关字段名。</param>
        /// <returns>匹配的关键字，无法识别时返回空字符串。</returns>
        static string GetFirstHalfLegacyKeyword(string fieldName)
        {
            string keyword = string.Empty;
            switch (fieldName)
            {
                case "GlowEnable":
                    keyword = GLOW_ON;
                    break;
                case "FadeEnable":
                    keyword = FADE_ON;
                    break;
                case "OutlineEnable":
                    keyword = OUTBASE_ON;
                    break;
                case "AlphaOutlineEnable":
                    keyword = ALPHAOUTLINE_ON;
                    break;
                case "InnerOutlineEnable":
                    keyword = INNEROUTLINE_ON;
                    break;
                case "GradientRadialGradientEnable":
                    keyword = GRADIENT_ON;
                    break;
                case "ColorSwapEnable":
                    keyword = COLORSWAP_ON;
                    break;
                case "HueShiftEnable":
                    keyword = HSV_ON;
                    break;
                case "Change1ColorEnable":
                    keyword = CHANGECOLOR_ON;
                    break;
                case "ColorRampEnable":
                    keyword = COLORRAMP_ON;
                    break;
                case "HitEffectEnable":
                    keyword = HITEFFECT_ON;
                    break;
                case "NegativeEnable":
                    keyword = NEGATIVE_ON;
                    break;
                case "PixelateEnable":
                    keyword = PIXELATE_ON;
                    break;
                case "GreyScaleEnable":
                    keyword = GREYSCALE_ON;
                    break;
                case "PosterizeEnable":
                    keyword = POSTERIZE_ON;
                    break;
                case "BlurEnable":
                    keyword = BLUR_ON;
                    break;
                case "MotionBlurEnable":
                    keyword = MOTIONBLUR_ON;
                    break;
                case "GhostEnable":
                    keyword = GHOST_ON;
                    break;
                case "HologramEnable":
                    keyword = HOLOGRAM_ON;
                    break;
                case "ChromaticAberrationEnable":
                    keyword = CHROMABERR_ON;
                    break;
                case "GlitchEnable":
                    keyword = GLITCH_ON;
                    break;
                case "FlickerEnable":
                    keyword = FLICKER_ON;
                    break;
                case "ShadowEnable":
                    keyword = SHADOW_ON;
                    break;
                default:
                    break;
            }

            return keyword;
        }

        /// <summary>在后半部分旧版字段名中查找关键字。</summary>
        /// <param name="fieldName">旧版效果开关字段名。</param>
        /// <returns>匹配的关键字，无法识别时返回空字符串。</returns>
        static string GetSecondHalfLegacyKeyword(string fieldName)
        {
            string keyword = string.Empty;
            switch (fieldName)
            {
                case "ShineEnable":
                    keyword = SHINE_ON;
                    break;
                case "ContrastBrightnessEnable":
                    keyword = CONTRAST_ON;
                    break;
                case "OverlayTextureEnable":
                    keyword = OVERLAY_ON;
                    break;
                case "AlphaCutoffEnable":
                    keyword = ALPHACUTOFF_ON;
                    break;
                case "AlphaRoundEnable":
                    keyword = ALPHAROUND_ON;
                    break;
                case "HandDrawnEnable":
                    keyword = DOODLE_ON;
                    break;
                case "GrassMovementEnable":
                    keyword = WIND_ON;
                    break;
                case "WaveEnable":
                    keyword = WAVEUV_ON;
                    break;
                case "RoundWaveEnable":
                    keyword = ROUNDWAVEUV_ON;
                    break;
                case "RectSizeEnable":
                    keyword = RECTSIZE_ON;
                    break;
                case "OffsetEnable":
                    keyword = OFFSETUV_ON;
                    break;
                case "ClippingEnable":
                    keyword = CLIPPING_ON;
                    break;
                case "RadialClippingEnable":
                    keyword = RADIALCLIPPING_ON;
                    break;
                case "TextureScrollEnable":
                    keyword = TEXTURESCROLL_ON;
                    break;
                case "ZoomEnable":
                    keyword = ZOOMUV_ON;
                    break;
                case "DistortionEnable":
                    keyword = DISTORT_ON;
                    break;
                case "WarpDistortionEnable":
                    keyword = WARP_ON;
                    break;
                case "TwistEnable":
                    keyword = TWISTUV_ON;
                    break;
                case "RotateEnable":
                    keyword = ROTATEUV_ON;
                    break;
                case "PolarCoordinatesEnable":
                    keyword = POLARUV_ON;
                    break;
                case "FishEyeEnable":
                    keyword = FISHEYE_ON;
                    break;
                case "PinchEnable":
                    keyword = PINCH_ON;
                    break;
                case "ShakeEnable":
                    keyword = SHAKEUV_ON;
                    break;
                default:
                    break;
            }

            return keyword;
        }

        /// <summary>优先返回注册 Shader，编辑器或非 Bundle 模式回退到 Shader.Find。</summary>
        /// <returns>可用的 ImageEffect Shader，无法解析时返回 null。</returns>
        static Shader ResolveShader()
        {
            Shader registeredShader = s_RegisteredShader;
            bool hasRegisteredShader = registeredShader != null;
            if (hasRegisteredShader)
            {
                return registeredShader;
            }

            Shader locatedShader = Shader.Find(SHADER_NAME);
            return locatedShader;
        }

    }

}
