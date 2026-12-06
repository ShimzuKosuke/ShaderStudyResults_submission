Shader "Custom/Glitter"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [float] _GlitterScale("Glitter Scale", Range(0, 500)) = 100.0
        [float] _Roughness("Roughness", Range(0, 50)) = 0.5
        [float] _GlitterShininess("Glitter Shininess", Range(0, 50)) = 8
        [float] _Threshold("Threshold", Range(0, 1)) = 0.1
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
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : NORMAL;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _GlitterScale;
                float _Roughness;
                float _GlitterShininess;
                float _Threshold;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                return OUT;
            }

            // 3D座標から一意のハッシュ値を生成する関数(疑似乱数)
            float3 hash33(float3 p)
            {
                p = frac(p * float3(443.8975, 397.2973, 491.1871));
                p += dot(p, p.yzx + 19.19);
                return frac((p.xxy + p.yzz) * p.zyx);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 callPos = floor(IN.worldPos * _GlitterScale); // 同じ位置で同じハッシュ値を生成するためにスケーリングして整数化
                float3 randVal = hash33(callPos);

                float3 glitterNormal = normalize(IN.normalWS + (randVal - 0.5) * _Roughness); // ランダムな法線を生成

                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);
                Light mainLight = GetMainLight();
                float3 L = mainLight.direction;
                float3 LightCol = mainLight.color;
                float3 H = normalize(L + V);
                float NdotH = saturate(dot(glitterNormal, H));

                float spec = pow(NdotH, _GlitterShininess);
                float sparkle = smoothstep(_Threshold, 1.0, spec * randVal.z); // 閾値を超えた部分だけを強調

                // ランダムカラー
                float3 randColor = float3(
                    frac(randVal.x * 3.0f),
                    frac(randVal.y * 5.0f),
                    frac(randVal.z * 7.0f)
                );
                // ランダムカラーとライトカラーを混ぜる
                float4 glitterColor = float4(lerp(LightCol.rgb, randColor, 0.5), 1.0);
                float3 finalGlitter = glitterColor.rgb * sparkle;

                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                
                // 拡散反射を追加
                float3 N = normalize(IN.normalWS);
                float3 NdotL = saturate(dot(N, L));
                float4 diffuse = color * float4(LightCol.rgb * NdotL, 1.0);

                color.rgb = diffuse.rgb + finalGlitter;
                return color;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
