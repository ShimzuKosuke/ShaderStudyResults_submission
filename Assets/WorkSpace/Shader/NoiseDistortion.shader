Shader "Custom/NoiseDistortion"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        _NoiseTex("Noise Texture", 2D) = "gray" {}
        _NoiseScale("Noise Scale", Range(0, 10)) = 5.0
        _Strength("Distortion Strength", Range(0, 1)) = 0.1
        _Speed("Distortion Speed", Range(0, 5)) = 1.0
        _NoiseOffset("Noise Offset", Range(0,500)) = 100.0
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
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_BaseMap);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_BaseMap);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float4 _NoiseTex_ST;
                float _NoiseScale;
                float _Strength;
                float _Speed;
                float _NoiseOffset;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 baseUV = TRANSFORM_TEX(IN.uv, _BaseMap);
                float2 noiseBaseUV = TRANSFORM_TEX(IN.uv, _NoiseTex) * _NoiseScale;

                float2 timeOffset1 = float2(_Time.y * _Speed, _Time.y * _Speed * 0.7);
                float2 timeOffset2 = float2(-_Time.y * _Speed * 0.6, _Time.y * _Speed * 1.1);

                float2 noise1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseBaseUV + timeOffset1 + _NoiseOffset).rg;
                float2 noise2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseBaseUV + timeOffset2 + float2(17.3, 43.1) + _NoiseOffset).rg;

                noise1 = noise1 * 2.0 - 1.0;
                noise2 = noise2 * 2.0 - 1.0;

                float2 distortedUV = baseUV + (noise1 + noise2) * _Strength * 0.5;

                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, distortedUV) * _BaseColor;
                return color;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}