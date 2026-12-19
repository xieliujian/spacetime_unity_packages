using UnityEngine;

namespace ST.Core.UI
{
    /// <summary>
    /// 保存 UIImageEffect 的 46 项效果开关、参数、Shader 关键字与属性 ID。
    /// </summary>
    public partial class UIImageEffect
    {
        /// <summary>图集 Sprite 归一化 UV 使用的全局 Shader 关键字。</summary>
        public const string ATLAS_ON = "ATLAS_ON"; // 运行时动态材质固定启用图集归一化。

        // 图集 UV 范围属性 ID。
        static readonly int s_ComMinXUVPropertyId =
            Shader.PropertyToID("_MinXUV"); // 缓存 "_MinXUV" 的属性 ID。
        static readonly int s_ComMinYUVPropertyId =
            Shader.PropertyToID("_MinYUV"); // 缓存 "_MinYUV" 的属性 ID。
        static readonly int s_ComMaxXUVPropertyId =
            Shader.PropertyToID("_MaxXUV"); // 缓存 "_MaxXUV" 的属性 ID。
        static readonly int s_ComMaxYUVPropertyId =
            Shader.PropertyToID("_MaxYUV"); // 缓存 "_MaxYUV" 的属性 ID。
        static readonly int s_RandomSeedPropertyId =
            Shader.PropertyToID("_RandomSeed"); // 缓存每节点随机种子属性 ID。

        [Header("Glow")]
        [SerializeField] bool m_GlowEnabled; // Glow 效果开关。
        public const string GLOW_ON = "GLOW_ON"; // Glow 效果关键字。
        public const string GLOWTEX_ON = "GLOWTEX_ON"; // 使用独立发光贴图时的子关键字。
        static readonly int s_GlowColorPropertyId =
            Shader.PropertyToID("_GlowColor"); // 缓存 "_GlowColor" 的属性 ID。
        [SerializeField] Color m_GlowColor = new Color(1f, 1f, 1f, 1f); // GlowColor 效果参数。
        static readonly int s_GlowPropertyId =
            Shader.PropertyToID("_Glow"); // 缓存 "_Glow" 的属性 ID。
        [Range(0f, 100f)] [SerializeField] float m_Glow = 10f; // Glow 效果参数。
        static readonly int s_GlowGlobalPropertyId =
            Shader.PropertyToID("_GlowGlobal"); // 缓存 "_GlowGlobal" 的属性 ID。
        [Range(1f, 100f)] [SerializeField] float m_GlowGlobal = 1f; // GlowGlobal 效果参数。
        static readonly int s_GlowTexPropertyId =
            Shader.PropertyToID("_GlowTex"); // 缓存 "_GlowTex" 的属性 ID。
        [SerializeField] Texture m_GlowTex; // GlowTex 效果参数。

        [Header("Fade")]
        [SerializeField] bool m_FadeEnabled; // Fade 效果开关。
        public const string FADE_ON = "FADE_ON"; // Fade 效果关键字。
        static readonly int s_FadeTexPropertyId =
            Shader.PropertyToID("_FadeTex"); // 缓存 "_FadeTex" 的属性 ID。
        [SerializeField] Texture m_FadeTex; // FadeTex 效果参数。
        static readonly int s_FadeAmountPropertyId =
            Shader.PropertyToID("_FadeAmount"); // 缓存 "_FadeAmount" 的属性 ID。
        [Range(-0.1f, 1f)] [SerializeField] float m_FadeAmount = -0.1f; // FadeAmount 效果参数。
        static readonly int s_FadeBurnWidthPropertyId =
            Shader.PropertyToID("_FadeBurnWidth"); // 缓存 "_FadeBurnWidth" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_FadeBurnWidth = 0.025f; // FadeBurnWidth 效果参数。
        static readonly int s_FadeBurnTransitionPropertyId =
            Shader.PropertyToID("_FadeBurnTransition"); // 缓存 "_FadeBurnTransition" 的属性 ID。
        [Range(0.01f, 0.5f)] [SerializeField] float m_FadeBurnTransition = 0.075f; // FadeBurnTransition 效果参数。
        static readonly int s_FadeBurnColorPropertyId =
            Shader.PropertyToID("_FadeBurnColor"); // 缓存 "_FadeBurnColor" 的属性 ID。
        [SerializeField] Color m_FadeBurnColor = new Color(1f, 1f, 0f, 1f); // FadeBurnColor 效果参数。
        static readonly int s_FadeBurnTexPropertyId =
            Shader.PropertyToID("_FadeBurnTex"); // 缓存 "_FadeBurnTex" 的属性 ID。
        [SerializeField] Texture m_FadeBurnTex; // FadeBurnTex 效果参数。
        static readonly int s_FadeBurnGlowPropertyId =
            Shader.PropertyToID("_FadeBurnGlow"); // 缓存 "_FadeBurnGlow" 的属性 ID。
        [Range(1f, 250f)] [SerializeField] float m_FadeBurnGlow = 2f; // FadeBurnGlow 效果参数。

        [Header("Outline")]
        [SerializeField] bool m_OutlineEnabled; // Outline 效果开关。
        public const string OUTBASE_ON = "OUTBASE_ON"; // Outline 效果关键字。
        static readonly int s_OutlineColorPropertyId =
            Shader.PropertyToID("_OutlineColor"); // 缓存 "_OutlineColor" 的属性 ID。
        [SerializeField] Color m_OutlineColor = new Color(1f, 1f, 1f, 1f); // OutlineColor 效果参数。
        static readonly int s_OutlineAlphaPropertyId =
            Shader.PropertyToID("_OutlineAlpha"); // 缓存 "_OutlineAlpha" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_OutlineAlpha = 1f; // OutlineAlpha 效果参数。
        static readonly int s_OutlineGlowPropertyId =
            Shader.PropertyToID("_OutlineGlow"); // 缓存 "_OutlineGlow" 的属性 ID。
        [Range(1f, 100f)] [SerializeField] float m_OutlineGlow = 1.5f; // OutlineGlow 效果参数。
        static readonly int s_OutlineWidthPropertyId =
            Shader.PropertyToID("_OutlineWidth"); // 缓存 "_OutlineWidth" 的属性 ID。
        [Range(0f, 0.2f)] [SerializeField] float m_OutlineWidth = 0.004f; // OutlineWidth 效果参数。

        [Header("Alpha Outline")]
        [SerializeField] bool m_AlphaOutlineEnabled; // AlphaOutline 效果开关。
        public const string ALPHAOUTLINE_ON = "ALPHAOUTLINE_ON"; // AlphaOutline 效果关键字。
        static readonly int s_AlphaOutlineColorPropertyId =
            Shader.PropertyToID("_AlphaOutlineColor"); // 缓存 "_AlphaOutlineColor" 的属性 ID。
        [SerializeField] Color m_AlphaOutlineColor = new Color(1f, 1f, 1f, 1f); // AlphaOutlineColor 效果参数。
        static readonly int s_AlphaOutlineGlowPropertyId =
            Shader.PropertyToID("_AlphaOutlineGlow"); // 缓存 "_AlphaOutlineGlow" 的属性 ID。
        [Range(1f, 100f)] [SerializeField] float m_AlphaOutlineGlow = 5f; // AlphaOutlineGlow 效果参数。
        static readonly int s_AlphaOutlinePowerPropertyId =
            Shader.PropertyToID("_AlphaOutlinePower"); // 缓存 "_AlphaOutlinePower" 的属性 ID。
        [Range(0f, 5f)] [SerializeField] float m_AlphaOutlinePower = 1f; // AlphaOutlinePower 效果参数。
        static readonly int s_AlphaOutlineMinAlphaPropertyId =
            Shader.PropertyToID("_AlphaOutlineMinAlpha"); // 缓存 "_AlphaOutlineMinAlpha" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_AlphaOutlineMinAlpha; // AlphaOutlineMinAlpha 效果参数。
        static readonly int s_AlphaOutlineBlendPropertyId =
            Shader.PropertyToID("_AlphaOutlineBlend"); // 缓存 "_AlphaOutlineBlend" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_AlphaOutlineBlend = 1f; // AlphaOutlineBlend 效果参数。

        [Header("Inner Outline")]
        [SerializeField] bool m_InnerOutlineEnabled; // InnerOutline 效果开关。
        public const string INNEROUTLINE_ON = "INNEROUTLINE_ON"; // InnerOutline 效果关键字。
        public const string ONLYINNEROUTLINE_ON = "ONLYINNEROUTLINE_ON"; // 仅渲染内描边的子关键字。
        static readonly int s_InnerOutlineColorPropertyId =
            Shader.PropertyToID("_InnerOutlineColor"); // 缓存 "_InnerOutlineColor" 的属性 ID。
        [SerializeField] Color m_InnerOutlineColor = new Color(1f, 0f, 0f, 1f); // InnerOutlineColor 效果参数。
        static readonly int s_InnerOutlineThicknessPropertyId =
            Shader.PropertyToID("_InnerOutlineThickness"); // 缓存 "_InnerOutlineThickness" 的属性 ID。
        [Range(0f, 3f)] [SerializeField] float m_InnerOutlineThickness = 1f; // InnerOutlineThickness 效果参数。
        static readonly int s_InnerOutlineAlphaPropertyId =
            Shader.PropertyToID("_InnerOutlineAlpha"); // 缓存 "_InnerOutlineAlpha" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_InnerOutlineAlpha = 1f; // InnerOutlineAlpha 效果参数。
        static readonly int s_InnerOutlineGlowPropertyId =
            Shader.PropertyToID("_InnerOutlineGlow"); // 缓存 "_InnerOutlineGlow" 的属性 ID。
        [Range(1f, 250f)] [SerializeField] float m_InnerOutlineGlow = 4f; // InnerOutlineGlow 效果参数。
        static readonly int s_OnlyInnerOutlinePropertyId =
            Shader.PropertyToID("_OnlyInnerOutline"); // 缓存 "_OnlyInnerOutline" 的属性 ID。
        [SerializeField] float m_OnlyInnerOutline; // OnlyInnerOutline 效果参数。

        [Header("Gradient & Radial Gradient")]
        [SerializeField] bool m_GradientRadialGradientEnabled; // GradientRadialGradient 效果开关。
        public const string GRADIENT_ON = "GRADIENT_ON"; // GradientRadialGradient 效果关键字。
        public const string RADIALGRADIENT_ON = "RADIALGRADIENT_ON"; // 径向渐变子关键字。
        static readonly int s_GradIsRadialPropertyId =
            Shader.PropertyToID("_GradIsRadial"); // 缓存 "_GradIsRadial" 的属性 ID。
        [SerializeField] float m_GradIsRadial; // GradIsRadial 效果参数。
        static readonly int s_GradBlendPropertyId =
            Shader.PropertyToID("_GradBlend"); // 缓存 "_GradBlend" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_GradBlend = 1f; // GradBlend 效果参数。
        static readonly int s_GradTopLeftColPropertyId =
            Shader.PropertyToID("_GradTopLeftCol"); // 缓存 "_GradTopLeftCol" 的属性 ID。
        [SerializeField] Color m_GradTopLeftCol = new Color(1f, 0f, 0f, 1f); // GradTopLeftCol 效果参数。
        static readonly int s_GradTopRightColPropertyId =
            Shader.PropertyToID("_GradTopRightCol"); // 缓存 "_GradTopRightCol" 的属性 ID。
        [SerializeField] Color m_GradTopRightCol = new Color(1f, 1f, 0f, 1f); // GradTopRightCol 效果参数。
        static readonly int s_GradBotLeftColPropertyId =
            Shader.PropertyToID("_GradBotLeftCol"); // 缓存 "_GradBotLeftCol" 的属性 ID。
        [SerializeField] Color m_GradBotLeftCol = new Color(0f, 0f, 1f, 1f); // GradBotLeftCol 效果参数。
        static readonly int s_GradBotRightColPropertyId =
            Shader.PropertyToID("_GradBotRightCol"); // 缓存 "_GradBotRightCol" 的属性 ID。
        [SerializeField] Color m_GradBotRightCol = new Color(0f, 1f, 0f, 1f); // GradBotRightCol 效果参数。
        static readonly int s_GradBoostXPropertyId =
            Shader.PropertyToID("_GradBoostX"); // 缓存 "_GradBoostX" 的属性 ID。
        [Range(0.1f, 5f)] [SerializeField] float m_GradBoostX = 1.2f; // GradBoostX 效果参数。
        static readonly int s_GradBoostYPropertyId =
            Shader.PropertyToID("_GradBoostY"); // 缓存 "_GradBoostY" 的属性 ID。
        [Range(0.1f, 5f)] [SerializeField] float m_GradBoostY = 1.2f; // GradBoostY 效果参数。

