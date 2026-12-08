#ifndef TMP_SDF_INPUT_INCLUDED
#define TMP_SDF_INPUT_INCLUDED

#include "UnityCG.cginc"
#include "UnityUI.cginc"
#include "../Common/TMPProperties.hlsl"
#include "../TMPro.hlsl"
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
			float4 textures			: TEXCOORD5;
		};
		// Used by Unity internally to handle Texture Tiling and Offset.

#endif