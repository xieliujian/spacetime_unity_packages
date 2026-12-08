#ifndef TMP_SDF_INPUT_INCLUDED
#define TMP_SDF_INPUT_INCLUDED

#include "UnityCG.cginc"
#include "UnityUI.cginc"

// 本 shader 的材质属性，顺序与 Properties 块一致，满足 SRP Batcher 的布局要求。
CBUFFER_START(UnityPerMaterial)
float _FoldoutFace;
float4 _FaceColor;
float _FaceDilate;
float _FaceUVSpeedX;
float _FaceUVSpeedY;
float _FoldoutOutline;
float4 _OutlineColor;
float _OutlineWidth;
float _OutlineSoftness;
float _OutlineUVSpeedX;
float _OutlineUVSpeedY;
float _FoldoutUnderlay;
float _UseUnderlay;
float _UseUnderlayInner;
float4 _UnderlayColor;
float _UnderlayOffsetX;
float _UnderlayOffsetY;
float _UnderlayDilate;
float _UnderlaySoftness;
float _FoldoutBevel;
float _UseBevel;
float _Bevel;
float _BevelOffset;
float _BevelWidth;
float _BevelClamp;
float _BevelRoundness;
float _BumpFace;
float _BumpOutline;
float _LightAngle;
float4 _SpecularColor;
float _SpecularPower;
float _Reflectivity;
float _Diffuse;
float _Ambient;
float4 _ReflectFaceColor;
float4 _ReflectOutlineColor;
float4 _EnvMatrixRotation;
float _FoldoutGlow;
float _UseGlow;
float4 _GlowColor;
float _GlowOffset;
float _GlowInner;
float _GlowOuter;
float _GlowPower;
float _FoldoutFont;
float _WeightNormal;
float _WeightBold;
float _GradientScale;
float _TextureWidth;
float _TextureHeight;
float _ScaleX;
float _ScaleY;
float _PerspectiveFilter;
float _Sharpness;
float _VertexOffsetX;
float _VertexOffsetY;
float _ShaderFlags;
float _ScaleRatioA;
float _ScaleRatioB;
float _ScaleRatioC;
float _FoldoutMask;
float _UseUIAlphaClip;
float4 _MaskCoord;
float4 _ClipRect;
float _MaskSoftnessX;
float _MaskSoftnessY;
float _StencilComp;
float _Stencil;
float _StencilOp;
float _StencilWriteMask;
float _StencilReadMask;
float _CullMode;
float _ColorMask;
// Used by Unity internally to handle Texture Tiling and Offset.
float4 _FaceTex_ST;
float4 _OutlineTex_ST;
CBUFFER_END
// 贴图采样器不能放进常量缓冲，单独声明。
sampler2D _MainTex;
sampler2D _FaceTex;
sampler2D _OutlineTex;
sampler2D _BumpMap;
samplerCUBE _Cube;

// 非材质属性变量，不放入 UnityPerMaterial。
float4x4 _EnvMatrix;

#include "../Common/TMPro.hlsl"
#include "../../Common/UIMask.hlsl"

struct vertex_t {
			UNITY_VERTEX_INPUT_INSTANCE_ID
			float4	position		: POSITION;
			float3	normal			: NORMAL;
			fixed4	color			: COLOR;
			float2	texcoord0		: TEXCOORD0;
			float2	texcoord1		: TEXCOORD1;
		};
		struct pixel_t {
			UNITY_VERTEX_INPUT_INSTANCE_ID
			UNITY_VERTEX_OUTPUT_STEREO
			float4	position		: SV_POSITION;
			fixed4	color			: COLOR;
			float2	atlas			: TEXCOORD0;		// Atlas
			float4	param			: TEXCOORD1;		// alphaClip, scale, bias, weight
			float4	mask			: TEXCOORD2;		// Position in object space(xy), pixel Size(zw)
			float3	viewDir			: TEXCOORD3;
		#if (UNDERLAY_ON || UNDERLAY_INNER)
			float4	texcoord2		: TEXCOORD4;		// u,v, scale, bias
			fixed4	underlayColor	: COLOR1;
		#endif
			float4 textures			: TEXCOORD5;
		};

#endif