        [Header("Color Swap")]
        [SerializeField] bool m_ColorSwapEnabled; // ColorSwap 效果开关。
        public const string COLORSWAP_ON = "COLORSWAP_ON"; // ColorSwap 效果关键字。
        static readonly int s_ColorSwapTexPropertyId =
            Shader.PropertyToID("_ColorSwapTex"); // 缓存 "_ColorSwapTex" 的属性 ID。
        [SerializeField] Texture m_ColorSwapTex; // ColorSwapTex 效果参数。
        static readonly int s_ColorSwapRedPropertyId =
            Shader.PropertyToID("_ColorSwapRed"); // 缓存 "_ColorSwapRed" 的属性 ID。
        [SerializeField] Color m_ColorSwapRed = new Color(1f, 1f, 1f, 1f); // ColorSwapRed 效果参数。
        static readonly int s_ColorSwapRedLuminosityPropertyId =
            Shader.PropertyToID("_ColorSwapRedLuminosity"); // 缓存 "_ColorSwapRedLuminosity" 的属性 ID。
        [Range(-1f, 1f)] [SerializeField] float m_ColorSwapRedLuminosity = 0.5f; // ColorSwapRedLuminosity 效果参数。
        static readonly int s_ColorSwapGreenPropertyId =
            Shader.PropertyToID("_ColorSwapGreen"); // 缓存 "_ColorSwapGreen" 的属性 ID。
        [SerializeField] Color m_ColorSwapGreen = new Color(1f, 1f, 1f, 1f); // ColorSwapGreen 效果参数。
        static readonly int s_ColorSwapGreenLuminosityPropertyId =
            Shader.PropertyToID("_ColorSwapGreenLuminosity"); // 缓存 "_ColorSwapGreenLuminosity" 的属性 ID。
        [Range(-1f, 1f)] [SerializeField] float m_ColorSwapGreenLuminosity = 0.5f; // ColorSwapGreenLuminosity 效果参数。
        static readonly int s_ColorSwapBluePropertyId =
            Shader.PropertyToID("_ColorSwapBlue"); // 缓存 "_ColorSwapBlue" 的属性 ID。
        [SerializeField] Color m_ColorSwapBlue = new Color(1f, 1f, 1f, 1f); // ColorSwapBlue 效果参数。
        static readonly int s_ColorSwapBlueLuminosityPropertyId =
            Shader.PropertyToID("_ColorSwapBlueLuminosity"); // 缓存 "_ColorSwapBlueLuminosity" 的属性 ID。
        [Range(-1f, 1f)] [SerializeField] float m_ColorSwapBlueLuminosity = 0.5f; // ColorSwapBlueLuminosity 效果参数。
        static readonly int s_ColorSwapBlendPropertyId =
            Shader.PropertyToID("_ColorSwapBlend"); // 缓存 "_ColorSwapBlend" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ColorSwapBlend = 1f; // ColorSwapBlend 效果参数。

        [Header("Hue Shift")]
        [SerializeField] bool m_HueShiftEnabled; // HueShift 效果开关。
        public const string HSV_ON = "HSV_ON"; // HueShift 效果关键字。
        static readonly int s_HsvShiftPropertyId =
            Shader.PropertyToID("_HsvShift"); // 缓存 "_HsvShift" 的属性 ID。
        [Range(0f, 360f)] [SerializeField] float m_HsvShift = 180f; // HsvShift 效果参数。
        static readonly int s_HsvSaturationPropertyId =
            Shader.PropertyToID("_HsvSaturation"); // 缓存 "_HsvSaturation" 的属性 ID。
        [Range(0f, 2f)] [SerializeField] float m_HsvSaturation = 1f; // HsvSaturation 效果参数。
        static readonly int s_HsvBrightPropertyId =
            Shader.PropertyToID("_HsvBright"); // 缓存 "_HsvBright" 的属性 ID。
        [Range(0f, 2f)] [SerializeField] float m_HsvBright = 1f; // HsvBright 效果参数。

        [Header("Change 1 Color")]
        [SerializeField] bool m_Change1ColorEnabled; // Change1Color 效果开关。
        public const string CHANGECOLOR_ON = "CHANGECOLOR_ON"; // Change1Color 效果关键字。
        static readonly int s_ColorChangeTolerancePropertyId =
            Shader.PropertyToID("_ColorChangeTolerance"); // 缓存 "_ColorChangeTolerance" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ColorChangeTolerance = 0.25f; // ColorChangeTolerance 效果参数。
        static readonly int s_ColorChangeTargetPropertyId =
            Shader.PropertyToID("_ColorChangeTarget"); // 缓存 "_ColorChangeTarget" 的属性 ID。
        [SerializeField] Color m_ColorChangeTarget = new Color(1f, 0f, 0f, 1f); // ColorChangeTarget 效果参数。
        static readonly int s_ColorChangeNewColPropertyId =
            Shader.PropertyToID("_ColorChangeNewCol"); // 缓存 "_ColorChangeNewCol" 的属性 ID。
        [SerializeField] Color m_ColorChangeNewCol = new Color(1f, 1f, 0f, 1f); // ColorChangeNewCol 效果参数。
        static readonly int s_ColorChangeLuminosityPropertyId =
            Shader.PropertyToID("_ColorChangeLuminosity"); // 缓存 "_ColorChangeLuminosity" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ColorChangeLuminosity; // ColorChangeLuminosity 效果参数。

        [Header("Color Ramp")]
        [SerializeField] bool m_ColorRampEnabled; // ColorRamp 效果开关。
        public const string COLORRAMP_ON = "COLORRAMP_ON"; // ColorRamp 效果关键字。
        public const string COLORRAMPOUTLINE_ON = "COLORRAMPOUTLINE_ON"; // 色带作用于描边的子关键字。
        static readonly int s_ColorRampTexPropertyId =
            Shader.PropertyToID("_ColorRampTex"); // 缓存 "_ColorRampTex" 的属性 ID。
        [SerializeField] Texture m_ColorRampTex; // ColorRampTex 效果参数。
        static readonly int s_ColorRampLuminosityPropertyId =
            Shader.PropertyToID("_ColorRampLuminosity"); // 缓存 "_ColorRampLuminosity" 的属性 ID。
        [Range(-1f, 1f)] [SerializeField] float m_ColorRampLuminosity; // ColorRampLuminosity 效果参数。
        static readonly int s_ColorRampOutlinePropertyId =
            Shader.PropertyToID("_ColorRampOutline"); // 缓存 "_ColorRampOutline" 的属性 ID。
        [SerializeField] float m_ColorRampOutline; // ColorRampOutline 效果参数。
        static readonly int s_ColorRampBlendPropertyId =
            Shader.PropertyToID("_ColorRampBlend"); // 缓存 "_ColorRampBlend" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ColorRampBlend = 1f; // ColorRampBlend 效果参数。

        [Header("Hit Effect")]
        [SerializeField] bool m_HitEffectEnabled; // HitEffect 效果开关。
        public const string HITEFFECT_ON = "HITEFFECT_ON"; // HitEffect 效果关键字。
        static readonly int s_HitEffectColorPropertyId =
            Shader.PropertyToID("_HitEffectColor"); // 缓存 "_HitEffectColor" 的属性 ID。
        [SerializeField] Color m_HitEffectColor = new Color(1f, 1f, 1f, 1f); // HitEffectColor 效果参数。
        static readonly int s_HitEffectGlowPropertyId =
            Shader.PropertyToID("_HitEffectGlow"); // 缓存 "_HitEffectGlow" 的属性 ID。
        [Range(1f, 100f)] [SerializeField] float m_HitEffectGlow = 5f; // HitEffectGlow 效果参数。
        static readonly int s_HitEffectBlendPropertyId =
            Shader.PropertyToID("_HitEffectBlend"); // 缓存 "_HitEffectBlend" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_HitEffectBlend = 1f; // HitEffectBlend 效果参数。

        [Header("Negative")]
        [SerializeField] bool m_NegativeEnabled; // Negative 效果开关。
        public const string NEGATIVE_ON = "NEGATIVE_ON"; // Negative 效果关键字。
        static readonly int s_NegativeAmountPropertyId =
            Shader.PropertyToID("_NegativeAmount"); // 缓存 "_NegativeAmount" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_NegativeAmount = 1f; // NegativeAmount 效果参数。

        [Header("Pixelate")]
        [SerializeField] bool m_PixelateEnabled; // Pixelate 效果开关。
        public const string PIXELATE_ON = "PIXELATE_ON"; // Pixelate 效果关键字。
        static readonly int s_PixelateSizePropertyId =
            Shader.PropertyToID("_PixelateSize"); // 缓存 "_PixelateSize" 的属性 ID。
        [Range(4f, 512f)] [SerializeField] float m_PixelateSize = 32f; // PixelateSize 效果参数。

        [Header("GreyScale")]
        [SerializeField] bool m_GreyScaleEnabled; // GreyScale 效果开关。
        public const string GREYSCALE_ON = "GREYSCALE_ON"; // GreyScale 效果关键字。
        public const string GREYSCALEOUTLINE_ON = "GREYSCALEOUTLINE_ON"; // 灰化作用于描边的子关键字。
        static readonly int s_GreyscaleLuminosityPropertyId =
            Shader.PropertyToID("_GreyscaleLuminosity"); // 缓存 "_GreyscaleLuminosity" 的属性 ID。
        [Range(-1f, 1f)] [SerializeField] float m_GreyscaleLuminosity; // GreyscaleLuminosity 效果参数。
        static readonly int s_GreyscaleTintColorPropertyId =
            Shader.PropertyToID("_GreyscaleTintColor"); // 缓存 "_GreyscaleTintColor" 的属性 ID。
        [SerializeField] Color m_GreyscaleTintColor = new Color(1f, 1f, 1f, 1f); // GreyscaleTintColor 效果参数。
        static readonly int s_GreyscaleOutlinePropertyId =
            Shader.PropertyToID("_GreyscaleOutline"); // 缓存 "_GreyscaleOutline" 的属性 ID。
        [SerializeField] float m_GreyscaleOutline; // GreyscaleOutline 效果参数。
        static readonly int s_GreyscaleBlendPropertyId =
            Shader.PropertyToID("_GreyscaleBlend"); // 缓存 "_GreyscaleBlend" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_GreyscaleBlend = 1f; // GreyscaleBlend 效果参数。

        [Header("Posterize")]
        [SerializeField] bool m_PosterizeEnabled; // Posterize 效果开关。
        public const string POSTERIZE_ON = "POSTERIZE_ON"; // Posterize 效果关键字。
        public const string POSTERIZEOUTLINE_ON = "POSTERIZEOUTLINE_ON"; // 色调分离作用于描边的子关键字。
        static readonly int s_PosterizeNumColorsPropertyId =
            Shader.PropertyToID("_PosterizeNumColors"); // 缓存 "_PosterizeNumColors" 的属性 ID。
        [Range(0f, 100f)] [SerializeField] float m_PosterizeNumColors = 8f; // PosterizeNumColors 效果参数。
        static readonly int s_PosterizeGammaPropertyId =
            Shader.PropertyToID("_PosterizeGamma"); // 缓存 "_PosterizeGamma" 的属性 ID。
        [Range(0.1f, 10f)] [SerializeField] float m_PosterizeGamma = 0.75f; // PosterizeGamma 效果参数。
        static readonly int s_PosterizeOutlinePropertyId =
            Shader.PropertyToID("_PosterizeOutline"); // 缓存 "_PosterizeOutline" 的属性 ID。
        [SerializeField] float m_PosterizeOutline; // PosterizeOutline 效果参数。

