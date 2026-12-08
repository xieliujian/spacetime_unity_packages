// TMP SDF 主 shader，包内版本。顶点与片元实现拆分在 TMP_SDF 目录下的 hlsl 文件中。
// 材质面板使用 LWGUI，需要工程内存在 LWGUI 包。

Shader "SpaceTime/TMP/Distance_Field" {

Properties {
	[Main(TMPFace, _, on, off)] _FoldoutFace("基础", Float) = 0
	[Sub(TMPFace)] _MainTex("Font Atlas", 2D) = "white" {}
	[Sub(TMPFace)] [HDR] _FaceColor("Face Color", Color) = (1,1,1,1)
	[Sub(TMPFace)] _FaceDilate("Face Dilate", Range(-1,1)) = 0
	[Sub(TMPFace)] _FaceTex("Face Texture", 2D) = "white" {}
	[Sub(TMPFace)] _FaceUVSpeedX("Face UV Speed X", Range(-5, 5)) = 0.0
	[Sub(TMPFace)] _FaceUVSpeedY("Face UV Speed Y", Range(-5, 5)) = 0.0

	[Main(TMPOutline, _, on, off)] _FoldoutOutline("描边", Float) = 0
	[Sub(TMPOutline)] [HDR] _OutlineColor("Outline Color", Color) = (0,0,0,1)
	[Sub(TMPOutline)] _OutlineWidth("Outline Thickness", Range(0, 1)) = 0
	[Sub(TMPOutline)] _OutlineSoftness("Outline Softness", Range(0,1)) = 0
	[Sub(TMPOutline)] _OutlineTex("Outline Texture", 2D) = "white" {}
	[Sub(TMPOutline)] _OutlineUVSpeedX("Outline UV Speed X", Range(-5, 5)) = 0.0
	[Sub(TMPOutline)] _OutlineUVSpeedY("Outline UV Speed Y", Range(-5, 5)) = 0.0

	[Main(TMPUnderlay, _, off, off)] _FoldoutUnderlay("底衬", Float) = 0
	[SubToggle(TMPUnderlay, UNDERLAY_ON)] _UseUnderlay("底衬外扩", Float) = 0
	[SubToggle(TMPUnderlay, UNDERLAY_INNER)] _UseUnderlayInner("底衬内收", Float) = 0
	[Sub(TMPUnderlay)] [HDR] _UnderlayColor("Border Color", Color) = (0,0,0, 0.5)
	[Sub(TMPUnderlay)] _UnderlayOffsetX("Border OffsetX", Range(-1,1)) = 0
	[Sub(TMPUnderlay)] _UnderlayOffsetY("Border OffsetY", Range(-1,1)) = 0
	[Sub(TMPUnderlay)] _UnderlayDilate("Border Dilate", Range(-1,1)) = 0
	[Sub(TMPUnderlay)] _UnderlaySoftness("Border Softness", Range(0,1)) = 0

	[Main(TMPBevel, _, off, off)] _FoldoutBevel("斜面与光照", Float) = 0
	[SubToggle(TMPBevel, BEVEL_ON)] _UseBevel("斜面", Float) = 0
	[Sub(TMPBevel)] _Bevel("Bevel", Range(0,1)) = 0.5
	[Sub(TMPBevel)] _BevelOffset("Bevel Offset", Range(-0.5,0.5)) = 0
	[Sub(TMPBevel)] _BevelWidth("Bevel Width", Range(-.5,0.5)) = 0
	[Sub(TMPBevel)] _BevelClamp("Bevel Clamp", Range(0,1)) = 0
	[Sub(TMPBevel)] _BevelRoundness("Bevel Roundness", Range(0,1)) = 0
	[Sub(TMPBevel)] _BumpMap("Normal map", 2D) = "bump" {}
	[Sub(TMPBevel)] _BumpFace("Bump Face", Range(0,1)) = 0
	[Sub(TMPBevel)] _BumpOutline("Bump Outline", Range(0,1)) = 0
	[Sub(TMPBevel)] _LightAngle("Light Angle", Range(0.0, 6.2831853)) = 3.1416
	[Sub(TMPBevel)] [HDR] _SpecularColor("Specular", Color) = (1,1,1,1)
	[Sub(TMPBevel)] _SpecularPower("Specular Power", Range(0,4)) = 2.0
	[Sub(TMPBevel)] _Reflectivity("Reflectivity", Range(5.0,15.0)) = 10
	[Sub(TMPBevel)] _Diffuse("Diffuse", Range(0,1)) = 0.5
	[Sub(TMPBevel)] _Ambient("Ambient", Range(1,0)) = 0.5
	[Sub(TMPBevel)] _ReflectFaceColor("Reflection Color Face", Color) = (0,0,0,1)
	[Sub(TMPBevel)] _ReflectOutlineColor("Reflection Color Outline", Color) = (0,0,0,1)
	[Sub(TMPBevel)] _Cube("Reflection Cubemap", Cube) = "black" { /* TexGen CubeReflect */ }
	[Sub(TMPBevel)] _EnvMatrixRotation("Texture Rotation", vector) = (0, 0, 0, 0)

	[Main(TMPGlow, _, off, off)] _FoldoutGlow("发光", Float) = 0
	[SubToggle(TMPGlow, GLOW_ON)] _UseGlow("发光", Float) = 0
	[Sub(TMPGlow)] [HDR] _GlowColor("Color", Color) = (0, 1, 0, 0.5)
	[Sub(TMPGlow)] _GlowOffset("Offset", Range(-1,1)) = 0
	[Sub(TMPGlow)] _GlowInner("Inner", Range(0,1)) = 0.05
	[Sub(TMPGlow)] _GlowOuter("Outer", Range(0,1)) = 0.05
	[Sub(TMPGlow)] _GlowPower("Falloff", Range(1, 0)) = 0.75

	[Main(TMPFont, _, off, off)] _FoldoutFont("字体参数", Float) = 0
	[Sub(TMPFont)] _WeightNormal("Weight Normal", float) = 0
	[Sub(TMPFont)] _WeightBold("Weight Bold", float) = 0.5
	[Sub(TMPFont)] _GradientScale("Gradient Scale", float) = 5.0
	[Sub(TMPFont)] _TextureWidth("Texture Width", float) = 512
	[Sub(TMPFont)] _TextureHeight("Texture Height", float) = 512
	[Sub(TMPFont)] _ScaleX("Scale X", float) = 1.0
	[Sub(TMPFont)] _ScaleY("Scale Y", float) = 1.0
	[Sub(TMPFont)] _PerspectiveFilter("Perspective Correction", Range(0, 1)) = 0.875
	[Sub(TMPFont)] _Sharpness("Sharpness", Range(-1,1)) = 0
	[Sub(TMPFont)] _VertexOffsetX("Vertex OffsetX", float) = 0
	[Sub(TMPFont)] _VertexOffsetY("Vertex OffsetY", float) = 0
	[HideInInspector] _ShaderFlags("Flags", float) = 0
	[HideInInspector] _ScaleRatioA("Scale RatioA", float) = 1
	[HideInInspector] _ScaleRatioB("Scale RatioB", float) = 1
	[HideInInspector] _ScaleRatioC("Scale RatioC", float) = 1

	[Main(TMPMask, _, off, off)] _FoldoutMask("遮罩与模板", Float) = 0
	[SubToggle(TMPMask, UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Alpha 裁剪", Float) = 0
	[Sub(TMPMask)] _MaskCoord("Mask Coordinates", vector) = (0, 0, 32767, 32767)
	[Sub(TMPMask)] _ClipRect("Clip Rect", vector) = (-32767, -32767, 32767, 32767)
	[Sub(TMPMask)] _MaskSoftnessX("Mask SoftnessX", float) = 0
	[Sub(TMPMask)] _MaskSoftnessY("Mask SoftnessY", float) = 0
	[SubEnum(TMPMask, UnityEngine.Rendering.CompareFunction)] _StencilComp("Stencil Comparison", Float) = 8
	[Sub(TMPMask)] _Stencil("Stencil ID", Float) = 0
	[SubEnum(TMPMask, UnityEngine.Rendering.StencilOp)] _StencilOp("Stencil Operation", Float) = 0
	[Sub(TMPMask)] _StencilWriteMask("Stencil Write Mask", Float) = 255
	[Sub(TMPMask)] _StencilReadMask("Stencil Read Mask", Float) = 255
	[SubEnum(TMPMask, UnityEngine.Rendering.CullMode)] _CullMode("Cull Mode", Float) = 0
	[SubEnum(TMPMask, UnityEngine.Rendering.ColorWriteMask)] _ColorMask("Color Mask", Float) = 15
}

SubShader {

	Tags
	{
		"Queue"="Transparent"
		"IgnoreProjector"="True"
		"RenderType"="Transparent"
	}

	Stencil
	{
		Ref [_Stencil]
		Comp [_StencilComp]
		Pass [_StencilOp]
		ReadMask [_StencilReadMask]
		WriteMask [_StencilWriteMask]
	}

	Cull [_CullMode]
	ZWrite Off
	Lighting Off
	Fog { Mode Off }
	ZTest [unity_GUIZTestMode]
	Blend One OneMinusSrcAlpha
	ColorMask [_ColorMask]

	Pass {
		HLSLPROGRAM
		#pragma target 3.0
		#pragma vertex VertShader
		#pragma fragment PixShader
		#pragma shader_feature __ BEVEL_ON
		#pragma shader_feature __ UNDERLAY_ON UNDERLAY_INNER
		#pragma shader_feature __ GLOW_ON

		#pragma multi_compile __ UNITY_UI_CLIP_RECT
		#pragma multi_compile __ UNITY_UI_ALPHACLIP

		#include "TMP_SDF/TMP_SDF_Input.hlsl"
		#include "TMP_SDF/TMP_SDF_ForwardPass.hlsl"
		ENDHLSL
	}
}

Fallback "SpaceTime/TMP/Mobile/Distance_Field"
CustomEditor "LWGUI.LWGUI"
}

