#ifndef TMP_SDF_SSD_INPUT_INCLUDED
#define TMP_SDF_SSD_INPUT_INCLUDED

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
float4 _UnderlayColor;
float _UnderlayOffsetX;
float _UnderlayOffsetY;
float _UnderlayDilate;
float _UnderlaySoftness;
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
float4 _FaceTex_ST;
float4 _OutlineTex_ST;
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

        struct vertex_t {
            UNITY_VERTEX_INPUT_INSTANCE_ID
            float4	position        : POSITION;
            float3	normal          : NORMAL;
            float4	color           : COLOR;
            float2	texcoord0       : TEXCOORD0;
            float2	texcoord1       : TEXCOORD1;
        };

        struct pixel_t {
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
            float4	position        : SV_POSITION;
            float4	color           : COLOR;
            float2	atlas           : TEXCOORD0;
            float	weight          : TEXCOORD1;
            float2	mask            : TEXCOORD2;		// Position in object space(xy)
            float3	viewDir         : TEXCOORD3;

        #if (UNDERLAY_ON || UNDERLAY_INNER)
            float2	texcoord2       : TEXCOORD4;
            float4	underlayColor   : COLOR1;
        #endif
            float4 textures         : TEXCOORD5;
        };

#endif
