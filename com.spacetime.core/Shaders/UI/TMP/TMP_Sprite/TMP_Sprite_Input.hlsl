#ifndef TMP_SPRITE_INPUT_INCLUDED
#define TMP_SPRITE_INPUT_INCLUDED

#include "UnityCG.cginc"
#include "UnityUI.cginc"

// 本 shader 的材质属性，顺序与 Properties 块一致，满足 SRP Batcher 的布局要求。
CBUFFER_START(UnityPerMaterial)
float4 _Color;
float _StencilComp;
float _Stencil;
float _StencilOp;
float _StencilWriteMask;
float _StencilReadMask;
float _CullMode;
float _ColorMask;
float4 _ClipRect;
float _UseUIAlphaClip;
float4 _MainTex_ST;
CBUFFER_END
// 贴图采样器不能放进常量缓冲，单独声明。
sampler2D _MainTex;

// 非材质属性变量，不放入 UnityPerMaterial。
float4 _TextureSampleAdd;

struct appdata_t
{
	float4 vertex   : POSITION;
	float4 color    : COLOR;
	float2 texcoord : TEXCOORD0;
	UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f
{
	float4 vertex   : SV_POSITION;
	fixed4 color    : COLOR;
	float2 texcoord  : TEXCOORD0;
	float4 worldPosition : TEXCOORD1;
	UNITY_VERTEX_OUTPUT_STEREO
};

#endif