        [Header("Blur")]
        [SerializeField] bool m_BlurEnabled; // Blur 效果开关。
        public const string BLUR_ON = "BLUR_ON"; // Blur 效果关键字。
        public const string BLURISHD_ON = "BLURISHD_ON"; // 高清模糊子关键字。
        static readonly int s_BlurIntensityPropertyId =
            Shader.PropertyToID("_BlurIntensity"); // 缓存 "_BlurIntensity" 的属性 ID。
        [Range(0f, 100f)] [SerializeField] float m_BlurIntensity = 10f; // BlurIntensity 效果参数。
        static readonly int s_BlurHDPropertyId =
            Shader.PropertyToID("_BlurHD"); // 缓存 "_BlurHD" 的属性 ID。
        [SerializeField] float m_BlurHD; // BlurHD 效果参数。

        [Header("Motion Blur")]
        [SerializeField] bool m_MotionBlurEnabled; // MotionBlur 效果开关。
        public const string MOTIONBLUR_ON = "MOTIONBLUR_ON"; // MotionBlur 效果关键字。
        static readonly int s_MotionBlurAnglePropertyId =
            Shader.PropertyToID("_MotionBlurAngle"); // 缓存 "_MotionBlurAngle" 的属性 ID。
        [Range(-1f, 1f)] [SerializeField] float m_MotionBlurAngle = 0.1f; // MotionBlurAngle 效果参数。
        static readonly int s_MotionBlurDistPropertyId =
            Shader.PropertyToID("_MotionBlurDist"); // 缓存 "_MotionBlurDist" 的属性 ID。
        [Range(-3f, 3f)] [SerializeField] float m_MotionBlurDist = 1.25f; // MotionBlurDist 效果参数。

        [Header("Ghost")]
        [SerializeField] bool m_GhostEnabled; // Ghost 效果开关。
        public const string GHOST_ON = "GHOST_ON"; // Ghost 效果关键字。
        static readonly int s_GhostColorBoostPropertyId =
            Shader.PropertyToID("_GhostColorBoost"); // 缓存 "_GhostColorBoost" 的属性 ID。
        [Range(0f, 5f)] [SerializeField] float m_GhostColorBoost = 1f; // GhostColorBoost 效果参数。
        static readonly int s_GhostTransparencyPropertyId =
            Shader.PropertyToID("_GhostTransparency"); // 缓存 "_GhostTransparency" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_GhostTransparency; // GhostTransparency 效果参数。
        static readonly int s_GhostBlendPropertyId =
            Shader.PropertyToID("_GhostBlend"); // 缓存 "_GhostBlend" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_GhostBlend = 1f; // GhostBlend 效果参数。

        [Header("Hologram")]
        [SerializeField] bool m_HologramEnabled; // Hologram 效果开关。
        public const string HOLOGRAM_ON = "HOLOGRAM_ON"; // Hologram 效果关键字。
        static readonly int s_HologramStripesAmountPropertyId =
            Shader.PropertyToID("_HologramStripesAmount"); // 缓存 "_HologramStripesAmount" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_HologramStripesAmount = 0.1f; // HologramStripesAmount 效果参数。
        static readonly int s_HologramUnmodAmountPropertyId =
            Shader.PropertyToID("_HologramUnmodAmount"); // 缓存 "_HologramUnmodAmount" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_HologramUnmodAmount; // HologramUnmodAmount 效果参数。
        static readonly int s_HologramStripesSpeedPropertyId =
            Shader.PropertyToID("_HologramStripesSpeed"); // 缓存 "_HologramStripesSpeed" 的属性 ID。
        [Range(-20f, 20f)] [SerializeField] float m_HologramStripesSpeed = 4.5f; // HologramStripesSpeed 效果参数。
        static readonly int s_HologramMinAlphaPropertyId =
            Shader.PropertyToID("_HologramMinAlpha"); // 缓存 "_HologramMinAlpha" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_HologramMinAlpha = 0.1f; // HologramMinAlpha 效果参数。
        static readonly int s_HologramMaxAlphaPropertyId =
            Shader.PropertyToID("_HologramMaxAlpha"); // 缓存 "_HologramMaxAlpha" 的属性 ID。
        [Range(0f, 100f)] [SerializeField] float m_HologramMaxAlpha = 0.75f; // HologramMaxAlpha 效果参数。
        static readonly int s_HologramStripeColorPropertyId =
            Shader.PropertyToID("_HologramStripeColor"); // 缓存 "_HologramStripeColor" 的属性 ID。
        [SerializeField] Color m_HologramStripeColor = new Color(0f, 1f, 1f, 1f); // HologramStripeColor 效果参数。
        static readonly int s_HologramBlendPropertyId =
            Shader.PropertyToID("_HologramBlend"); // 缓存 "_HologramBlend" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_HologramBlend = 1f; // HologramBlend 效果参数。

        [Header("Chromatic Aberration")]
        [SerializeField] bool m_ChromaticAberrationEnabled; // ChromaticAberration 效果开关。
        public const string CHROMABERR_ON = "CHROMABERR_ON"; // ChromaticAberration 效果关键字。
        static readonly int s_ChromAberrAmountPropertyId =
            Shader.PropertyToID("_ChromAberrAmount"); // 缓存 "_ChromAberrAmount" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ChromAberrAmount = 1f; // ChromAberrAmount 效果参数。
        static readonly int s_ChromAberrAlphaPropertyId =
            Shader.PropertyToID("_ChromAberrAlpha"); // 缓存 "_ChromAberrAlpha" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ChromAberrAlpha = 0.4f; // ChromAberrAlpha 效果参数。

        [Header("Glitch")]
        [SerializeField] bool m_GlitchEnabled; // Glitch 效果开关。
        public const string GLITCH_ON = "GLITCH_ON"; // Glitch 效果关键字。
        static readonly int s_GlitchAmountPropertyId =
            Shader.PropertyToID("_GlitchAmount"); // 缓存 "_GlitchAmount" 的属性 ID。
        [Range(0f, 20f)] [SerializeField] float m_GlitchAmount = 3f; // GlitchAmount 效果参数。
        static readonly int s_GlitchSizePropertyId =
            Shader.PropertyToID("_GlitchSize"); // 缓存 "_GlitchSize" 的属性 ID。
        [Range(0.25f, 5f)] [SerializeField] float m_GlitchSize = 1f; // GlitchSize 效果参数。

        [Header("Flicker")]
        [SerializeField] bool m_FlickerEnabled; // Flicker 效果开关。
        public const string FLICKER_ON = "FLICKER_ON"; // Flicker 效果关键字。
        static readonly int s_FlickerPercentPropertyId =
            Shader.PropertyToID("_FlickerPercent"); // 缓存 "_FlickerPercent" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_FlickerPercent = 0.05f; // FlickerPercent 效果参数。
        static readonly int s_FlickerFreqPropertyId =
            Shader.PropertyToID("_FlickerFreq"); // 缓存 "_FlickerFreq" 的属性 ID。
        [Range(0f, 5f)] [SerializeField] float m_FlickerFreq = 0.2f; // FlickerFreq 效果参数。
        static readonly int s_FlickerAlphaPropertyId =
            Shader.PropertyToID("_FlickerAlpha"); // 缓存 "_FlickerAlpha" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_FlickerAlpha; // FlickerAlpha 效果参数。

        [Header("Shadow")]
        [SerializeField] bool m_ShadowEnabled; // Shadow 效果开关。
        public const string SHADOW_ON = "SHADOW_ON"; // Shadow 效果关键字。
        static readonly int s_ShadowXPropertyId =
            Shader.PropertyToID("_ShadowX"); // 缓存 "_ShadowX" 的属性 ID。
        [Range(-0.5f, 0.5f)] [SerializeField] float m_ShadowX = 0.1f; // ShadowX 效果参数。
        static readonly int s_ShadowYPropertyId =
            Shader.PropertyToID("_ShadowY"); // 缓存 "_ShadowY" 的属性 ID。
        [Range(-0.5f, 0.5f)] [SerializeField] float m_ShadowY = -0.05f; // ShadowY 效果参数。
        static readonly int s_ShadowAlphaPropertyId =
            Shader.PropertyToID("_ShadowAlpha"); // 缓存 "_ShadowAlpha" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ShadowAlpha = 0.5f; // ShadowAlpha 效果参数。
        static readonly int s_ShadowColorPropertyId =
            Shader.PropertyToID("_ShadowColor"); // 缓存 "_ShadowColor" 的属性 ID。
        [SerializeField] Color m_ShadowColor = new Color(0f, 0f, 0f, 1f); // ShadowColor 效果参数。

        [Header("Shine")]
        [SerializeField] bool m_ShineEnabled; // Shine 效果开关。
        public const string SHINE_ON = "SHINE_ON"; // Shine 效果关键字。
        static readonly int s_ShineColorPropertyId =
            Shader.PropertyToID("_ShineColor"); // 缓存 "_ShineColor" 的属性 ID。
        [SerializeField] Color m_ShineColor = new Color(1f, 1f, 1f, 1f); // ShineColor 效果参数。
        static readonly int s_ShineLocationPropertyId =
            Shader.PropertyToID("_ShineLocation"); // 缓存 "_ShineLocation" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ShineLocation = 0.5f; // ShineLocation 效果参数。
        static readonly int s_ShineRotatePropertyId =
            Shader.PropertyToID("_ShineRotate"); // 缓存 "_ShineRotate" 的属性 ID。
        [Range(0f, 6.2831f)] [SerializeField] float m_ShineRotate; // ShineRotate 效果参数。
        static readonly int s_ShineWidthPropertyId =
            Shader.PropertyToID("_ShineWidth"); // 缓存 "_ShineWidth" 的属性 ID。
        [Range(0.05f, 1f)] [SerializeField] float m_ShineWidth = 0.1f; // ShineWidth 效果参数。
        static readonly int s_ShineGlowPropertyId =
            Shader.PropertyToID("_ShineGlow"); // 缓存 "_ShineGlow" 的属性 ID。
        [Range(0f, 100f)] [SerializeField] float m_ShineGlow = 1f; // ShineGlow 效果参数。
        static readonly int s_ShineMaskPropertyId =
            Shader.PropertyToID("_ShineMask"); // 缓存 "_ShineMask" 的属性 ID。
        [SerializeField] Texture m_ShineMask; // ShineMask 效果参数。

        [Header("Contrast & Brightness")]
        [SerializeField] bool m_ContrastBrightnessEnabled; // ContrastBrightness 效果开关。
        public const string CONTRAST_ON = "CONTRAST_ON"; // ContrastBrightness 效果关键字。
        static readonly int s_ContrastPropertyId =
            Shader.PropertyToID("_Contrast"); // 缓存 "_Contrast" 的属性 ID。
        [Range(0f, 6f)] [SerializeField] float m_Contrast = 1f; // Contrast 效果参数。
        static readonly int s_BrightnessPropertyId =
            Shader.PropertyToID("_Brightness"); // 缓存 "_Brightness" 的属性 ID。
        [Range(-1f, 1f)] [SerializeField] float m_Brightness; // Brightness 效果参数。

