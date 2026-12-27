Shader "SpaceTime/Character/Character"
{
    Properties
    {
        // Base texture: the only texture input of this simple character shader.
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        // Base color tint multiplied with the sampled texture.
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        // Blend factor for the source color, driven per material for opaque and transparent parts.
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Src Blend", Float) = 1
        // Blend factor for the destination color; Transparent materials use OneMinusSrcAlpha.
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Dst Blend", Float) = 0
        // Depth write toggle; Transparent parts such as eyes disable it.
        [Enum(Off, 0, On, 1)] _ZWrite("ZWrite", Float) = 1
        // Cull mode kept configurable so parts can override back-face culling if needed.
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        // Depth comparison mode used by the opaque and transparent passes.
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("ZTest", Float) = 4
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            // Blend and depth states come from material properties so eyes can use alpha blending.
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // Target 3.0 keeps the shader compatible with mobile and WebGL2.
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Keep material data in one CBUFFER so the pass stays SRP Batcher compatible.
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            // Vertex input in object space plus the first UV channel.
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            // Interpolated data passed from the vertex to the fragment stage.
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            // Transform the vertex to clip space and apply texture tiling and offset.
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            // Sample the only texture and apply the base color tint.
            half4 frag(Varyings input) : SV_Target
            {
                half4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half4 finalColor = baseColor * _BaseColor;
                return finalColor;
            }
            ENDHLSL
        }
    }
}
