Shader "Custom/AmbientOcclusionMap"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [Texture2D] _AOMap("AO Map", 2D) = "white" {}
        [Range(0, 1)] _AOIntensity("AO Intensity", Range(0, 1)) = 1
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
                float2 uv : TEXCOORD0;
                float2 uvAOMap : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            TEXTURE2D(_AOMap);
            SAMPLER(sampler_BaseMap);
            SAMPLER(sampler_AOMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float4 _AOMap_ST;
                half _AOIntensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.uvAOMap = TRANSFORM_TEX(IN.uv, _AOMap);
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                float3 N = normalize(IN.worldNormal);
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);
                Light light = GetMainLight();
                float3 L = normalize(light.direction);

                // diffuse
                float3 diffuse = max(dot(N, L), 0.0);

                // ambient
                half3 ambient = light.color * 0.1; // 環境光の強さを調整するために0.1を掛ける

                // Specular
                float3 H = normalize(L + V);
                float shininess = 16.0;
                float specular = pow(max(dot(N, H), 0.0), shininess);

                // ambient Occlusion
                half ao = SAMPLE_TEXTURE2D(_AOMap, sampler_AOMap, IN.uvAOMap).r;
                ao = lerp(1.0, ao, _AOIntensity); // 1とAOの値をIntensityで補間

                half4 finalColor = baseColor;
                finalColor.rgb *= (diffuse + ambient) * ao + specular;
                finalColor.a = baseColor.a;
                return finalColor;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