        [Header("Overlay Texture")]
        [SerializeField] bool m_OverlayTextureEnabled; // OverlayTexture 效果开关。
        public const string OVERLAY_ON = "OVERLAY_ON"; // OverlayTexture 效果关键字。
        static readonly int s_OverlayTexPropertyId =
            Shader.PropertyToID("_OverlayTex"); // 缓存 "_OverlayTex" 的属性 ID。
        [SerializeField] Texture m_OverlayTex; // OverlayTex 效果参数。
        static readonly int s_OverlayColorPropertyId =
            Shader.PropertyToID("_OverlayColor"); // 缓存 "_OverlayColor" 的属性 ID。
        [SerializeField] Color m_OverlayColor = new Color(1f, 1f, 1f, 1f); // OverlayColor 效果参数。
        static readonly int s_OverlayGlowPropertyId =
            Shader.PropertyToID("_OverlayGlow"); // 缓存 "_OverlayGlow" 的属性 ID。
        [Range(0f, 25f)] [SerializeField] float m_OverlayGlow = 1f; // OverlayGlow 效果参数。
        static readonly int s_OverlayBlendPropertyId =
            Shader.PropertyToID("_OverlayBlend"); // 缓存 "_OverlayBlend" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_OverlayBlend = 1f; // OverlayBlend 效果参数。
        static readonly int s_OverlayTextureScrollXSpeedPropertyId =
            Shader.PropertyToID("_OverlayTextureScrollXSpeed"); // 缓存 "_OverlayTextureScrollXSpeed" 的属性 ID。
        [Range(-5f, 5f)] [SerializeField] float m_OverlayTextureScrollXSpeed = 0.25f;
        // OverlayTextureScrollXSpeed 效果参数。
        static readonly int s_OverlayTextureScrollYSpeedPropertyId =
            Shader.PropertyToID("_OverlayTextureScrollYSpeed"); // 缓存 "_OverlayTextureScrollYSpeed" 的属性 ID。
        [Range(-5f, 5f)] [SerializeField] float m_OverlayTextureScrollYSpeed = 0.25f;
        // OverlayTextureScrollYSpeed 效果参数。

        [Header("Alpha Cutoff")]
        [SerializeField] bool m_AlphaCutoffEnabled; // AlphaCutoff 效果开关。
        public const string ALPHACUTOFF_ON = "ALPHACUTOFF_ON"; // AlphaCutoff 效果关键字。
        static readonly int s_AlphaCutoffValuePropertyId =
            Shader.PropertyToID("_AlphaCutoffValue"); // 缓存 "_AlphaCutoffValue" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_AlphaCutoffValue = 0.25f; // AlphaCutoffValue 效果参数。

        [Header("Alpha Round")]
        [SerializeField] bool m_AlphaRoundEnabled; // AlphaRound 效果开关。
        public const string ALPHAROUND_ON = "ALPHAROUND_ON"; // AlphaRound 效果关键字。
        static readonly int s_AlphaRoundThresholdPropertyId =
            Shader.PropertyToID("_AlphaRoundThreshold"); // 缓存 "_AlphaRoundThreshold" 的属性 ID。
        [Range(0.005f, 1f)] [SerializeField] float m_AlphaRoundThreshold = 0.5f; // AlphaRoundThreshold 效果参数。

        [Header("Hand Drawn")]
        [SerializeField] bool m_HandDrawnEnabled; // HandDrawn 效果开关。
        public const string DOODLE_ON = "DOODLE_ON"; // HandDrawn 效果关键字。
        static readonly int s_HandDrawnAmountPropertyId =
            Shader.PropertyToID("_HandDrawnAmount"); // 缓存 "_HandDrawnAmount" 的属性 ID。
        [Range(0f, 20f)] [SerializeField] float m_HandDrawnAmount = 10f; // HandDrawnAmount 效果参数。
        static readonly int s_HandDrawnSpeedPropertyId =
            Shader.PropertyToID("_HandDrawnSpeed"); // 缓存 "_HandDrawnSpeed" 的属性 ID。
        [Range(1f, 15f)] [SerializeField] float m_HandDrawnSpeed = 5f; // HandDrawnSpeed 效果参数。

        [Header("Grass Movement / Wind")]
        [SerializeField] bool m_GrassMovementEnabled; // GrassMovement 效果开关。
        public const string WIND_ON = "WIND_ON"; // GrassMovement 效果关键字。
        public const string MANUALWIND_ON = "MANUALWIND_ON"; // 手动控制风摆的子关键字。
        static readonly int s_GrassSpeedPropertyId =
            Shader.PropertyToID("_GrassSpeed"); // 缓存 "_GrassSpeed" 的属性 ID。
        [Range(0f, 50f)] [SerializeField] float m_GrassSpeed = 2f; // GrassSpeed 效果参数。
        static readonly int s_GrassWindPropertyId =
            Shader.PropertyToID("_GrassWind"); // 缓存 "_GrassWind" 的属性 ID。
        [Range(0f, 50f)] [SerializeField] float m_GrassWind = 20f; // GrassWind 效果参数。
        static readonly int s_GrassRadialBendPropertyId =
            Shader.PropertyToID("_GrassRadialBend"); // 缓存 "_GrassRadialBend" 的属性 ID。
        [Range(0f, 5f)] [SerializeField] float m_GrassRadialBend = 0.1f; // GrassRadialBend 效果参数。
        static readonly int s_GrassManualTogglePropertyId =
            Shader.PropertyToID("_GrassManualToggle"); // 缓存 "_GrassManualToggle" 的属性 ID。
        [SerializeField] float m_GrassManualToggle; // GrassManualToggle 效果参数。
        static readonly int s_GrassManualAnimPropertyId =
            Shader.PropertyToID("_GrassManualAnim"); // 缓存 "_GrassManualAnim" 的属性 ID。
        [Range(-1f, 1f)] [SerializeField] float m_GrassManualAnim = 1f; // GrassManualAnim 效果参数。

        [Header("Wave")]
        [SerializeField] bool m_WaveEnabled; // Wave 效果开关。
        public const string WAVEUV_ON = "WAVEUV_ON"; // Wave 效果关键字。
        static readonly int s_WaveAmountPropertyId =
            Shader.PropertyToID("_WaveAmount"); // 缓存 "_WaveAmount" 的属性 ID。
        [Range(0f, 25f)] [SerializeField] float m_WaveAmount = 7f; // WaveAmount 效果参数。
        static readonly int s_WaveSpeedPropertyId =
            Shader.PropertyToID("_WaveSpeed"); // 缓存 "_WaveSpeed" 的属性 ID。
        [Range(0f, 25f)] [SerializeField] float m_WaveSpeed = 10f; // WaveSpeed 效果参数。
        static readonly int s_WaveStrengthPropertyId =
            Shader.PropertyToID("_WaveStrength"); // 缓存 "_WaveStrength" 的属性 ID。
        [Range(0f, 25f)] [SerializeField] float m_WaveStrength = 7.5f; // WaveStrength 效果参数。
        static readonly int s_WaveXPropertyId =
            Shader.PropertyToID("_WaveX"); // 缓存 "_WaveX" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_WaveX; // WaveX 效果参数。
        static readonly int s_WaveYPropertyId =
            Shader.PropertyToID("_WaveY"); // 缓存 "_WaveY" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_WaveY = 0.5f; // WaveY 效果参数。

        [Header("Round Wave")]
        [SerializeField] bool m_RoundWaveEnabled; // RoundWave 效果开关。
        public const string ROUNDWAVEUV_ON = "ROUNDWAVEUV_ON"; // RoundWave 效果关键字。
        static readonly int s_RoundWaveStrengthPropertyId =
            Shader.PropertyToID("_RoundWaveStrength"); // 缓存 "_RoundWaveStrength" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_RoundWaveStrength = 0.7f; // RoundWaveStrength 效果参数。
        static readonly int s_RoundWaveSpeedPropertyId =
            Shader.PropertyToID("_RoundWaveSpeed"); // 缓存 "_RoundWaveSpeed" 的属性 ID。
        [Range(0f, 5f)] [SerializeField] float m_RoundWaveSpeed = 2f; // RoundWaveSpeed 效果参数。

        [Header("Rect Size (Enable wireframe to see result)")]
        [SerializeField] bool m_RectSizeEnabled; // RectSize 效果开关。
        public const string RECTSIZE_ON = "RECTSIZE_ON"; // RectSize 效果关键字。
        static readonly int s_RectSizePropertyId =
            Shader.PropertyToID("_RectSize"); // 缓存 "_RectSize" 的属性 ID。
        [Range(1f, 4f)] [SerializeField] float m_RectSize = 1f; // RectSize 效果参数。

        [Header("Offset")]
        [SerializeField] bool m_OffsetEnabled; // Offset 效果开关。
        public const string OFFSETUV_ON = "OFFSETUV_ON"; // Offset 效果关键字。
        static readonly int s_OffsetUvXPropertyId =
            Shader.PropertyToID("_OffsetUvX"); // 缓存 "_OffsetUvX" 的属性 ID。
        [Range(-1f, 1f)] [SerializeField] float m_OffsetUvX; // OffsetUvX 效果参数。
        static readonly int s_OffsetUvYPropertyId =
            Shader.PropertyToID("_OffsetUvY"); // 缓存 "_OffsetUvY" 的属性 ID。
        [Range(-1f, 1f)] [SerializeField] float m_OffsetUvY; // OffsetUvY 效果参数。

        [Header("Clipping / Fill Amount")]
        [SerializeField] bool m_ClippingEnabled; // Clipping 效果开关。
        public const string CLIPPING_ON = "CLIPPING_ON"; // Clipping 效果关键字。
        static readonly int s_ClipUvLeftPropertyId =
            Shader.PropertyToID("_ClipUvLeft"); // 缓存 "_ClipUvLeft" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ClipUvLeft; // ClipUvLeft 效果参数。
        static readonly int s_ClipUvRightPropertyId =
            Shader.PropertyToID("_ClipUvRight"); // 缓存 "_ClipUvRight" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ClipUvRight; // ClipUvRight 效果参数。
        static readonly int s_ClipUvUpPropertyId =
            Shader.PropertyToID("_ClipUvUp"); // 缓存 "_ClipUvUp" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ClipUvUp; // ClipUvUp 效果参数。
        static readonly int s_ClipUvDownPropertyId =
            Shader.PropertyToID("_ClipUvDown"); // 缓存 "_ClipUvDown" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_ClipUvDown; // ClipUvDown 效果参数。

        [Header("Radial Clipping / Radial Fill")]
        [SerializeField] bool m_RadialClippingEnabled; // RadialClipping 效果开关。
        public const string RADIALCLIPPING_ON = "RADIALCLIPPING_ON"; // RadialClipping 效果关键字。
        static readonly int s_RadialStartAnglePropertyId =
            Shader.PropertyToID("_RadialStartAngle"); // 缓存 "_RadialStartAngle" 的属性 ID。
        [Range(0f, 360f)] [SerializeField] float m_RadialStartAngle = 90f; // RadialStartAngle 效果参数。
        static readonly int s_RadialClipPropertyId =
            Shader.PropertyToID("_RadialClip"); // 缓存 "_RadialClip" 的属性 ID。
        [Range(0f, 360f)] [SerializeField] float m_RadialClip = 45f; // RadialClip 效果参数。
        static readonly int s_RadialClip2PropertyId =
            Shader.PropertyToID("_RadialClip2"); // 缓存 "_RadialClip2" 的属性 ID。
        [Range(0f, 360f)] [SerializeField] float m_RadialClip2; // RadialClip2 效果参数。

        [Header("Texture Scroll")]
        [SerializeField] bool m_TextureScrollEnabled; // TextureScroll 效果开关。
        public const string TEXTURESCROLL_ON = "TEXTURESCROLL_ON"; // TextureScroll 效果关键字。
        static readonly int s_TextureScrollXSpeedPropertyId =
            Shader.PropertyToID("_TextureScrollXSpeed"); // 缓存 "_TextureScrollXSpeed" 的属性 ID。
        [Range(-5f, 5f)] [SerializeField] float m_TextureScrollXSpeed = 1f; // TextureScrollXSpeed 效果参数。
        static readonly int s_TextureScrollYSpeedPropertyId =
            Shader.PropertyToID("_TextureScrollYSpeed"); // 缓存 "_TextureScrollYSpeed" 的属性 ID。
        [Range(-5f, 5f)] [SerializeField] float m_TextureScrollYSpeed; // TextureScrollYSpeed 效果参数。

