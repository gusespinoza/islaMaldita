Shader "Custom/SH_humo"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        _Emission("Emission", Range(0, 1)) = 0.5
        _Diffusion("Diffusion", Range(0, 1)) = 0.5
        _Speed("Speed", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 worldPos : TEXCOORD1;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                half _Emission;
                half _Diffusion;
                half _Speed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.worldPos = mul(unity_ObjectToWorld, IN.positionOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                // Añadir emisión
                color.rgb += color.rgb * _Emission;

                // Añadir difusión
                float2 uvOffset = float2(_Diffusion * _Speed * IN.worldPos.x, _Diffusion * _Speed * IN.worldPos.z);
                half4 diffusedColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv + uvOffset);
                color.rgb += diffusedColor.rgb * _Diffusion;

                return color;
            }
            ENDHLSL
        }
    }
}
