#ifndef UI_IMAGE_EFFECT_INPUT_INCLUDED
#define UI_IMAGE_EFFECT_INPUT_INCLUDED

#include "UnityCG.cginc"
#include "UnityUI.cginc"
#include "UIImageEffectFunctions.hlsl"

// 主贴图、效果参数、UGUI 裁剪参数与实例化随机种子均按关键字条件声明。
            sampler2D _MainTex;
            half4 _MainTex_ST, _MainTex_TexelSize, _Color;
            half _Alpha;

            #if ATLAS_ON
            half _MinXUV, _MaxXUV, _MinYUV, _MaxYUV;
            #endif

            #if RECTSIZE_ON
            half _RectSize;
            #endif

            #if OFFSETUV_ON
            half _OffsetUvX, _OffsetUvY;
            #endif

            #if CLIPPING_ON
            half _ClipUvLeft, _ClipUvRight, _ClipUvUp, _ClipUvDown;
            #endif

            #if RADIALCLIPPING_ON
            half _RadialStartAngle, _RadialClip, _RadialClip2;
            #endif

            #if TWISTUV_ON
            half _TwistUvAmount, _TwistUvPosX, _TwistUvPosY, _TwistUvRadius;
            #endif

            #if ROTATEUV_ON
            half _RotateUvAmount;
            #endif

            #if FISHEYE_ON
            half _FishEyeUvAmount;
            #endif

            #if PINCH_ON
            half _PinchUvAmount;
            #endif

            #if DOODLE_ON
            half _HandDrawnAmount, _HandDrawnSpeed;
            #endif

            #if SHAKEUV_ON
            half _ShakeUvSpeed, _ShakeUvX, _ShakeUvY;
            #endif

            #if WAVEUV_ON
            float _WaveAmount, _WaveSpeed, _WaveStrength, _WaveX, _WaveY;
            #endif

            #if ROUNDWAVEUV_ON
            half _RoundWaveStrength, _RoundWaveSpeed;
            #endif

            #if ZOOMUV_ON
            half _ZoomUvAmount;
            #endif

            #if FADE_ON
            sampler2D _FadeTex, _FadeBurnTex;
            half4 _FadeBurnColor, _FadeTex_ST, _FadeBurnTex_ST;
            half _FadeAmount, _FadeBurnWidth, _FadeBurnTransition,_FadeBurnGlow;
            #endif

            #if TEXTURESCROLL_ON
            half _TextureScrollXSpeed, _TextureScrollYSpeed;
            #endif

            #if GLOW_ON
            sampler2D _GlowTex;
            half4 _GlowColor;
            half _Glow, _GlowGlobal;
            #endif

            #if OUTBASE_ON
            half4 _OutlineColor;
            half _OutlineAlpha, _OutlineGlow, _OutlineWidth;
            int _OutlinePixelWidth;
            #endif

            #if OUTTEX_ON
            sampler2D _OutlineTex;
            half4 _OutlineTex_ST;
            half _OutlineTexXSpeed, _OutlineTexYSpeed;
            #endif

            #if OUTDIST_ON
            sampler2D _OutlineDistortTex;
            half4 _OutlineDistortTex_ST;
            half _OutlineDistortTexXSpeed, _OutlineDistortTexYSpeed, _OutlineDistortAmount;
            #endif

            #if DISTORT_ON
            sampler2D _DistortTex;
            half4 _DistortTex_ST;
            half _DistortTexXSpeed, _DistortTexYSpeed, _DistortAmount;
            #endif

            #if WARP_ON
            half _WarpStrength, _WarpSpeed, _WarpScale;
            #endif

            #if WIND_ON
            half _GrassSpeed, _GrassWind, _GrassManualAnim, _GrassRadialBend;
            #endif

            #if GRADIENT_ON
            half _GradBlend, _GradBoostX, _GradBoostY;
            half4 _GradTopRightCol, _GradTopLeftCol, _GradBotRightCol, _GradBotLeftCol;
            #endif

            #if COLORSWAP_ON
            sampler2D _ColorSwapTex;
            half4 _ColorSwapRed, _ColorSwapGreen, _ColorSwapBlue;
            half _ColorSwapRedLuminosity, _ColorSwapGreenLuminosity, _ColorSwapBlueLuminosity, _ColorSwapBlend;
            #endif

            #if HSV_ON
            half _HsvShift, _HsvSaturation, _HsvBright;
            #endif

            #if HITEFFECT_ON
            half4 _HitEffectColor;
            half _HitEffectGlow, _HitEffectBlend;
            #endif

            #if PIXELATE_ON
            half _PixelateSize;
            #endif

            #if NEGATIVE_ON
            half _NegativeAmount;
            #endif

            #if COLORRAMP_ON
            sampler2D _ColorRampTex, _ColorRampTexGradient;
            half _ColorRampLuminosity, _ColorRampBlend;
            #endif

            #if GREYSCALE_ON
            half _GreyscaleLuminosity, _GreyscaleBlend;
            half4 _GreyscaleTintColor;
            #endif

            #if POSTERIZE_ON
            half _PosterizeNumColors, _PosterizeGamma;
            #endif

            #if BLUR_ON
            half _BlurIntensity;
            #endif

            #if MOTIONBLUR_ON
            half _MotionBlurAngle, _MotionBlurDist;
            #endif

            #if GHOST_ON
            half _GhostColorBoost, _GhostTransparency, _GhostBlend;
            #endif

            #if ALPHAOUTLINE_ON
            half _AlphaOutlineGlow, _AlphaOutlinePower, _AlphaOutlineMinAlpha, _AlphaOutlineBlend;
            half4 _AlphaOutlineColor;
            #endif

            #if INNEROUTLINE_ON
            half _InnerOutlineThickness, _InnerOutlineAlpha, _InnerOutlineGlow;
            half4 _InnerOutlineColor;
            #endif

            #if HOLOGRAM_ON
            half _HologramStripesAmount, _HologramMinAlpha, _HologramUnmodAmount, _HologramStripesSpeed, _HologramMaxAlpha, _HologramBlend;
            half4 _HologramStripeColor;
            #endif

            #if CHROMABERR_ON
            half _ChromAberrAmount, _ChromAberrAlpha;
            #endif

            #if GLITCH_ON
            half _GlitchAmount, _GlitchSize;
            #endif

            #if FLICKER_ON
            half _FlickerFreq, _FlickerPercent, _FlickerAlpha;
            #endif

            #if SHADOW_ON
            half _ShadowX, _ShadowY, _ShadowAlpha;
            half4 _ShadowColor;
            #endif

            #if SHINE_ON
            sampler2D _ShineMask;
            half4 _ShineColor;
            half _ShineLocation, _ShineRotate, _ShineWidth, _ShineGlow;
            #endif

            #if ALPHACUTOFF_ON
            half _AlphaCutoffValue;
            #endif

            #if ALPHAROUND_ON
            half _AlphaRoundThreshold;
            #endif

            #if CHANGECOLOR_ON
            half4 _ColorChangeNewCol, _ColorChangeTarget;
            half _ColorChangeTolerance, _ColorChangeLuminosity;
            #endif
            #if CHANGECOLOR2_ON
            half4 _ColorChangeNewCol2, _ColorChangeTarget2;
            half _ColorChangeTolerance2;
            #endif
            #if CHANGECOLOR3_ON
            half4 _ColorChangeNewCol3, _ColorChangeTarget3;
            half _ColorChangeTolerance3;
            #endif

            #if CONTRAST_ON
            half _Contrast, _Brightness;
            #endif

            #if OVERLAY_ON
            sampler2D _OverlayTex;
            half4 _OverlayTex_ST, _OverlayColor;
            half _OverlayGlow, _OverlayBlend, _OverlayTextureScrollXSpeed, _OverlayTextureScrollYSpeed;
            #endif

//LR MODIFY 支持UI裁剪
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
//LR MODIFY 支持UI裁剪

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _RandomSeed)
            UNITY_INSTANCING_BUFFER_END(Props)

#endif