        [Header("Zoom")]
        [SerializeField] bool m_ZoomEnabled; // Zoom 效果开关。
        public const string ZOOMUV_ON = "ZOOMUV_ON"; // Zoom 效果关键字。
        static readonly int s_ZoomUvAmountPropertyId =
            Shader.PropertyToID("_ZoomUvAmount"); // 缓存 "_ZoomUvAmount" 的属性 ID。
        [Range(0.1f, 5f)] [SerializeField] float m_ZoomUvAmount = 0.5f; // ZoomUvAmount 效果参数。

        [Header("Distortion")]
        [SerializeField] bool m_DistortionEnabled; // Distortion 效果开关。
        public const string DISTORT_ON = "DISTORT_ON"; // Distortion 效果关键字。
        static readonly int s_DistortTexPropertyId =
            Shader.PropertyToID("_DistortTex"); // 缓存 "_DistortTex" 的属性 ID。
        [SerializeField] Texture m_DistortTex; // DistortTex 效果参数。
        static readonly int s_DistortAmountPropertyId =
            Shader.PropertyToID("_DistortAmount"); // 缓存 "_DistortAmount" 的属性 ID。
        [Range(0f, 2f)] [SerializeField] float m_DistortAmount = 0.5f; // DistortAmount 效果参数。
        static readonly int s_DistortTexXSpeedPropertyId =
            Shader.PropertyToID("_DistortTexXSpeed"); // 缓存 "_DistortTexXSpeed" 的属性 ID。
        [Range(-50f, 50f)] [SerializeField] float m_DistortTexXSpeed = 5f; // DistortTexXSpeed 效果参数。
        static readonly int s_DistortTexYSpeedPropertyId =
            Shader.PropertyToID("_DistortTexYSpeed"); // 缓存 "_DistortTexYSpeed" 的属性 ID。
        [Range(-50f, 50f)] [SerializeField] float m_DistortTexYSpeed = 5f; // DistortTexYSpeed 效果参数。

        [Header("Warp Distortion")]
        [SerializeField] bool m_WarpDistortionEnabled; // WarpDistortion 效果开关。
        public const string WARP_ON = "WARP_ON"; // WarpDistortion 效果关键字。
        static readonly int s_WarpStrengthPropertyId =
            Shader.PropertyToID("_WarpStrength"); // 缓存 "_WarpStrength" 的属性 ID。
        [Range(0f, 0.1f)] [SerializeField] float m_WarpStrength = 0.025f; // WarpStrength 效果参数。
        static readonly int s_WarpSpeedPropertyId =
            Shader.PropertyToID("_WarpSpeed"); // 缓存 "_WarpSpeed" 的属性 ID。
        [Range(0f, 25f)] [SerializeField] float m_WarpSpeed = 8f; // WarpSpeed 效果参数。
        static readonly int s_WarpScalePropertyId =
            Shader.PropertyToID("_WarpScale"); // 缓存 "_WarpScale" 的属性 ID。
        [Range(0.05f, 3f)] [SerializeField] float m_WarpScale = 0.5f; // WarpScale 效果参数。

        [Header("Twist")]
        [SerializeField] bool m_TwistEnabled; // Twist 效果开关。
        public const string TWISTUV_ON = "TWISTUV_ON"; // Twist 效果关键字。
        static readonly int s_TwistUvAmountPropertyId =
            Shader.PropertyToID("_TwistUvAmount"); // 缓存 "_TwistUvAmount" 的属性 ID。
        [Range(0f, 3.1416f)] [SerializeField] float m_TwistUvAmount = 1f; // TwistUvAmount 效果参数。
        static readonly int s_TwistUvPosXPropertyId =
            Shader.PropertyToID("_TwistUvPosX"); // 缓存 "_TwistUvPosX" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_TwistUvPosX = 0.5f; // TwistUvPosX 效果参数。
        static readonly int s_TwistUvPosYPropertyId =
            Shader.PropertyToID("_TwistUvPosY"); // 缓存 "_TwistUvPosY" 的属性 ID。
        [Range(0f, 1f)] [SerializeField] float m_TwistUvPosY = 0.5f; // TwistUvPosY 效果参数。
        static readonly int s_TwistUvRadiusPropertyId =
            Shader.PropertyToID("_TwistUvRadius"); // 缓存 "_TwistUvRadius" 的属性 ID。
        [Range(0f, 3f)] [SerializeField] float m_TwistUvRadius = 0.75f; // TwistUvRadius 效果参数。

        [Header("Rotate")]
        [SerializeField] bool m_RotateEnabled; // Rotate 效果开关。
        public const string ROTATEUV_ON = "ROTATEUV_ON"; // Rotate 效果关键字。
        static readonly int s_RotateUvAmountPropertyId =
            Shader.PropertyToID("_RotateUvAmount"); // 缓存 "_RotateUvAmount" 的属性 ID。
        [Range(0f, 6.2831f)] [SerializeField] float m_RotateUvAmount; // RotateUvAmount 效果参数。

        [Header("Polar Coordinates (Tile texture for good results)")]
        [SerializeField] bool m_PolarCoordinatesEnabled; // PolarCoordinates 效果开关。
        public const string POLARUV_ON = "POLARUV_ON"; // PolarCoordinates 效果关键字。

        [Header("Fish Eye")]
        [SerializeField] bool m_FishEyeEnabled; // FishEye 效果开关。
        public const string FISHEYE_ON = "FISHEYE_ON"; // FishEye 效果关键字。
        static readonly int s_FishEyeUvAmountPropertyId =
            Shader.PropertyToID("_FishEyeUvAmount"); // 缓存 "_FishEyeUvAmount" 的属性 ID。
        [Range(0f, 0.5f)] [SerializeField] float m_FishEyeUvAmount = 0.35f; // FishEyeUvAmount 效果参数。

        [Header("Pinch")]
        [SerializeField] bool m_PinchEnabled; // Pinch 效果开关。
        public const string PINCH_ON = "PINCH_ON"; // Pinch 效果关键字。
        static readonly int s_PinchUvAmountPropertyId =
            Shader.PropertyToID("_PinchUvAmount"); // 缓存 "_PinchUvAmount" 的属性 ID。
        [Range(0f, 0.5f)] [SerializeField] float m_PinchUvAmount = 0.35f; // PinchUvAmount 效果参数。

        [Header("Shake")]
        [SerializeField] bool m_ShakeEnabled; // Shake 效果开关。
        public const string SHAKEUV_ON = "SHAKEUV_ON"; // Shake 效果关键字。
        static readonly int s_ShakeUvSpeedPropertyId =
            Shader.PropertyToID("_ShakeUvSpeed"); // 缓存 "_ShakeUvSpeed" 的属性 ID。
        [Range(0f, 20f)] [SerializeField] float m_ShakeUvSpeed = 2.5f; // ShakeUvSpeed 效果参数。
        static readonly int s_ShakeUvXPropertyId =
            Shader.PropertyToID("_ShakeUvX"); // 缓存 "_ShakeUvX" 的属性 ID。
        [Range(0f, 5f)] [SerializeField] float m_ShakeUvX = 1.5f; // ShakeUvX 效果参数。
        static readonly int s_ShakeUvYPropertyId =
            Shader.PropertyToID("_ShakeUvY"); // 缓存 "_ShakeUvY" 的属性 ID。
        [Range(0f, 5f)] [SerializeField] float m_ShakeUvY = 1f; // ShakeUvY 效果参数。

        // 供业务脚本和动画调用的公开属性，内部仍由序列化字段保存。
        /// <summary>获取或设置 Glow 效果开关。</summary>
        public bool glowEnabled
        {
            get { return m_GlowEnabled; }
            set { m_GlowEnabled = value; }
        }

        /// <summary>获取或设置 GlowColor 效果参数。</summary>
        public Color glowColor
        {
            get { return m_GlowColor; }
            set { m_GlowColor = value; }
        }

        /// <summary>获取或设置 Glow 效果参数。</summary>
        public float glow
        {
            get { return m_Glow; }
            set { m_Glow = value; }
        }

        /// <summary>获取或设置 GlowGlobal 效果参数。</summary>
        public float glowGlobal
        {
            get { return m_GlowGlobal; }
            set { m_GlowGlobal = value; }
        }

        /// <summary>获取或设置 GlowTex 效果参数。</summary>
        public Texture glowTex
        {
            get { return m_GlowTex; }
            set { m_GlowTex = value; }
        }

        /// <summary>获取或设置 Fade 效果开关。</summary>
        public bool fadeEnabled
        {
            get { return m_FadeEnabled; }
            set { m_FadeEnabled = value; }
        }

        /// <summary>获取或设置 FadeTex 效果参数。</summary>
        public Texture fadeTex
        {
            get { return m_FadeTex; }
            set { m_FadeTex = value; }
        }

        /// <summary>获取或设置 FadeAmount 效果参数。</summary>
        public float fadeAmount
        {
            get { return m_FadeAmount; }
            set { m_FadeAmount = value; }
        }

        /// <summary>获取或设置 FadeBurnWidth 效果参数。</summary>
        public float fadeBurnWidth
        {
            get { return m_FadeBurnWidth; }
            set { m_FadeBurnWidth = value; }
        }

        /// <summary>获取或设置 FadeBurnTransition 效果参数。</summary>
        public float fadeBurnTransition
        {
            get { return m_FadeBurnTransition; }
            set { m_FadeBurnTransition = value; }
        }

        /// <summary>获取或设置 FadeBurnColor 效果参数。</summary>
        public Color fadeBurnColor
        {
            get { return m_FadeBurnColor; }
            set { m_FadeBurnColor = value; }
        }

        /// <summary>获取或设置 FadeBurnTex 效果参数。</summary>
        public Texture fadeBurnTex
        {
            get { return m_FadeBurnTex; }
            set { m_FadeBurnTex = value; }
        }

        /// <summary>获取或设置 FadeBurnGlow 效果参数。</summary>
        public float fadeBurnGlow
        {
            get { return m_FadeBurnGlow; }
            set { m_FadeBurnGlow = value; }
        }

        /// <summary>获取或设置 Outline 效果开关。</summary>
        public bool outlineEnabled
        {
            get { return m_OutlineEnabled; }
            set { m_OutlineEnabled = value; }
        }

        /// <summary>获取或设置 OutlineColor 效果参数。</summary>
        public Color outlineColor
        {
            get { return m_OutlineColor; }
            set { m_OutlineColor = value; }
        }

        /// <summary>获取或设置 OutlineAlpha 效果参数。</summary>
        public float outlineAlpha
        {
            get { return m_OutlineAlpha; }
            set { m_OutlineAlpha = value; }
        }

        /// <summary>获取或设置 OutlineGlow 效果参数。</summary>
        public float outlineGlow
        {
            get { return m_OutlineGlow; }
            set { m_OutlineGlow = value; }
        }

        /// <summary>获取或设置 OutlineWidth 效果参数。</summary>
        public float outlineWidth
        {
            get { return m_OutlineWidth; }
            set { m_OutlineWidth = value; }
        }

        /// <summary>获取或设置 AlphaOutline 效果开关。</summary>
        public bool alphaOutlineEnabled
        {
            get { return m_AlphaOutlineEnabled; }
            set { m_AlphaOutlineEnabled = value; }
        }

        /// <summary>获取或设置 AlphaOutlineColor 效果参数。</summary>
        public Color alphaOutlineColor
        {
            get { return m_AlphaOutlineColor; }
            set { m_AlphaOutlineColor = value; }
        }

        /// <summary>获取或设置 AlphaOutlineGlow 效果参数。</summary>
        public float alphaOutlineGlow
        {
            get { return m_AlphaOutlineGlow; }
            set { m_AlphaOutlineGlow = value; }
        }

        /// <summary>获取或设置 AlphaOutlinePower 效果参数。</summary>
        public float alphaOutlinePower
        {
            get { return m_AlphaOutlinePower; }
            set { m_AlphaOutlinePower = value; }
        }

        /// <summary>获取或设置 AlphaOutlineMinAlpha 效果参数。</summary>
        public float alphaOutlineMinAlpha
        {
            get { return m_AlphaOutlineMinAlpha; }
            set { m_AlphaOutlineMinAlpha = value; }
        }

