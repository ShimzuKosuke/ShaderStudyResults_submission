Shader "Custom/Metal"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [Texture2D] _EnvMap("Environment Map", 2D) = "black" {}
        [float] _Metallic("Metallic", Range(0, 1)) = 1.0
        [Color] _MetalColor("Metal Color", Color) = (1, 1, 1, 1)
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
                float3 worldNormal : NORMAL;
                float3 worldPos : TEXCOORD1;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_BaseMap);
            TEXTURE2D(_EnvMap);
            SAMPLER(sampler_BaseMap);
            SAMPLER(sampler_EnvMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _Metallic;
                half4 _MetalColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                Light mainLight = GetMainLight();
                float3 N = normalize(IN.worldNormal);
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);
                float3 L = mainLight.direction;

                // diffuse
                float3 diffuse = max(0.0, dot(N, L)) * mainLight.color.rgb;

                // ambient
                half3 ambient = mainLight.color.rgb * 0.1; // 環境光の強さを調整するために0.1を掛ける

                // specular
                float3 H = normalize(L + V);
                float shininess = 16.0;
                float specular = pow(max(0.0, dot(N, H)), shininess);

                // environment reflection
                float3 viewNormal = TransformWorldToViewDir(N, true);
                float2 envUV = viewNormal.xy * 0.5 + 0.5; // -1~1 -> 0~1
                half3 envColor = SAMPLE_TEXTURE2D(_EnvMap, sampler_EnvMap, envUV).rgb;
                envColor *= _MetalColor.rgb * _Metallic; // 金属の色と金属度を反映

                float4 finalColor = color;
                finalColor.rgb *= diffuse + ambient;
                finalColor.rgb += envColor.rgb + specular;

                return finalColor;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
