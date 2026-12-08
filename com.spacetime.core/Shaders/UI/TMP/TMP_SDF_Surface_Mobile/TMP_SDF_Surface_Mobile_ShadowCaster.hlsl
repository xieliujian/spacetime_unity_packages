#ifndef TMP_SDF_SURFACE_MOBILE_SHADOW_CASTER_INCLUDED
#define TMP_SDF_SURFACE_MOBILE_SHADOW_CASTER_INCLUDED

#include "UnityCG.cginc"

		struct v2f {
			V2F_SHADOW_CASTER;
			float2	uv			: TEXCOORD1;
			float2	uv2			: TEXCOORD3;
			float	alphaClip	: TEXCOORD2;
		};

CBUFFER_START(UnityPerMaterial)
float _OutlineWidth;
float _FaceDilate;
float _ScaleRatioA;
CBUFFER_END
// 非材质属性变量，不放入 UnityPerMaterial。
float4 _MainTex_ST;
float4 _OutlineTex_ST;
		v2f vert( appdata_base v )
		{
			v2f o;
			TRANSFER_SHADOW_CASTER(o)
			o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
			o.uv2 = TRANSFORM_TEX(v.texcoord, _OutlineTex);
			o.alphaClip = o.alphaClip = (1.0 - _OutlineWidth * _ScaleRatioA - _FaceDilate * _ScaleRatioA) / 2;
			return o;
		}

		uniform sampler2D _MainTex;

		float4 frag(v2f i) : COLOR
		{
			fixed4 texcol = tex2D(_MainTex, i.uv).a;
			clip(texcol.a - i.alphaClip);
			SHADOW_CASTER_FRAGMENT(i)
		}

#endif