        /// <summary>获取或设置 AlphaOutlineBlend 效果参数。</summary>
        public float alphaOutlineBlend
        {
            get { return m_AlphaOutlineBlend; }
            set { m_AlphaOutlineBlend = value; }
        }

        /// <summary>获取或设置 InnerOutline 效果开关。</summary>
        public bool innerOutlineEnabled
        {
            get { return m_InnerOutlineEnabled; }
            set { m_InnerOutlineEnabled = value; }
        }

        /// <summary>获取或设置 InnerOutlineColor 效果参数。</summary>
        public Color innerOutlineColor
        {
            get { return m_InnerOutlineColor; }
            set { m_InnerOutlineColor = value; }
        }

        /// <summary>获取或设置 InnerOutlineThickness 效果参数。</summary>
        public float innerOutlineThickness
        {
            get { return m_InnerOutlineThickness; }
            set { m_InnerOutlineThickness = value; }
        }

        /// <summary>获取或设置 InnerOutlineAlpha 效果参数。</summary>
        public float innerOutlineAlpha
        {
            get { return m_InnerOutlineAlpha; }
            set { m_InnerOutlineAlpha = value; }
        }

        /// <summary>获取或设置 InnerOutlineGlow 效果参数。</summary>
        public float innerOutlineGlow
        {
            get { return m_InnerOutlineGlow; }
            set { m_InnerOutlineGlow = value; }
        }

        /// <summary>获取或设置 OnlyInnerOutline 效果参数。</summary>
        public float onlyInnerOutline
        {
            get { return m_OnlyInnerOutline; }
            set { m_OnlyInnerOutline = value; }
        }

        /// <summary>获取或设置 GradientRadialGradient 效果开关。</summary>
        public bool gradientRadialGradientEnabled
        {
            get { return m_GradientRadialGradientEnabled; }
            set { m_GradientRadialGradientEnabled = value; }
        }

        /// <summary>获取或设置 GradIsRadial 效果参数。</summary>
        public float gradIsRadial
        {
            get { return m_GradIsRadial; }
            set { m_GradIsRadial = value; }
        }

        /// <summary>获取或设置 GradBlend 效果参数。</summary>
        public float gradBlend
        {
            get { return m_GradBlend; }
            set { m_GradBlend = value; }
        }

        /// <summary>获取或设置 GradTopLeftCol 效果参数。</summary>
        public Color gradTopLeftCol
        {
            get { return m_GradTopLeftCol; }
            set { m_GradTopLeftCol = value; }
        }

        /// <summary>获取或设置 GradTopRightCol 效果参数。</summary>
        public Color gradTopRightCol
        {
            get { return m_GradTopRightCol; }
            set { m_GradTopRightCol = value; }
        }

        /// <summary>获取或设置 GradBotLeftCol 效果参数。</summary>
        public Color gradBotLeftCol
        {
            get { return m_GradBotLeftCol; }
            set { m_GradBotLeftCol = value; }
        }

        /// <summary>获取或设置 GradBotRightCol 效果参数。</summary>
        public Color gradBotRightCol
        {
            get { return m_GradBotRightCol; }
            set { m_GradBotRightCol = value; }
        }

        /// <summary>获取或设置 GradBoostX 效果参数。</summary>
        public float gradBoostX
        {
            get { return m_GradBoostX; }
            set { m_GradBoostX = value; }
        }

        /// <summary>获取或设置 GradBoostY 效果参数。</summary>
        public float gradBoostY
        {
            get { return m_GradBoostY; }
            set { m_GradBoostY = value; }
        }

        /// <summary>获取或设置 ColorSwap 效果开关。</summary>
        public bool colorSwapEnabled
        {
            get { return m_ColorSwapEnabled; }
            set { m_ColorSwapEnabled = value; }
        }

        /// <summary>获取或设置 ColorSwapTex 效果参数。</summary>
        public Texture colorSwapTex
        {
            get { return m_ColorSwapTex; }
            set { m_ColorSwapTex = value; }
        }

        /// <summary>获取或设置 ColorSwapRed 效果参数。</summary>
        public Color colorSwapRed
        {
            get { return m_ColorSwapRed; }
            set { m_ColorSwapRed = value; }
        }

        /// <summary>获取或设置 ColorSwapRedLuminosity 效果参数。</summary>
        public float colorSwapRedLuminosity
        {
            get { return m_ColorSwapRedLuminosity; }
            set { m_ColorSwapRedLuminosity = value; }
        }

        /// <summary>获取或设置 ColorSwapGreen 效果参数。</summary>
        public Color colorSwapGreen
        {
            get { return m_ColorSwapGreen; }
            set { m_ColorSwapGreen = value; }
        }

        /// <summary>获取或设置 ColorSwapGreenLuminosity 效果参数。</summary>
        public float colorSwapGreenLuminosity
        {
            get { return m_ColorSwapGreenLuminosity; }
            set { m_ColorSwapGreenLuminosity = value; }
        }

        /// <summary>获取或设置 ColorSwapBlue 效果参数。</summary>
        public Color colorSwapBlue
        {
            get { return m_ColorSwapBlue; }
            set { m_ColorSwapBlue = value; }
        }

        /// <summary>获取或设置 ColorSwapBlueLuminosity 效果参数。</summary>
        public float colorSwapBlueLuminosity
        {
            get { return m_ColorSwapBlueLuminosity; }
            set { m_ColorSwapBlueLuminosity = value; }
        }

        /// <summary>获取或设置 ColorSwapBlend 效果参数。</summary>
        public float colorSwapBlend
        {
            get { return m_ColorSwapBlend; }
            set { m_ColorSwapBlend = value; }
        }

        /// <summary>获取或设置 HueShift 效果开关。</summary>
        public bool hueShiftEnabled
        {
            get { return m_HueShiftEnabled; }
            set { m_HueShiftEnabled = value; }
        }

        /// <summary>获取或设置 HsvShift 效果参数。</summary>
        public float hsvShift
        {
            get { return m_HsvShift; }
            set { m_HsvShift = value; }
        }

        /// <summary>获取或设置 HsvSaturation 效果参数。</summary>
        public float hsvSaturation
        {
            get { return m_HsvSaturation; }
            set { m_HsvSaturation = value; }
        }

        /// <summary>获取或设置 HsvBright 效果参数。</summary>
        public float hsvBright
        {
            get { return m_HsvBright; }
            set { m_HsvBright = value; }
        }

        /// <summary>获取或设置 Change1Color 效果开关。</summary>
        public bool change1ColorEnabled
        {
            get { return m_Change1ColorEnabled; }
            set { m_Change1ColorEnabled = value; }
        }

        /// <summary>获取或设置 ColorChangeTolerance 效果参数。</summary>
        public float colorChangeTolerance
        {
            get { return m_ColorChangeTolerance; }
            set { m_ColorChangeTolerance = value; }
        }

        /// <summary>获取或设置 ColorChangeTarget 效果参数。</summary>
        public Color colorChangeTarget
        {
            get { return m_ColorChangeTarget; }
            set { m_ColorChangeTarget = value; }
        }

        /// <summary>获取或设置 ColorChangeNewCol 效果参数。</summary>
        public Color colorChangeNewCol
        {
            get { return m_ColorChangeNewCol; }
            set { m_ColorChangeNewCol = value; }
        }

        /// <summary>获取或设置 ColorChangeLuminosity 效果参数。</summary>
        public float colorChangeLuminosity
        {
            get { return m_ColorChangeLuminosity; }
            set { m_ColorChangeLuminosity = value; }
        }

        /// <summary>获取或设置 ColorRamp 效果开关。</summary>
        public bool colorRampEnabled
        {
            get { return m_ColorRampEnabled; }
            set { m_ColorRampEnabled = value; }
        }

        /// <summary>获取或设置 ColorRampTex 效果参数。</summary>
        public Texture colorRampTex
        {
            get { return m_ColorRampTex; }
            set { m_ColorRampTex = value; }
        }

        /// <summary>获取或设置 ColorRampLuminosity 效果参数。</summary>
        public float colorRampLuminosity
        {
            get { return m_ColorRampLuminosity; }
            set { m_ColorRampLuminosity = value; }
        }

        /// <summary>获取或设置 ColorRampOutline 效果参数。</summary>
        public float colorRampOutline
        {
            get { return m_ColorRampOutline; }
            set { m_ColorRampOutline = value; }
        }

        /// <summary>获取或设置 ColorRampBlend 效果参数。</summary>
        public float colorRampBlend
        {
            get { return m_ColorRampBlend; }
            set { m_ColorRampBlend = value; }
        }

        /// <summary>获取或设置 HitEffect 效果开关。</summary>
        public bool hitEffectEnabled
        {
            get { return m_HitEffectEnabled; }
            set { m_HitEffectEnabled = value; }
        }

        /// <summary>获取或设置 HitEffectColor 效果参数。</summary>
        public Color hitEffectColor
        {
            get { return m_HitEffectColor; }
            set { m_HitEffectColor = value; }
        }

        /// <summary>获取或设置 HitEffectGlow 效果参数。</summary>
        public float hitEffectGlow
        {
            get { return m_HitEffectGlow; }
            set { m_HitEffectGlow = value; }
        }

        /// <summary>获取或设置 HitEffectBlend 效果参数。</summary>
        public float hitEffectBlend
        {
            get { return m_HitEffectBlend; }
            set { m_HitEffectBlend = value; }
        }

        /// <summary>获取或设置 Negative 效果开关。</summary>
        public bool negativeEnabled
        {
            get { return m_NegativeEnabled; }
            set { m_NegativeEnabled = value; }
        }

        /// <summary>获取或设置 NegativeAmount 效果参数。</summary>
        public float negativeAmount
        {
            get { return m_NegativeAmount; }
            set { m_NegativeAmount = value; }
        }

        /// <summary>获取或设置 Pixelate 效果开关。</summary>
        public bool pixelateEnabled
        {
            get { return m_PixelateEnabled; }
            set { m_PixelateEnabled = value; }
        }

        /// <summary>获取或设置 PixelateSize 效果参数。</summary>
        public float pixelateSize
        {
            get { return m_PixelateSize; }
            set { m_PixelateSize = value; }
        }

        /// <summary>获取或设置 GreyScale 效果开关。</summary>
        public bool greyScaleEnabled
        {
            get { return m_GreyScaleEnabled; }
            set { m_GreyScaleEnabled = value; }
        }

        /// <summary>获取或设置 GreyscaleLuminosity 效果参数。</summary>
        public float greyscaleLuminosity
        {
            get { return m_GreyscaleLuminosity; }
            set { m_GreyscaleLuminosity = value; }
        }

        /// <summary>获取或设置 GreyscaleTintColor 效果参数。</summary>
        public Color greyscaleTintColor
        {
            get { return m_GreyscaleTintColor; }
            set { m_GreyscaleTintColor = value; }
        }

        /// <summary>获取或设置 GreyscaleOutline 效果参数。</summary>
        public float greyscaleOutline
        {
            get { return m_GreyscaleOutline; }
            set { m_GreyscaleOutline = value; }
        }

        /// <summary>获取或设置 GreyscaleBlend 效果参数。</summary>
        public float greyscaleBlend
        {
            get { return m_GreyscaleBlend; }
            set { m_GreyscaleBlend = value; }
        }

        /// <summary>获取或设置 Posterize 效果开关。</summary>
        public bool posterizeEnabled
        {
            get { return m_PosterizeEnabled; }
            set { m_PosterizeEnabled = value; }
        }

        /// <summary>获取或设置 PosterizeNumColors 效果参数。</summary>
        public float posterizeNumColors
        {
            get { return m_PosterizeNumColors; }
            set { m_PosterizeNumColors = value; }
        }

        /// <summary>获取或设置 PosterizeGamma 效果参数。</summary>
        public float posterizeGamma
        {
            get { return m_PosterizeGamma; }
            set { m_PosterizeGamma = value; }
        }

