#ifndef TMP_SDF_SURFACE_INPUT_INCLUDED
#define TMP_SDF_SURFACE_INPUT_INCLUDED

#include "UnityCG.cginc"
#include "UnityUI.cginc"

// 本 shader 的材质属性，顺序与 Properties 块一致，满足 SRP Batcher 的布局要求。
CBUFFER_START(UnityPerMaterial)
float _FaceUVSpeedX;
float _FaceUVSpeedY;
float4 _FaceColor;
float _FaceDilate;
float4 _OutlineColor;
float _OutlineUVSpeedX;
float _OutlineUVSpeedY;
float _OutlineWidth;
float _OutlineSoftness;
float _Bevel;
float _BevelOffset;
float _BevelWidth;
float _BevelClamp;
float _BevelRoundness;
float _LightAngle;
float4 _SpecularColor;
float _SpecularPower;
float _Reflectivity;
float _Diffuse;
float _Ambient;
float _BumpOutline;
float _BumpFace;
float4 _ReflectFaceColor;
float4 _ReflectOutlineColor;
float4 _EnvMatrixRotation;
float _FaceShininess;
float _OutlineShininess;
float4 _GlowColor;
float _GlowOffset;
float _GlowInner;
float _GlowOuter;
float _GlowPower;
float _WeightNormal;
float _WeightBold;
float _ShaderFlags;
float _ScaleRatioA;
float _ScaleRatioB;
float _ScaleRatioC;
float _TextureWidth;
float _TextureHeight;
float _GradientScale;
float _ScaleX;
float _ScaleY;
float _PerspectiveFilter;
float _Sharpness;
float _VertexOffsetX;
float _VertexOffsetY;
float _CullMode;
CBUFFER_END
// 贴图采样器不能放进常量缓冲，单独声明。
sampler2D _FaceTex;
sampler2D _OutlineTex;
sampler2D _BumpMap;
samplerCUBE _Cube;
sampler2D _MainTex;

// 非材质属性变量，不放入 UnityPerMaterial。
float4x4 _EnvMatrix;

#include "../Common/TMPro.hlsl"

	struct Input
	{
		fixed4	color			: COLOR;
		float2	uv_MainTex;
		float2	uv2_FaceTex;
		float2  uv2_OutlineTex;
		float2	param;						// Weight, Scale
		float3	viewDirEnv;
	};

#endif
