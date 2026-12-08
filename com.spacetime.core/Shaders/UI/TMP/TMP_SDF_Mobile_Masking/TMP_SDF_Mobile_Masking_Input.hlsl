#ifndef TMP_SDF_MOBILE_MASKING_INPUT_INCLUDED
#define TMP_SDF_MOBILE_MASKING_INPUT_INCLUDED

#include "UnityCG.cginc"
#include "UnityUI.cginc"

// 本 shader 的材质属性，顺序与 Properties 块一致，满足 SRP Batcher 的布局要求。
CBUFFER_START(UnityPerMaterial)
float4 _FaceColor;
float _FaceDilate;
float4 _OutlineColor;
float _OutlineWidth;
float _OutlineSoftness;
float4 _UnderlayColor;
float _UnderlayOffsetX;
float _UnderlayOffsetY;
float _UnderlayDilate;
float _UnderlaySoftness;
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
float4 _ClipRect;
float _MaskSoftnessX;
float _MaskSoftnessY;
float _MaskInverse;
float4 _MaskEdgeColor;
float _MaskEdgeSoftness;
float _MaskWipeControl;
float _StencilComp;
float _Stencil;
float _StencilOp;
float _StencilWriteMask;
float _StencilReadMask;
float _CullMode;
float _ColorMask;
CBUFFER_END
// 贴图采样器不能放进常量缓冲，单独声明。
sampler2D _MainTex;
sampler2D _MaskTex;

struct vertex_t {
	float4	vertex			: POSITION;
	float3	normal			: NORMAL;
	fixed4	color			: COLOR;
	float2	texcoord0		: TEXCOORD0;
	float2	texcoord1		: TEXCOORD1;
};

struct pixel_t {
	float4	vertex			: SV_POSITION;
	fixed4	faceColor		: COLOR;
	fixed4	outlineColor	: COLOR1;
	float4	texcoord0		: TEXCOORD0;			// Texture UV, Mask UV
	half4	param			: TEXCOORD1;			// Scale(x), BiasIn(y), BiasOut(z), Bias(w)
	half4	mask			: TEXCOORD2;			// Position in clip space(xy), Softness(zw)
#if (UNDERLAY_ON | UNDERLAY_INNER)
	float4	texcoord1		: TEXCOORD3;			// Texture UV, alpha, reserved
	half2	underlayParam	: TEXCOORD4;			// Scale(x), Bias(y)
#endif
};

#endif