        /// <summary>获取或设置 PosterizeOutline 效果参数。</summary>
        public float posterizeOutline
        {
            get { return m_PosterizeOutline; }
            set { m_PosterizeOutline = value; }
        }

        /// <summary>获取或设置 Blur 效果开关。</summary>
        public bool blurEnabled
        {
            get { return m_BlurEnabled; }
            set { m_BlurEnabled = value; }
        }

        /// <summary>获取或设置 BlurIntensity 效果参数。</summary>
        public float blurIntensity
        {
            get { return m_BlurIntensity; }
            set { m_BlurIntensity = value; }
        }

        /// <summary>获取或设置 BlurHD 效果参数。</summary>
        public float blurHD
        {
            get { return m_BlurHD; }
            set { m_BlurHD = value; }
        }

        /// <summary>获取或设置 MotionBlur 效果开关。</summary>
        public bool motionBlurEnabled
        {
            get { return m_MotionBlurEnabled; }
            set { m_MotionBlurEnabled = value; }
        }

        /// <summary>获取或设置 MotionBlurAngle 效果参数。</summary>
        public float motionBlurAngle
        {
            get { return m_MotionBlurAngle; }
            set { m_MotionBlurAngle = value; }
        }

        /// <summary>获取或设置 MotionBlurDist 效果参数。</summary>
        public float motionBlurDist
        {
            get { return m_MotionBlurDist; }
            set { m_MotionBlurDist = value; }
        }

        /// <summary>获取或设置 Ghost 效果开关。</summary>
        public bool ghostEnabled
        {
            get { return m_GhostEnabled; }
            set { m_GhostEnabled = value; }
        }

        /// <summary>获取或设置 GhostColorBoost 效果参数。</summary>
        public float ghostColorBoost
        {
            get { return m_GhostColorBoost; }
            set { m_GhostColorBoost = value; }
        }

        /// <summary>获取或设置 GhostTransparency 效果参数。</summary>
        public float ghostTransparency
        {
            get { return m_GhostTransparency; }
            set { m_GhostTransparency = value; }
        }

        /// <summary>获取或设置 GhostBlend 效果参数。</summary>
        public float ghostBlend
        {
            get { return m_GhostBlend; }
            set { m_GhostBlend = value; }
        }

        /// <summary>获取或设置 Hologram 效果开关。</summary>
        public bool hologramEnabled
        {
            get { return m_HologramEnabled; }
            set { m_HologramEnabled = value; }
        }

        /// <summary>获取或设置 HologramStripesAmount 效果参数。</summary>
        public float hologramStripesAmount
        {
            get { return m_HologramStripesAmount; }
            set { m_HologramStripesAmount = value; }
        }

        /// <summary>获取或设置 HologramUnmodAmount 效果参数。</summary>
        public float hologramUnmodAmount
        {
            get { return m_HologramUnmodAmount; }
            set { m_HologramUnmodAmount = value; }
        }

        /// <summary>获取或设置 HologramStripesSpeed 效果参数。</summary>
        public float hologramStripesSpeed
        {
            get { return m_HologramStripesSpeed; }
            set { m_HologramStripesSpeed = value; }
        }

        /// <summary>获取或设置 HologramMinAlpha 效果参数。</summary>
        public float hologramMinAlpha
        {
            get { return m_HologramMinAlpha; }
            set { m_HologramMinAlpha = value; }
        }

        /// <summary>获取或设置 HologramMaxAlpha 效果参数。</summary>
        public float hologramMaxAlpha
        {
            get { return m_HologramMaxAlpha; }
            set { m_HologramMaxAlpha = value; }
        }

        /// <summary>获取或设置 HologramStripeColor 效果参数。</summary>
        public Color hologramStripeColor
        {
            get { return m_HologramStripeColor; }
            set { m_HologramStripeColor = value; }
        }

        /// <summary>获取或设置 HologramBlend 效果参数。</summary>
        public float hologramBlend
        {
            get { return m_HologramBlend; }
            set { m_HologramBlend = value; }
        }

        /// <summary>获取或设置 ChromaticAberration 效果开关。</summary>
        public bool chromaticAberrationEnabled
        {
            get { return m_ChromaticAberrationEnabled; }
            set { m_ChromaticAberrationEnabled = value; }
        }

        /// <summary>获取或设置 ChromAberrAmount 效果参数。</summary>
        public float chromAberrAmount
        {
            get { return m_ChromAberrAmount; }
            set { m_ChromAberrAmount = value; }
        }

        /// <summary>获取或设置 ChromAberrAlpha 效果参数。</summary>
        public float chromAberrAlpha
        {
            get { return m_ChromAberrAlpha; }
            set { m_ChromAberrAlpha = value; }
        }

        /// <summary>获取或设置 Glitch 效果开关。</summary>
        public bool glitchEnabled
        {
            get { return m_GlitchEnabled; }
            set { m_GlitchEnabled = value; }
        }

        /// <summary>获取或设置 GlitchAmount 效果参数。</summary>
        public float glitchAmount
        {
            get { return m_GlitchAmount; }
            set { m_GlitchAmount = value; }
        }

        /// <summary>获取或设置 GlitchSize 效果参数。</summary>
        public float glitchSize
        {
            get { return m_GlitchSize; }
            set { m_GlitchSize = value; }
        }

        /// <summary>获取或设置 Flicker 效果开关。</summary>
        public bool flickerEnabled
        {
            get { return m_FlickerEnabled; }
            set { m_FlickerEnabled = value; }
        }

        /// <summary>获取或设置 FlickerPercent 效果参数。</summary>
        public float flickerPercent
        {
            get { return m_FlickerPercent; }
            set { m_FlickerPercent = value; }
        }

        /// <summary>获取或设置 FlickerFreq 效果参数。</summary>
        public float flickerFreq
        {
            get { return m_FlickerFreq; }
            set { m_FlickerFreq = value; }
        }

        /// <summary>获取或设置 FlickerAlpha 效果参数。</summary>
        public float flickerAlpha
        {
            get { return m_FlickerAlpha; }
            set { m_FlickerAlpha = value; }
        }

        /// <summary>获取或设置 Shadow 效果开关。</summary>
        public bool shadowEnabled
        {
            get { return m_ShadowEnabled; }
            set { m_ShadowEnabled = value; }
        }

        /// <summary>获取或设置 ShadowX 效果参数。</summary>
        public float shadowX
        {
            get { return m_ShadowX; }
            set { m_ShadowX = value; }
        }

        /// <summary>获取或设置 ShadowY 效果参数。</summary>
        public float shadowY
        {
            get { return m_ShadowY; }
            set { m_ShadowY = value; }
        }

        /// <summary>获取或设置 ShadowAlpha 效果参数。</summary>
        public float shadowAlpha
        {
            get { return m_ShadowAlpha; }
            set { m_ShadowAlpha = value; }
        }

        /// <summary>获取或设置 ShadowColor 效果参数。</summary>
        public Color shadowColor
        {
            get { return m_ShadowColor; }
            set { m_ShadowColor = value; }
        }

        /// <summary>获取或设置 Shine 效果开关。</summary>
        public bool shineEnabled
        {
            get { return m_ShineEnabled; }
            set { m_ShineEnabled = value; }
        }

        /// <summary>获取或设置 ShineColor 效果参数。</summary>
        public Color shineColor
        {
            get { return m_ShineColor; }
            set { m_ShineColor = value; }
        }

        /// <summary>获取或设置 ShineLocation 效果参数。</summary>
        public float shineLocation
        {
            get { return m_ShineLocation; }
            set { m_ShineLocation = value; }
        }

        /// <summary>获取或设置 ShineRotate 效果参数。</summary>
        public float shineRotate
        {
            get { return m_ShineRotate; }
            set { m_ShineRotate = value; }
        }

        /// <summary>获取或设置 ShineWidth 效果参数。</summary>
        public float shineWidth
        {
            get { return m_ShineWidth; }
            set { m_ShineWidth = value; }
        }

        /// <summary>获取或设置 ShineGlow 效果参数。</summary>
        public float shineGlow
        {
            get { return m_ShineGlow; }
            set { m_ShineGlow = value; }
        }

        /// <summary>获取或设置 ShineMask 效果参数。</summary>
        public Texture shineMask
        {
            get { return m_ShineMask; }
            set { m_ShineMask = value; }
        }

        /// <summary>获取或设置 ContrastBrightness 效果开关。</summary>
        public bool contrastBrightnessEnabled
        {
            get { return m_ContrastBrightnessEnabled; }
            set { m_ContrastBrightnessEnabled = value; }
        }

        /// <summary>获取或设置 Contrast 效果参数。</summary>
        public float contrast
        {
            get { return m_Contrast; }
            set { m_Contrast = value; }
        }

        /// <summary>获取或设置 Brightness 效果参数。</summary>
        public float brightness
        {
            get { return m_Brightness; }
            set { m_Brightness = value; }
        }

        /// <summary>获取或设置 OverlayTexture 效果开关。</summary>
        public bool overlayTextureEnabled
        {
            get { return m_OverlayTextureEnabled; }
            set { m_OverlayTextureEnabled = value; }
        }

        /// <summary>获取或设置 OverlayTex 效果参数。</summary>
        public Texture overlayTex
        {
            get { return m_OverlayTex; }
            set { m_OverlayTex = value; }
        }

        /// <summary>获取或设置 OverlayColor 效果参数。</summary>
        public Color overlayColor
        {
            get { return m_OverlayColor; }
            set { m_OverlayColor = value; }
        }

        /// <summary>获取或设置 OverlayGlow 效果参数。</summary>
        public float overlayGlow
        {
            get { return m_OverlayGlow; }
            set { m_OverlayGlow = value; }
        }

        /// <summary>获取或设置 OverlayBlend 效果参数。</summary>
        public float overlayBlend
        {
            get { return m_OverlayBlend; }
            set { m_OverlayBlend = value; }
        }

        /// <summary>获取或设置 OverlayTextureScrollXSpeed 效果参数。</summary>
        public float overlayTextureScrollXSpeed
        {
            get { return m_OverlayTextureScrollXSpeed; }
            set { m_OverlayTextureScrollXSpeed = value; }
        }

        /// <summary>获取或设置 OverlayTextureScrollYSpeed 效果参数。</summary>
        public float overlayTextureScrollYSpeed
        {
            get { return m_OverlayTextureScrollYSpeed; }
            set { m_OverlayTextureScrollYSpeed = value; }
        }

        /// <summary>获取或设置 AlphaCutoff 效果开关。</summary>
        public bool alphaCutoffEnabled
        {
            get { return m_AlphaCutoffEnabled; }
            set { m_AlphaCutoffEnabled = value; }
        }

        /// <summary>获取或设置 AlphaCutoffValue 效果参数。</summary>
        public float alphaCutoffValue
        {
            get { return m_AlphaCutoffValue; }
            set { m_AlphaCutoffValue = value; }
        }

        /// <summary>获取或设置 AlphaRound 效果开关。</summary>
        public bool alphaRoundEnabled
        {
            get { return m_AlphaRoundEnabled; }
            set { m_AlphaRoundEnabled = value; }
        }

        /// <summary>获取或设置 AlphaRoundThreshold 效果参数。</summary>
        public float alphaRoundThreshold
        {
            get { return m_AlphaRoundThreshold; }
            set { m_AlphaRoundThreshold = value; }
        }

        /// <summary>获取或设置 HandDrawn 效果开关。</summary>
        public bool handDrawnEnabled
        {
            get { return m_HandDrawnEnabled; }
            set { m_HandDrawnEnabled = value; }
        }

        /// <summary>获取或设置 HandDrawnAmount 效果参数。</summary>
        public float handDrawnAmount
        {
            get { return m_HandDrawnAmount; }
            set { m_HandDrawnAmount = value; }
        }

        /// <summary>获取或设置 HandDrawnSpeed 效果参数。</summary>
        public float handDrawnSpeed
        {
            get { return m_HandDrawnSpeed; }
            set { m_HandDrawnSpeed = value; }
        }

