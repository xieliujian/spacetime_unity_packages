using UnityEngine;
using UnityEngine.Sprites;

namespace ST.Core.UI
{
    /// <summary>
    /// 将 UIImageEffect 已启用的效果开关和参数写入动态材质。
    /// </summary>
    public partial class UIImageEffect
    {
        /// <summary>把当前 UGUI Sprite 的图集 UV 范围写入动态材质。</summary>
        void OverrideCom()
        {
            bool isImageMissing = m_Image == null;
            if (isImageMissing)
            {
                return;
            }

            Sprite sprite = m_Image.sprite;
            bool isSpriteMissing = sprite == null;
            if (isSpriteMissing)
            {
                return;
            }

            Texture texture = sprite.texture;
            bool isTextureMissing = texture == null;
            if (isTextureMissing)
            {
                return;
            }

            bool isMaterialMissing = m_EffectMaterial == null;
            if (isMaterialMissing)
            {
                return;
            }

            Vector4 outerUv = DataUtility.GetOuterUV(sprite);
            float minX = outerUv.x;
            float minY = outerUv.y;
            float maxX = outerUv.z;
            float maxY = outerUv.w;
            m_EffectMaterial.SetFloat(s_ComMinXUVPropertyId, minX);
            m_EffectMaterial.SetFloat(s_ComMinYUVPropertyId, minY);
            m_EffectMaterial.SetFloat(s_ComMaxXUVPropertyId, maxX);
            m_EffectMaterial.SetFloat(s_ComMaxYUVPropertyId, maxY);
        }

        /// <summary>把 Glow 效果的关键字与参数写入动态材质。</summary>
        void OverrideGlow()
        {
            bool canApplyEffect = m_GlowEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(GLOW_ON))
            {
                m_EffectMaterial.EnableKeyword(GLOW_ON);
            }

            bool hasGlowTexture = m_GlowTex != null;
            SetOptionalKeyword(m_EffectMaterial, GLOWTEX_ON, hasGlowTexture);
            if (hasGlowTexture)
            {
                m_EffectMaterial.SetTexture(s_GlowTexPropertyId, m_GlowTex);
            }
            m_EffectMaterial.SetColor(s_GlowColorPropertyId, m_GlowColor);
            m_EffectMaterial.SetFloat(s_GlowPropertyId, m_Glow);
            m_EffectMaterial.SetFloat(s_GlowGlobalPropertyId, m_GlowGlobal);
        }

        /// <summary>把 Fade 效果的关键字与参数写入动态材质。</summary>
        void OverrideFade()
        {
            bool canApplyEffect = m_FadeEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(FADE_ON))
            {
                m_EffectMaterial.EnableKeyword(FADE_ON);
            }

