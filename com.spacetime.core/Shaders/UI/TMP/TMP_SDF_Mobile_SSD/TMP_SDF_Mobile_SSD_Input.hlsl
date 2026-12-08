#ifndef TMP_SDF_MOBILE_SSD_INPUT_INCLUDED
#define TMP_SDF_MOBILE_SSD_INPUT_INCLUDED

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
    UNITY_VERTEX_INPUT_INSTANCE_ID
    float4	position		: POSITION;
    float3	normal			: NORMAL;
    float4	color			: COLOR;
    float2	texcoord0		: TEXCOORD0;
    float2	texcoord1		: TEXCOORD1;
};

struct pixel_t {
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
    float4	position		: SV_POSITION;
    float4	faceColor		: COLOR;
    float4	outlineColor	: COLOR1;
    float4	texcoord0		: TEXCOORD0;
    float4	param			: TEXCOORD1;		// weight, scaleRatio
    float2	mask			: TEXCOORD2;
    #if (UNDERLAY_ON || UNDERLAY_INNER)
    float4	texcoord2		: TEXCOORD3;
    float4	underlayColor	: COLOR2;
    #endif
};

#endif
