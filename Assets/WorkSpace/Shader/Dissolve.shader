Shader "Custom/Dissolve"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [Texture2D] _NoiseTex("Noise Texture", 2D) = "white" {}
        [float] _DissolveAmount("Dissolve Amount", Range(0, 1)) = 0.5
        [float] _EdgeWidth("Edge Width", Range(0, 1)) = 0.1 // 境界の幅
        [float] _EdgeColor("Edge Color", Color) = (1, 1, 1, 1)
        [float] _EdgeIntensity("Edge Intensity", Range(0, 10)) = 1.0 // 境界の発光強度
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : NORMAL;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            TEXTURE2D(_BaseMap);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_BaseMap);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _DissolveAmount;
                float _EdgeWidth;
                half4 _EdgeColor;
                float _EdgeIntensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.worldPos = TransformObjectToWorld(IN.worldPos);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                
                float3 N = normalize(IN.normalWS);
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 LightCol = mainLight.color;
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);

                // dissolve
                float noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, IN.uv).r;

                // ノイズ値がしきい値より小さい場合は描画しない
                if(noise < _DissolveAmount) discard;

                if(_DissolveAmount <= 0.0f) _EdgeWidth = 0.0f; // amountが0以下の場合はedgeWidthを0にする

                float edgeFactor = 0.0f;
                // amount+edgeWidthよりノイズ値が小さければ
                // noiseはamount < noise < amount+edgeWidthの範囲にあるので、境界部分と見なす
                if(noise < _DissolveAmount + _EdgeWidth)
                {
                    // noiseがamountに近いほどedgeFactorは1に近くなり、amount+edgeWidthに近いほど0に近くなる
                    edgeFactor = 1.0 - ((noise - _DissolveAmount) / _EdgeWidth);
                }
                float3 glowColor = _EdgeColor.rgb * edgeFactor * _EdgeIntensity;

                // diffuse
                float3 diffuse = saturate(dot(N, L)) * LightCol;

                // specular
                float3 H = normalize(L + V);
                float3 specColor = LightCol;
                float shininess = 16.0;
                float specular = specColor * pow(saturate(dot(N, H)), shininess);

                
                color.rgb *= diffuse + specular;
                color.rgb += glowColor;

                return color;                
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct DepthVaryings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _DissolveAmount;
                float _EdgeWidth;
                half4 _EdgeColor;
                float _EdgeIntensity;
            CBUFFER_END

            DepthVaryings vertDepth(DepthAttributes IN)
            {
                DepthVaryings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 fragDepth(DepthVaryings IN) : SV_Target
            {
                float noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, IN.uv).r;
                clip(noise - _DissolveAmount);
                return 0;
            }
            ENDHLSL
        }
    }
}