            bool hasFadeTex = m_FadeTex != null;
            if (hasFadeTex)
            {
                m_EffectMaterial.SetTexture(s_FadeTexPropertyId, m_FadeTex);
            }
            m_EffectMaterial.SetFloat(s_FadeAmountPropertyId, m_FadeAmount);
            m_EffectMaterial.SetFloat(s_FadeBurnWidthPropertyId, m_FadeBurnWidth);
            m_EffectMaterial.SetFloat(s_FadeBurnTransitionPropertyId, m_FadeBurnTransition);
            m_EffectMaterial.SetColor(s_FadeBurnColorPropertyId, m_FadeBurnColor);
            bool hasFadeBurnTex = m_FadeBurnTex != null;
            if (hasFadeBurnTex)
            {
                m_EffectMaterial.SetTexture(s_FadeBurnTexPropertyId, m_FadeBurnTex);
            }
            m_EffectMaterial.SetFloat(s_FadeBurnGlowPropertyId, m_FadeBurnGlow);
        }

        /// <summary>把 Outline 效果的关键字与参数写入动态材质。</summary>
        void OverrideOutline()
        {
            bool canApplyEffect = m_OutlineEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(OUTBASE_ON))
            {
                m_EffectMaterial.EnableKeyword(OUTBASE_ON);
            }

            m_EffectMaterial.SetColor(s_OutlineColorPropertyId, m_OutlineColor);
            m_EffectMaterial.SetFloat(s_OutlineAlphaPropertyId, m_OutlineAlpha);
            m_EffectMaterial.SetFloat(s_OutlineGlowPropertyId, m_OutlineGlow);
            m_EffectMaterial.SetFloat(s_OutlineWidthPropertyId, m_OutlineWidth);
        }

        /// <summary>把 AlphaOutline 效果的关键字与参数写入动态材质。</summary>
        void OverrideAlphaOutline()
        {
            bool canApplyEffect = m_AlphaOutlineEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(ALPHAOUTLINE_ON))
            {
                m_EffectMaterial.EnableKeyword(ALPHAOUTLINE_ON);
            }

            m_EffectMaterial.SetColor(s_AlphaOutlineColorPropertyId, m_AlphaOutlineColor);
            m_EffectMaterial.SetFloat(s_AlphaOutlineGlowPropertyId, m_AlphaOutlineGlow);
            m_EffectMaterial.SetFloat(s_AlphaOutlinePowerPropertyId, m_AlphaOutlinePower);
            m_EffectMaterial.SetFloat(s_AlphaOutlineMinAlphaPropertyId, m_AlphaOutlineMinAlpha);
            m_EffectMaterial.SetFloat(s_AlphaOutlineBlendPropertyId, m_AlphaOutlineBlend);
        }

        /// <summary>把 InnerOutline 效果的关键字与参数写入动态材质。</summary>
        void OverrideInnerOutline()
        {
            bool canApplyEffect = m_InnerOutlineEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(INNEROUTLINE_ON))
            {
                m_EffectMaterial.EnableKeyword(INNEROUTLINE_ON);
            }

            bool rendersOnlyInnerOutline = Mathf.Approximately(m_OnlyInnerOutline, 1f);
            SetOptionalKeyword(m_EffectMaterial, ONLYINNEROUTLINE_ON, rendersOnlyInnerOutline);
            m_EffectMaterial.SetColor(s_InnerOutlineColorPropertyId, m_InnerOutlineColor);
            m_EffectMaterial.SetFloat(s_InnerOutlineThicknessPropertyId, m_InnerOutlineThickness);
            m_EffectMaterial.SetFloat(s_InnerOutlineAlphaPropertyId, m_InnerOutlineAlpha);
            m_EffectMaterial.SetFloat(s_InnerOutlineGlowPropertyId, m_InnerOutlineGlow);
            m_EffectMaterial.SetFloat(s_OnlyInnerOutlinePropertyId, m_OnlyInnerOutline);
        }

        /// <summary>把 GradientRadialGradient 效果的关键字与参数写入动态材质。</summary>
        void OverrideGradientRadialGradient()
        {
            bool canApplyEffect = m_GradientRadialGradientEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(GRADIENT_ON))
            {
                m_EffectMaterial.EnableKeyword(GRADIENT_ON);
            }

            bool usesRadialGradient = Mathf.Approximately(m_GradIsRadial, 1f);
            SetOptionalKeyword(m_EffectMaterial, RADIALGRADIENT_ON, usesRadialGradient);
            m_EffectMaterial.SetFloat(s_GradIsRadialPropertyId, m_GradIsRadial);
            m_EffectMaterial.SetFloat(s_GradBlendPropertyId, m_GradBlend);
            m_EffectMaterial.SetColor(s_GradTopLeftColPropertyId, m_GradTopLeftCol);
            m_EffectMaterial.SetColor(s_GradTopRightColPropertyId, m_GradTopRightCol);
            m_EffectMaterial.SetColor(s_GradBotLeftColPropertyId, m_GradBotLeftCol);
            m_EffectMaterial.SetColor(s_GradBotRightColPropertyId, m_GradBotRightCol);
            m_EffectMaterial.SetFloat(s_GradBoostXPropertyId, m_GradBoostX);
            m_EffectMaterial.SetFloat(s_GradBoostYPropertyId, m_GradBoostY);
        }

        /// <summary>把 ColorSwap 效果的关键字与参数写入动态材质。</summary>
        void OverrideColorSwap()
        {
            bool canApplyEffect = m_ColorSwapEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(COLORSWAP_ON))
            {
                m_EffectMaterial.EnableKeyword(COLORSWAP_ON);
            }

            bool hasColorSwapTex = m_ColorSwapTex != null;
            if (hasColorSwapTex)
            {
                m_EffectMaterial.SetTexture(s_ColorSwapTexPropertyId, m_ColorSwapTex);
            }
            m_EffectMaterial.SetColor(s_ColorSwapRedPropertyId, m_ColorSwapRed);
            m_EffectMaterial.SetFloat(s_ColorSwapRedLuminosityPropertyId, m_ColorSwapRedLuminosity);
            m_EffectMaterial.SetColor(s_ColorSwapGreenPropertyId, m_ColorSwapGreen);
            m_EffectMaterial.SetFloat(s_ColorSwapGreenLuminosityPropertyId, m_ColorSwapGreenLuminosity);
            m_EffectMaterial.SetColor(s_ColorSwapBluePropertyId, m_ColorSwapBlue);
            m_EffectMaterial.SetFloat(s_ColorSwapBlueLuminosityPropertyId, m_ColorSwapBlueLuminosity);
            m_EffectMaterial.SetFloat(s_ColorSwapBlendPropertyId, m_ColorSwapBlend);
        }

        /// <summary>把 HueShift 效果的关键字与参数写入动态材质。</summary>
        void OverrideHueShift()
        {
            bool canApplyEffect = m_HueShiftEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(HSV_ON))
            {
                m_EffectMaterial.EnableKeyword(HSV_ON);
            }

            m_EffectMaterial.SetFloat(s_HsvShiftPropertyId, m_HsvShift);
            m_EffectMaterial.SetFloat(s_HsvSaturationPropertyId, m_HsvSaturation);
            m_EffectMaterial.SetFloat(s_HsvBrightPropertyId, m_HsvBright);
        }

        /// <summary>把 Change1Color 效果的关键字与参数写入动态材质。</summary>
        void OverrideChange1Color()
        {
            bool canApplyEffect = m_Change1ColorEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(CHANGECOLOR_ON))
            {
                m_EffectMaterial.EnableKeyword(CHANGECOLOR_ON);
            }

            m_EffectMaterial.SetFloat(s_ColorChangeTolerancePropertyId, m_ColorChangeTolerance);
            m_EffectMaterial.SetColor(s_ColorChangeTargetPropertyId, m_ColorChangeTarget);
            m_EffectMaterial.SetColor(s_ColorChangeNewColPropertyId, m_ColorChangeNewCol);
            m_EffectMaterial.SetFloat(s_ColorChangeLuminosityPropertyId, m_ColorChangeLuminosity);
        }

        /// <summary>把 ColorRamp 效果的关键字与参数写入动态材质。</summary>
        void OverrideColorRamp()
        {
            bool canApplyEffect = m_ColorRampEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(COLORRAMP_ON))
            {
                m_EffectMaterial.EnableKeyword(COLORRAMP_ON);
            }

            bool hasColorRampTex = m_ColorRampTex != null;
            if (hasColorRampTex)
            {
                m_EffectMaterial.SetTexture(s_ColorRampTexPropertyId, m_ColorRampTex);
            }
            bool colorRampAffectsOutline = Mathf.Approximately(m_ColorRampOutline, 1f);
            SetOptionalKeyword(m_EffectMaterial, COLORRAMPOUTLINE_ON, colorRampAffectsOutline);
            m_EffectMaterial.SetFloat(s_ColorRampLuminosityPropertyId, m_ColorRampLuminosity);
            m_EffectMaterial.SetFloat(s_ColorRampOutlinePropertyId, m_ColorRampOutline);
            m_EffectMaterial.SetFloat(s_ColorRampBlendPropertyId, m_ColorRampBlend);
        }

        /// <summary>把 HitEffect 效果的关键字与参数写入动态材质。</summary>
        void OverrideHitEffect()
        {
            bool canApplyEffect = m_HitEffectEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(HITEFFECT_ON))
            {
                m_EffectMaterial.EnableKeyword(HITEFFECT_ON);
            }

            m_EffectMaterial.SetColor(s_HitEffectColorPropertyId, m_HitEffectColor);
            m_EffectMaterial.SetFloat(s_HitEffectGlowPropertyId, m_HitEffectGlow);
            m_EffectMaterial.SetFloat(s_HitEffectBlendPropertyId, m_HitEffectBlend);
        }

        /// <summary>把 Negative 效果的关键字与参数写入动态材质。</summary>
        void OverrideNegative()
        {
            bool canApplyEffect = m_NegativeEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(NEGATIVE_ON))
            {
                m_EffectMaterial.EnableKeyword(NEGATIVE_ON);
            }

            m_EffectMaterial.SetFloat(s_NegativeAmountPropertyId, m_NegativeAmount);
        }

        /// <summary>把 Pixelate 效果的关键字与参数写入动态材质。</summary>
        void OverridePixelate()
        {
            bool canApplyEffect = m_PixelateEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(PIXELATE_ON))
            {
                m_EffectMaterial.EnableKeyword(PIXELATE_ON);
            }

            m_EffectMaterial.SetFloat(s_PixelateSizePropertyId, m_PixelateSize);
        }

        /// <summary>把 GreyScale 效果的关键字与参数写入动态材质。</summary>
        void OverrideGreyScale()
        {
            bool canApplyEffect = m_GreyScaleEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(GREYSCALE_ON))
            {
                m_EffectMaterial.EnableKeyword(GREYSCALE_ON);
            }

            bool greyscaleAffectsOutline = Mathf.Approximately(m_GreyscaleOutline, 1f);
            SetOptionalKeyword(m_EffectMaterial, GREYSCALEOUTLINE_ON, greyscaleAffectsOutline);
            m_EffectMaterial.SetFloat(s_GreyscaleLuminosityPropertyId, m_GreyscaleLuminosity);
            m_EffectMaterial.SetColor(s_GreyscaleTintColorPropertyId, m_GreyscaleTintColor);
            m_EffectMaterial.SetFloat(s_GreyscaleOutlinePropertyId, m_GreyscaleOutline);
            m_EffectMaterial.SetFloat(s_GreyscaleBlendPropertyId, m_GreyscaleBlend);
        }

        /// <summary>把 Posterize 效果的关键字与参数写入动态材质。</summary>
        void OverridePosterize()
        {
            bool canApplyEffect = m_PosterizeEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(POSTERIZE_ON))
            {
                m_EffectMaterial.EnableKeyword(POSTERIZE_ON);
            }

            bool posterizeAffectsOutline = Mathf.Approximately(m_PosterizeOutline, 1f);
            SetOptionalKeyword(m_EffectMaterial, POSTERIZEOUTLINE_ON, posterizeAffectsOutline);
            m_EffectMaterial.SetFloat(s_PosterizeNumColorsPropertyId, m_PosterizeNumColors);
            m_EffectMaterial.SetFloat(s_PosterizeGammaPropertyId, m_PosterizeGamma);
            m_EffectMaterial.SetFloat(s_PosterizeOutlinePropertyId, m_PosterizeOutline);
        }

        /// <summary>把 Blur 效果的关键字与参数写入动态材质。</summary>
        void OverrideBlur()
        {
            bool canApplyEffect = m_BlurEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(BLUR_ON))
            {
                m_EffectMaterial.EnableKeyword(BLUR_ON);
            }

            bool usesHighDefinitionBlur = Mathf.Approximately(m_BlurHD, 1f);
            SetOptionalKeyword(m_EffectMaterial, BLURISHD_ON, usesHighDefinitionBlur);
            m_EffectMaterial.SetFloat(s_BlurIntensityPropertyId, m_BlurIntensity);
            m_EffectMaterial.SetFloat(s_BlurHDPropertyId, m_BlurHD);
        }

        /// <summary>把 MotionBlur 效果的关键字与参数写入动态材质。</summary>
        void OverrideMotionBlur()
        {
            bool canApplyEffect = m_MotionBlurEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(MOTIONBLUR_ON))
            {
                m_EffectMaterial.EnableKeyword(MOTIONBLUR_ON);
            }

            m_EffectMaterial.SetFloat(s_MotionBlurAnglePropertyId, m_MotionBlurAngle);
            m_EffectMaterial.SetFloat(s_MotionBlurDistPropertyId, m_MotionBlurDist);
        }

        /// <summary>把 Ghost 效果的关键字与参数写入动态材质。</summary>
        void OverrideGhost()
        {
            bool canApplyEffect = m_GhostEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(GHOST_ON))
            {
                m_EffectMaterial.EnableKeyword(GHOST_ON);
            }

            m_EffectMaterial.SetFloat(s_GhostColorBoostPropertyId, m_GhostColorBoost);
            m_EffectMaterial.SetFloat(s_GhostTransparencyPropertyId, m_GhostTransparency);
            m_EffectMaterial.SetFloat(s_GhostBlendPropertyId, m_GhostBlend);
        }

        /// <summary>把 Hologram 效果的关键字与参数写入动态材质。</summary>
        void OverrideHologram()
        {
            bool canApplyEffect = m_HologramEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(HOLOGRAM_ON))
            {
                m_EffectMaterial.EnableKeyword(HOLOGRAM_ON);
            }

            m_EffectMaterial.SetFloat(s_HologramStripesAmountPropertyId, m_HologramStripesAmount);
            m_EffectMaterial.SetFloat(s_HologramUnmodAmountPropertyId, m_HologramUnmodAmount);
            m_EffectMaterial.SetFloat(s_HologramStripesSpeedPropertyId, m_HologramStripesSpeed);
            m_EffectMaterial.SetFloat(s_HologramMinAlphaPropertyId, m_HologramMinAlpha);
            m_EffectMaterial.SetFloat(s_HologramMaxAlphaPropertyId, m_HologramMaxAlpha);
            m_EffectMaterial.SetColor(s_HologramStripeColorPropertyId, m_HologramStripeColor);
            m_EffectMaterial.SetFloat(s_HologramBlendPropertyId, m_HologramBlend);
        }

        /// <summary>把 ChromaticAberration 效果的关键字与参数写入动态材质。</summary>
        void OverrideChromaticAberration()
        {
            bool canApplyEffect = m_ChromaticAberrationEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(CHROMABERR_ON))
            {
                m_EffectMaterial.EnableKeyword(CHROMABERR_ON);
            }

            m_EffectMaterial.SetFloat(s_ChromAberrAmountPropertyId, m_ChromAberrAmount);
            m_EffectMaterial.SetFloat(s_ChromAberrAlphaPropertyId, m_ChromAberrAlpha);
        }

        /// <summary>把 Glitch 效果的关键字与参数写入动态材质。</summary>
        void OverrideGlitch()
        {
            bool canApplyEffect = m_GlitchEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(GLITCH_ON))
            {
                m_EffectMaterial.EnableKeyword(GLITCH_ON);
            }

            m_EffectMaterial.SetFloat(s_GlitchAmountPropertyId, m_GlitchAmount);
            m_EffectMaterial.SetFloat(s_GlitchSizePropertyId, m_GlitchSize);
        }

        /// <summary>把 Flicker 效果的关键字与参数写入动态材质。</summary>
        void OverrideFlicker()
        {
            bool canApplyEffect = m_FlickerEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(FLICKER_ON))
            {
                m_EffectMaterial.EnableKeyword(FLICKER_ON);
            }

            m_EffectMaterial.SetFloat(s_FlickerPercentPropertyId, m_FlickerPercent);
            m_EffectMaterial.SetFloat(s_FlickerFreqPropertyId, m_FlickerFreq);
            m_EffectMaterial.SetFloat(s_FlickerAlphaPropertyId, m_FlickerAlpha);
        }

        /// <summary>把 Shadow 效果的关键字与参数写入动态材质。</summary>
        void OverrideShadow()
        {
            bool canApplyEffect = m_ShadowEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(SHADOW_ON))
            {
                m_EffectMaterial.EnableKeyword(SHADOW_ON);
            }

            m_EffectMaterial.SetFloat(s_ShadowXPropertyId, m_ShadowX);
            m_EffectMaterial.SetFloat(s_ShadowYPropertyId, m_ShadowY);
            m_EffectMaterial.SetFloat(s_ShadowAlphaPropertyId, m_ShadowAlpha);
            m_EffectMaterial.SetColor(s_ShadowColorPropertyId, m_ShadowColor);
        }

        /// <summary>把 Shine 效果的关键字与参数写入动态材质。</summary>
        void OverrideShine()
        {
            bool canApplyEffect = m_ShineEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(SHINE_ON))
            {
                m_EffectMaterial.EnableKeyword(SHINE_ON);
            }

            m_EffectMaterial.SetColor(s_ShineColorPropertyId, m_ShineColor);
            m_EffectMaterial.SetFloat(s_ShineLocationPropertyId, m_ShineLocation);
            m_EffectMaterial.SetFloat(s_ShineRotatePropertyId, m_ShineRotate);
            m_EffectMaterial.SetFloat(s_ShineWidthPropertyId, m_ShineWidth);
            m_EffectMaterial.SetFloat(s_ShineGlowPropertyId, m_ShineGlow);
            bool hasShineMask = m_ShineMask != null;
            if (hasShineMask)
            {
                m_EffectMaterial.SetTexture(s_ShineMaskPropertyId, m_ShineMask);
            }
        }

        /// <summary>把 ContrastBrightness 效果的关键字与参数写入动态材质。</summary>
        void OverrideContrastBrightness()
        {
            bool canApplyEffect = m_ContrastBrightnessEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(CONTRAST_ON))
            {
                m_EffectMaterial.EnableKeyword(CONTRAST_ON);
            }

            m_EffectMaterial.SetFloat(s_ContrastPropertyId, m_Contrast);
            m_EffectMaterial.SetFloat(s_BrightnessPropertyId, m_Brightness);
        }

        /// <summary>把 OverlayTexture 效果的关键字与参数写入动态材质。</summary>
        void OverrideOverlayTexture()
        {
            bool canApplyEffect = m_OverlayTextureEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(OVERLAY_ON))
            {
                m_EffectMaterial.EnableKeyword(OVERLAY_ON);
            }

            bool hasOverlayTex = m_OverlayTex != null;
            if (hasOverlayTex)
            {
                m_EffectMaterial.SetTexture(s_OverlayTexPropertyId, m_OverlayTex);
            }
            m_EffectMaterial.SetColor(s_OverlayColorPropertyId, m_OverlayColor);
            m_EffectMaterial.SetFloat(s_OverlayGlowPropertyId, m_OverlayGlow);
            m_EffectMaterial.SetFloat(s_OverlayBlendPropertyId, m_OverlayBlend);
            m_EffectMaterial.SetFloat(s_OverlayTextureScrollXSpeedPropertyId, m_OverlayTextureScrollXSpeed);
            m_EffectMaterial.SetFloat(s_OverlayTextureScrollYSpeedPropertyId, m_OverlayTextureScrollYSpeed);
        }

        /// <summary>把 AlphaCutoff 效果的关键字与参数写入动态材质。</summary>
        void OverrideAlphaCutoff()
        {
            bool canApplyEffect = m_AlphaCutoffEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(ALPHACUTOFF_ON))
            {
                m_EffectMaterial.EnableKeyword(ALPHACUTOFF_ON);
            }

            m_EffectMaterial.SetFloat(s_AlphaCutoffValuePropertyId, m_AlphaCutoffValue);
        }

        /// <summary>把 AlphaRound 效果的关键字与参数写入动态材质。</summary>
        void OverrideAlphaRound()
        {
            bool canApplyEffect = m_AlphaRoundEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(ALPHAROUND_ON))
            {
                m_EffectMaterial.EnableKeyword(ALPHAROUND_ON);
            }

            m_EffectMaterial.SetFloat(s_AlphaRoundThresholdPropertyId, m_AlphaRoundThreshold);
        }

        /// <summary>把 HandDrawn 效果的关键字与参数写入动态材质。</summary>
        void OverrideHandDrawn()
        {
            bool canApplyEffect = m_HandDrawnEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(DOODLE_ON))
            {
                m_EffectMaterial.EnableKeyword(DOODLE_ON);
            }

            m_EffectMaterial.SetFloat(s_HandDrawnAmountPropertyId, m_HandDrawnAmount);
            m_EffectMaterial.SetFloat(s_HandDrawnSpeedPropertyId, m_HandDrawnSpeed);
        }

        /// <summary>把 GrassMovement 效果的关键字与参数写入动态材质。</summary>
        void OverrideGrassMovement()
        {
            bool canApplyEffect = m_GrassMovementEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(WIND_ON))
            {
                m_EffectMaterial.EnableKeyword(WIND_ON);
            }

            bool usesManualWind = Mathf.Approximately(m_GrassManualToggle, 1f);
            SetOptionalKeyword(m_EffectMaterial, MANUALWIND_ON, usesManualWind);
            m_EffectMaterial.SetFloat(s_GrassSpeedPropertyId, m_GrassSpeed);
            m_EffectMaterial.SetFloat(s_GrassWindPropertyId, m_GrassWind);
            m_EffectMaterial.SetFloat(s_GrassRadialBendPropertyId, m_GrassRadialBend);
            m_EffectMaterial.SetFloat(s_GrassManualTogglePropertyId, m_GrassManualToggle);
            m_EffectMaterial.SetFloat(s_GrassManualAnimPropertyId, m_GrassManualAnim);
        }

        /// <summary>把 Wave 效果的关键字与参数写入动态材质。</summary>
        void OverrideWave()
        {
            bool canApplyEffect = m_WaveEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(WAVEUV_ON))
            {
                m_EffectMaterial.EnableKeyword(WAVEUV_ON);
            }

            m_EffectMaterial.SetFloat(s_WaveAmountPropertyId, m_WaveAmount);
            m_EffectMaterial.SetFloat(s_WaveSpeedPropertyId, m_WaveSpeed);
            m_EffectMaterial.SetFloat(s_WaveStrengthPropertyId, m_WaveStrength);
            m_EffectMaterial.SetFloat(s_WaveXPropertyId, m_WaveX);
            m_EffectMaterial.SetFloat(s_WaveYPropertyId, m_WaveY);
        }

        /// <summary>把 RoundWave 效果的关键字与参数写入动态材质。</summary>
        void OverrideRoundWave()
        {
            bool canApplyEffect = m_RoundWaveEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(ROUNDWAVEUV_ON))
            {
                m_EffectMaterial.EnableKeyword(ROUNDWAVEUV_ON);
            }

            m_EffectMaterial.SetFloat(s_RoundWaveStrengthPropertyId, m_RoundWaveStrength);
            m_EffectMaterial.SetFloat(s_RoundWaveSpeedPropertyId, m_RoundWaveSpeed);
        }

        /// <summary>把 RectSize 效果的关键字与参数写入动态材质。</summary>
        void OverrideRectSize()
        {
            bool canApplyEffect = m_RectSizeEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(RECTSIZE_ON))
            {
                m_EffectMaterial.EnableKeyword(RECTSIZE_ON);
            }

            m_EffectMaterial.SetFloat(s_RectSizePropertyId, m_RectSize);
        }

        /// <summary>把 Offset 效果的关键字与参数写入动态材质。</summary>
        void OverrideOffset()
        {
            bool canApplyEffect = m_OffsetEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(OFFSETUV_ON))
            {
                m_EffectMaterial.EnableKeyword(OFFSETUV_ON);
            }

            m_EffectMaterial.SetFloat(s_OffsetUvXPropertyId, m_OffsetUvX);
            m_EffectMaterial.SetFloat(s_OffsetUvYPropertyId, m_OffsetUvY);
        }

        /// <summary>把 Clipping 效果的关键字与参数写入动态材质。</summary>
        void OverrideClipping()
        {
            bool canApplyEffect = m_ClippingEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(CLIPPING_ON))
            {
                m_EffectMaterial.EnableKeyword(CLIPPING_ON);
            }

            m_EffectMaterial.SetFloat(s_ClipUvLeftPropertyId, m_ClipUvLeft);
            m_EffectMaterial.SetFloat(s_ClipUvRightPropertyId, m_ClipUvRight);
            m_EffectMaterial.SetFloat(s_ClipUvUpPropertyId, m_ClipUvUp);
            m_EffectMaterial.SetFloat(s_ClipUvDownPropertyId, m_ClipUvDown);
        }

        /// <summary>把 RadialClipping 效果的关键字与参数写入动态材质。</summary>
        void OverrideRadialClipping()
        {
            bool canApplyEffect = m_RadialClippingEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(RADIALCLIPPING_ON))
            {
                m_EffectMaterial.EnableKeyword(RADIALCLIPPING_ON);
            }

            m_EffectMaterial.SetFloat(s_RadialStartAnglePropertyId, m_RadialStartAngle);
            m_EffectMaterial.SetFloat(s_RadialClipPropertyId, m_RadialClip);
            m_EffectMaterial.SetFloat(s_RadialClip2PropertyId, m_RadialClip2);
        }

        /// <summary>把 TextureScroll 效果的关键字与参数写入动态材质。</summary>
        void OverrideTextureScroll()
        {
            bool canApplyEffect = m_TextureScrollEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(TEXTURESCROLL_ON))
            {
                m_EffectMaterial.EnableKeyword(TEXTURESCROLL_ON);
            }

            m_EffectMaterial.SetFloat(s_TextureScrollXSpeedPropertyId, m_TextureScrollXSpeed);
            m_EffectMaterial.SetFloat(s_TextureScrollYSpeedPropertyId, m_TextureScrollYSpeed);
        }

        /// <summary>把 Zoom 效果的关键字与参数写入动态材质。</summary>
        void OverrideZoom()
        {
            bool canApplyEffect = m_ZoomEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(ZOOMUV_ON))
            {
                m_EffectMaterial.EnableKeyword(ZOOMUV_ON);
            }

            m_EffectMaterial.SetFloat(s_ZoomUvAmountPropertyId, m_ZoomUvAmount);
        }

        /// <summary>把 Distortion 效果的关键字与参数写入动态材质。</summary>
        void OverrideDistortion()
        {
            bool canApplyEffect = m_DistortionEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(DISTORT_ON))
            {
                m_EffectMaterial.EnableKeyword(DISTORT_ON);
            }

            bool hasDistortTex = m_DistortTex != null;
            if (hasDistortTex)
            {
                m_EffectMaterial.SetTexture(s_DistortTexPropertyId, m_DistortTex);
            }
            m_EffectMaterial.SetFloat(s_DistortAmountPropertyId, m_DistortAmount);
            m_EffectMaterial.SetFloat(s_DistortTexXSpeedPropertyId, m_DistortTexXSpeed);
            m_EffectMaterial.SetFloat(s_DistortTexYSpeedPropertyId, m_DistortTexYSpeed);
        }

        /// <summary>把 WarpDistortion 效果的关键字与参数写入动态材质。</summary>
        void OverrideWarpDistortion()
        {
            bool canApplyEffect = m_WarpDistortionEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(WARP_ON))
            {
                m_EffectMaterial.EnableKeyword(WARP_ON);
            }

            m_EffectMaterial.SetFloat(s_WarpStrengthPropertyId, m_WarpStrength);
            m_EffectMaterial.SetFloat(s_WarpSpeedPropertyId, m_WarpSpeed);
            m_EffectMaterial.SetFloat(s_WarpScalePropertyId, m_WarpScale);
        }

        /// <summary>把 Twist 效果的关键字与参数写入动态材质。</summary>
        void OverrideTwist()
        {
            bool canApplyEffect = m_TwistEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(TWISTUV_ON))
            {
                m_EffectMaterial.EnableKeyword(TWISTUV_ON);
            }

            m_EffectMaterial.SetFloat(s_TwistUvAmountPropertyId, m_TwistUvAmount);
            m_EffectMaterial.SetFloat(s_TwistUvPosXPropertyId, m_TwistUvPosX);
            m_EffectMaterial.SetFloat(s_TwistUvPosYPropertyId, m_TwistUvPosY);
            m_EffectMaterial.SetFloat(s_TwistUvRadiusPropertyId, m_TwistUvRadius);
        }

        /// <summary>把 Rotate 效果的关键字与参数写入动态材质。</summary>
        void OverrideRotate()
        {
            bool canApplyEffect = m_RotateEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(ROTATEUV_ON))
            {
                m_EffectMaterial.EnableKeyword(ROTATEUV_ON);
            }

            m_EffectMaterial.SetFloat(s_RotateUvAmountPropertyId, m_RotateUvAmount);
        }

        /// <summary>把 PolarCoordinates 效果的关键字与参数写入动态材质。</summary>
        void OverridePolarCoordinates()
        {
            bool canApplyEffect = m_PolarCoordinatesEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(POLARUV_ON))
            {
                m_EffectMaterial.EnableKeyword(POLARUV_ON);
            }
        }

        /// <summary>把 FishEye 效果的关键字与参数写入动态材质。</summary>
        void OverrideFishEye()
        {
            bool canApplyEffect = m_FishEyeEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(FISHEYE_ON))
            {
                m_EffectMaterial.EnableKeyword(FISHEYE_ON);
            }

            m_EffectMaterial.SetFloat(s_FishEyeUvAmountPropertyId, m_FishEyeUvAmount);
        }

        /// <summary>把 Pinch 效果的关键字与参数写入动态材质。</summary>
        void OverridePinch()
        {
            bool canApplyEffect = m_PinchEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(PINCH_ON))
            {
                m_EffectMaterial.EnableKeyword(PINCH_ON);
            }

            m_EffectMaterial.SetFloat(s_PinchUvAmountPropertyId, m_PinchUvAmount);
        }

        /// <summary>把 Shake 效果的关键字与参数写入动态材质。</summary>
        void OverrideShake()
        {
            bool canApplyEffect = m_ShakeEnabled && m_EffectMaterial != null;
            if (!canApplyEffect)
            {
                return;
            }

            if (!m_EffectMaterial.IsKeywordEnabled(SHAKEUV_ON))
            {
                m_EffectMaterial.EnableKeyword(SHAKEUV_ON);
            }

            m_EffectMaterial.SetFloat(s_ShakeUvSpeedPropertyId, m_ShakeUvSpeed);
            m_EffectMaterial.SetFloat(s_ShakeUvXPropertyId, m_ShakeUvX);
            m_EffectMaterial.SetFloat(s_ShakeUvYPropertyId, m_ShakeUvY);
        }

        /// <summary>按运行参数同步可选子模式关键字，状态未变化时避免重复开销。</summary>
        /// <param name="material">目标动态材质。</param>
        /// <param name="keyword">需要同步的子模式关键字。</param>
        /// <param name="shouldEnable">true 表示启用，false 表示关闭。</param>
        static void SetOptionalKeyword(Material material, string keyword, bool shouldEnable)
        {
            bool isKeywordEnabled = material.IsKeywordEnabled(keyword);
            bool isStateUnchanged = shouldEnable == isKeywordEnabled;
            if (isStateUnchanged)
            {
                return;
            }

            if (shouldEnable)
            {
                material.EnableKeyword(keyword);
            }
            else
            {
                material.DisableKeyword(keyword);
            }
        }

        /// <summary>关闭全部效果关键字，供材质回收和重新配置使用。</summary>
        internal static void ResetEffectKeywords(Material material)
        {
            bool isMaterialMissing = material == null;
            if (isMaterialMissing)
            {
                return;
            }

            material.DisableKeyword(GLOW_ON);
            material.DisableKeyword(FADE_ON);
            material.DisableKeyword(OUTBASE_ON);
            material.DisableKeyword(ALPHAOUTLINE_ON);
            material.DisableKeyword(INNEROUTLINE_ON);
            material.DisableKeyword(GRADIENT_ON);
            material.DisableKeyword(COLORSWAP_ON);
            material.DisableKeyword(HSV_ON);
            material.DisableKeyword(CHANGECOLOR_ON);
            material.DisableKeyword(COLORRAMP_ON);
            material.DisableKeyword(HITEFFECT_ON);
            material.DisableKeyword(NEGATIVE_ON);
            material.DisableKeyword(PIXELATE_ON);
            material.DisableKeyword(GREYSCALE_ON);
            material.DisableKeyword(POSTERIZE_ON);
            material.DisableKeyword(BLUR_ON);
            material.DisableKeyword(MOTIONBLUR_ON);
            material.DisableKeyword(GHOST_ON);
            material.DisableKeyword(HOLOGRAM_ON);
            material.DisableKeyword(CHROMABERR_ON);
            material.DisableKeyword(GLITCH_ON);
            material.DisableKeyword(FLICKER_ON);
            material.DisableKeyword(SHADOW_ON);
            material.DisableKeyword(SHINE_ON);
            material.DisableKeyword(CONTRAST_ON);
            material.DisableKeyword(OVERLAY_ON);
            material.DisableKeyword(ALPHACUTOFF_ON);
            material.DisableKeyword(ALPHAROUND_ON);
            material.DisableKeyword(DOODLE_ON);
            material.DisableKeyword(WIND_ON);
            material.DisableKeyword(WAVEUV_ON);
            material.DisableKeyword(ROUNDWAVEUV_ON);
            material.DisableKeyword(RECTSIZE_ON);
            material.DisableKeyword(OFFSETUV_ON);
            material.DisableKeyword(CLIPPING_ON);
            material.DisableKeyword(RADIALCLIPPING_ON);
            material.DisableKeyword(TEXTURESCROLL_ON);
            material.DisableKeyword(ZOOMUV_ON);
            material.DisableKeyword(DISTORT_ON);
            material.DisableKeyword(WARP_ON);
            material.DisableKeyword(TWISTUV_ON);
            material.DisableKeyword(ROTATEUV_ON);
            material.DisableKeyword(POLARUV_ON);
            material.DisableKeyword(FISHEYE_ON);
            material.DisableKeyword(PINCH_ON);
            material.DisableKeyword(SHAKEUV_ON);
            material.DisableKeyword(GLOWTEX_ON);
            material.DisableKeyword(ONLYINNEROUTLINE_ON);
            material.DisableKeyword(RADIALGRADIENT_ON);
            material.DisableKeyword(COLORRAMPOUTLINE_ON);
            material.DisableKeyword(GREYSCALEOUTLINE_ON);
            material.DisableKeyword(POSTERIZEOUTLINE_ON);
            material.DisableKeyword(BLURISHD_ON);
            material.DisableKeyword(MANUALWIND_ON);
        }
    }
}
