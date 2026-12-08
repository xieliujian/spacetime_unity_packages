#ifndef TMP_BITMAP_CUSTOM_ATLAS_INPUT_INCLUDED
#define TMP_BITMAP_CUSTOM_ATLAS_INPUT_INCLUDED

#include "UnityCG.cginc"

// 本 shader 的材质属性，顺序与 Properties 块一致，满足 SRP Batcher 的布局要求。
CBUFFER_START(UnityPerMaterial)
float4 _FaceColor;
float _VertexOffsetX;
float _VertexOffsetY;
float _MaskSoftnessX;
float _MaskSoftnessY;
float4 _ClipRect;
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
sampler2D _FaceTex;

// 非材质属性变量，不放入 UnityPerMaterial。
float4 _FaceTex_ST;

struct appdata_t {
	float4 vertex		: POSITION;
	fixed4 color		: COLOR;
	float2 texcoord0	: TEXCOORD0;
	float2 texcoord1	: TEXCOORD1;
};

struct v2f {
	float4	vertex		: SV_POSITION;
	fixed4	color		: COLOR;
	float2	texcoord0	: TEXCOORD0;
	float2	texcoord1	: TEXCOORD1;
	float4	mask		: TEXCOORD2;
};

#endif