        /// <summary>获取或设置 GrassMovement 效果开关。</summary>
        public bool grassMovementEnabled
        {
            get { return m_GrassMovementEnabled; }
            set { m_GrassMovementEnabled = value; }
        }

        /// <summary>获取或设置 GrassSpeed 效果参数。</summary>
        public float grassSpeed
        {
            get { return m_GrassSpeed; }
            set { m_GrassSpeed = value; }
        }

        /// <summary>获取或设置 GrassWind 效果参数。</summary>
        public float grassWind
        {
            get { return m_GrassWind; }
            set { m_GrassWind = value; }
        }

        /// <summary>获取或设置 GrassRadialBend 效果参数。</summary>
        public float grassRadialBend
        {
            get { return m_GrassRadialBend; }
            set { m_GrassRadialBend = value; }
        }

        /// <summary>获取或设置 GrassManualToggle 效果参数。</summary>
        public float grassManualToggle
        {
            get { return m_GrassManualToggle; }
            set { m_GrassManualToggle = value; }
        }

        /// <summary>获取或设置 GrassManualAnim 效果参数。</summary>
        public float grassManualAnim
        {
            get { return m_GrassManualAnim; }
            set { m_GrassManualAnim = value; }
        }

        /// <summary>获取或设置 Wave 效果开关。</summary>
        public bool waveEnabled
        {
            get { return m_WaveEnabled; }
            set { m_WaveEnabled = value; }
        }

        /// <summary>获取或设置 WaveAmount 效果参数。</summary>
        public float waveAmount
        {
            get { return m_WaveAmount; }
            set { m_WaveAmount = value; }
        }

        /// <summary>获取或设置 WaveSpeed 效果参数。</summary>
        public float waveSpeed
        {
            get { return m_WaveSpeed; }
            set { m_WaveSpeed = value; }
        }

        /// <summary>获取或设置 WaveStrength 效果参数。</summary>
        public float waveStrength
        {
            get { return m_WaveStrength; }
            set { m_WaveStrength = value; }
        }

        /// <summary>获取或设置 WaveX 效果参数。</summary>
        public float waveX
        {
            get { return m_WaveX; }
            set { m_WaveX = value; }
        }

        /// <summary>获取或设置 WaveY 效果参数。</summary>
        public float waveY
        {
            get { return m_WaveY; }
            set { m_WaveY = value; }
        }

        /// <summary>获取或设置 RoundWave 效果开关。</summary>
        public bool roundWaveEnabled
        {
            get { return m_RoundWaveEnabled; }
            set { m_RoundWaveEnabled = value; }
        }

        /// <summary>获取或设置 RoundWaveStrength 效果参数。</summary>
        public float roundWaveStrength
        {
            get { return m_RoundWaveStrength; }
            set { m_RoundWaveStrength = value; }
        }

        /// <summary>获取或设置 RoundWaveSpeed 效果参数。</summary>
        public float roundWaveSpeed
        {
            get { return m_RoundWaveSpeed; }
            set { m_RoundWaveSpeed = value; }
        }

        /// <summary>获取或设置 RectSize 效果开关。</summary>
        public bool rectSizeEnabled
        {
            get { return m_RectSizeEnabled; }
            set { m_RectSizeEnabled = value; }
        }

        /// <summary>获取或设置 RectSize 效果参数。</summary>
        public float rectSize
        {
            get { return m_RectSize; }
            set { m_RectSize = value; }
        }

        /// <summary>获取或设置 Offset 效果开关。</summary>
        public bool offsetEnabled
        {
            get { return m_OffsetEnabled; }
            set { m_OffsetEnabled = value; }
        }

        /// <summary>获取或设置 OffsetUvX 效果参数。</summary>
        public float offsetUvX
        {
            get { return m_OffsetUvX; }
            set { m_OffsetUvX = value; }
        }

        /// <summary>获取或设置 OffsetUvY 效果参数。</summary>
        public float offsetUvY
        {
            get { return m_OffsetUvY; }
            set { m_OffsetUvY = value; }
        }

        /// <summary>获取或设置 Clipping 效果开关。</summary>
        public bool clippingEnabled
        {
            get { return m_ClippingEnabled; }
            set { m_ClippingEnabled = value; }
        }

        /// <summary>获取或设置 ClipUvLeft 效果参数。</summary>
        public float clipUvLeft
        {
            get { return m_ClipUvLeft; }
            set { m_ClipUvLeft = value; }
        }

        /// <summary>获取或设置 ClipUvRight 效果参数。</summary>
        public float clipUvRight
        {
            get { return m_ClipUvRight; }
            set { m_ClipUvRight = value; }
        }

        /// <summary>获取或设置 ClipUvUp 效果参数。</summary>
        public float clipUvUp
        {
            get { return m_ClipUvUp; }
            set { m_ClipUvUp = value; }
        }

        /// <summary>获取或设置 ClipUvDown 效果参数。</summary>
        public float clipUvDown
        {
            get { return m_ClipUvDown; }
            set { m_ClipUvDown = value; }
        }

        /// <summary>获取或设置 RadialClipping 效果开关。</summary>
        public bool radialClippingEnabled
        {
            get { return m_RadialClippingEnabled; }
            set { m_RadialClippingEnabled = value; }
        }

        /// <summary>获取或设置 RadialStartAngle 效果参数。</summary>
        public float radialStartAngle
        {
            get { return m_RadialStartAngle; }
            set { m_RadialStartAngle = value; }
        }

        /// <summary>获取或设置 RadialClip 效果参数。</summary>
        public float radialClip
        {
            get { return m_RadialClip; }
            set { m_RadialClip = value; }
        }

        /// <summary>获取或设置 RadialClip2 效果参数。</summary>
        public float radialClip2
        {
            get { return m_RadialClip2; }
            set { m_RadialClip2 = value; }
        }

        /// <summary>获取或设置 TextureScroll 效果开关。</summary>
        public bool textureScrollEnabled
        {
            get { return m_TextureScrollEnabled; }
            set { m_TextureScrollEnabled = value; }
        }

        /// <summary>获取或设置 TextureScrollXSpeed 效果参数。</summary>
        public float textureScrollXSpeed
        {
            get { return m_TextureScrollXSpeed; }
            set { m_TextureScrollXSpeed = value; }
        }

        /// <summary>获取或设置 TextureScrollYSpeed 效果参数。</summary>
        public float textureScrollYSpeed
        {
            get { return m_TextureScrollYSpeed; }
            set { m_TextureScrollYSpeed = value; }
        }

        /// <summary>获取或设置 Zoom 效果开关。</summary>
        public bool zoomEnabled
        {
            get { return m_ZoomEnabled; }
            set { m_ZoomEnabled = value; }
        }

        /// <summary>获取或设置 ZoomUvAmount 效果参数。</summary>
        public float zoomUvAmount
        {
            get { return m_ZoomUvAmount; }
            set { m_ZoomUvAmount = value; }
        }

        /// <summary>获取或设置 Distortion 效果开关。</summary>
        public bool distortionEnabled
        {
            get { return m_DistortionEnabled; }
            set { m_DistortionEnabled = value; }
        }

        /// <summary>获取或设置 DistortTex 效果参数。</summary>
        public Texture distortTex
        {
            get { return m_DistortTex; }
            set { m_DistortTex = value; }
        }

        /// <summary>获取或设置 DistortAmount 效果参数。</summary>
        public float distortAmount
        {
            get { return m_DistortAmount; }
            set { m_DistortAmount = value; }
        }

        /// <summary>获取或设置 DistortTexXSpeed 效果参数。</summary>
        public float distortTexXSpeed
        {
            get { return m_DistortTexXSpeed; }
            set { m_DistortTexXSpeed = value; }
        }

        /// <summary>获取或设置 DistortTexYSpeed 效果参数。</summary>
        public float distortTexYSpeed
        {
            get { return m_DistortTexYSpeed; }
            set { m_DistortTexYSpeed = value; }
        }

        /// <summary>获取或设置 WarpDistortion 效果开关。</summary>
        public bool warpDistortionEnabled
        {
            get { return m_WarpDistortionEnabled; }
            set { m_WarpDistortionEnabled = value; }
        }

        /// <summary>获取或设置 WarpStrength 效果参数。</summary>
        public float warpStrength
        {
            get { return m_WarpStrength; }
            set { m_WarpStrength = value; }
        }

        /// <summary>获取或设置 WarpSpeed 效果参数。</summary>
        public float warpSpeed
        {
            get { return m_WarpSpeed; }
            set { m_WarpSpeed = value; }
        }

        /// <summary>获取或设置 WarpScale 效果参数。</summary>
        public float warpScale
        {
            get { return m_WarpScale; }
            set { m_WarpScale = value; }
        }

        /// <summary>获取或设置 Twist 效果开关。</summary>
        public bool twistEnabled
        {
            get { return m_TwistEnabled; }
            set { m_TwistEnabled = value; }
        }

        /// <summary>获取或设置 TwistUvAmount 效果参数。</summary>
        public float twistUvAmount
        {
            get { return m_TwistUvAmount; }
            set { m_TwistUvAmount = value; }
        }

        /// <summary>获取或设置 TwistUvPosX 效果参数。</summary>
        public float twistUvPosX
        {
            get { return m_TwistUvPosX; }
            set { m_TwistUvPosX = value; }
        }

        /// <summary>获取或设置 TwistUvPosY 效果参数。</summary>
        public float twistUvPosY
        {
            get { return m_TwistUvPosY; }
            set { m_TwistUvPosY = value; }
        }

        /// <summary>获取或设置 TwistUvRadius 效果参数。</summary>
        public float twistUvRadius
        {
            get { return m_TwistUvRadius; }
            set { m_TwistUvRadius = value; }
        }

        /// <summary>获取或设置 Rotate 效果开关。</summary>
        public bool rotateEnabled
        {
            get { return m_RotateEnabled; }
            set { m_RotateEnabled = value; }
        }

        /// <summary>获取或设置 RotateUvAmount 效果参数。</summary>
        public float rotateUvAmount
        {
            get { return m_RotateUvAmount; }
            set { m_RotateUvAmount = value; }
        }

        /// <summary>获取或设置 PolarCoordinates 效果开关。</summary>
        public bool polarCoordinatesEnabled
        {
            get { return m_PolarCoordinatesEnabled; }
            set { m_PolarCoordinatesEnabled = value; }
        }

        /// <summary>获取或设置 FishEye 效果开关。</summary>
        public bool fishEyeEnabled
        {
            get { return m_FishEyeEnabled; }
            set { m_FishEyeEnabled = value; }
        }

        /// <summary>获取或设置 FishEyeUvAmount 效果参数。</summary>
        public float fishEyeUvAmount
        {
            get { return m_FishEyeUvAmount; }
            set { m_FishEyeUvAmount = value; }
        }

        /// <summary>获取或设置 Pinch 效果开关。</summary>
        public bool pinchEnabled
        {
            get { return m_PinchEnabled; }
            set { m_PinchEnabled = value; }
        }

        /// <summary>获取或设置 PinchUvAmount 效果参数。</summary>
        public float pinchUvAmount
        {
            get { return m_PinchUvAmount; }
            set { m_PinchUvAmount = value; }
        }

        /// <summary>获取或设置 Shake 效果开关。</summary>
        public bool shakeEnabled
        {
            get { return m_ShakeEnabled; }
            set { m_ShakeEnabled = value; }
        }

        /// <summary>获取或设置 ShakeUvSpeed 效果参数。</summary>
        public float shakeUvSpeed
        {
            get { return m_ShakeUvSpeed; }
            set { m_ShakeUvSpeed = value; }
        }

        /// <summary>获取或设置 ShakeUvX 效果参数。</summary>
        public float shakeUvX
        {
            get { return m_ShakeUvX; }
            set { m_ShakeUvX = value; }
        }

        /// <summary>获取或设置 ShakeUvY 效果参数。</summary>
        public float shakeUvY
        {
            get { return m_ShakeUvY; }
            set { m_ShakeUvY = value; }
        }
    }
}
