Shader "Custom/Fresnel"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [float] _FresnelPower("Fresnel Power", Range(0, 5)) = 3.0
        [float] _FresnelColor("Fresnel Color", Color) = (1, 1, 1, 1)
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
                float _FresnelPower;
                half4 _FresnelColor;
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

            half4 frag(Varyings IN) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);   
                Light mainLight = GetMainLight();
                float3 L = mainLight.direction;
                float3 lightCol = mainLight.color;

                // Diffse(係数)
                float safeBands = 4.0f;
                float diff = saturate(dot(N, L));
                float toonDiff = floor(diff * safeBands) / safeBands; // 段階化
                float brightest = 1.0f; // 最明部の明るさ
                float darkest   = 0.4f; // 最暗部の明るさ
                float toonDiffMapped = lerp(darkest, brightest, toonDiff); // 明るさ調整

                // カラーシャドウを含めたDiffuse色の計算
                float3 ShadowColor = float3(0.2, 0.2, 0.2);
                float3 diffColor = lerp(ShadowColor, lightCol, toonDiffMapped);

                // Specular(係数)
                float3 H = normalize(L + V);
                float3 specColor = float3(1.0, 1.0, 1.0);
                float shininess = 16.0f;
                float3 spec = specColor * pow(max(dot(N,H), 0.0), shininess);

                // Fresnel
                float fresnelPowerInv = 1.0 / _FresnelPower; // 元の値だと"小さいほど強くなる"ので"大きいほど強くなる"ように反転させる
                float fresnel = pow(1.0 - saturate(dot(N, V)), fresnelPowerInv);

                float4 finalColor = float4(0, 0, 0, 1);
                finalColor.rgb = color.rgb * diffColor + spec;

                return lerp(finalColor, _FresnelColor, fresnel);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
