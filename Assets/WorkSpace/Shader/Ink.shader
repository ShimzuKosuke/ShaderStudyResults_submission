Shader "Custom/Ink"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [Texture2D] _NoiseTex("Noise Texture", 2D) = "white" {}
        [float] _InkColor("Ink Color", Color) = (0, 1, 0, 1)
        [float] _DamageValue("Damage Value", Range(0, 1)) = 0.5 // インクを表示する閾値
        [float] _ToonBrightness("Toon Brightness", Range(0, 2)) = 1.1
        [float] _AmbientColor("Ambient Color", Color) = (0.2, 0.2, 0.2, 1)
        [float] _Bands("Bands", Range(1, 10)) = 4
        [float] _ShadowColor("Shadow Color", Color) = (0.5, 0.5, 0.5, 1)
        [float] _Shininess("Shininess", Range(0, 1)) = 0.5
        [float] _RimPower("Rim Power", Range(0, 50)) = 10
        [float] _RimColor("Rim Color", Color) = (1, 1, 1)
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
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float3 worldPos   : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos    : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                half4 _InkColor;
                float _DamageValue;
                float _ToonBrightness;
                half4 _AmbientColor;
                half4 _SpecColor;
                float _Bands;
                half4 _ShadowColor;
                half _Shininess;
                float _RimPower;
                half3 _RimColor;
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
                //half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                //return color;

                Light mainLight = GetMainLight();
                float3 lightDir = mainLight.direction;
                float3 lightCol = mainLight.color;

                half4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                float3 N = normalize(IN.worldNormal);
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);
                half inkNoiseScale = 0.01f;

                // ノイズテクスチャのRチャンネルを使用してマスクを生成(0 or 1)
                // トライプラナーマッピング
                // 法線を絶対値にして、各軸方向の重みを計算
                half3 blendWeights = abs(N);
                // blendWeightsの各要素に対して合計で割る(正規化)
                blendWeights /= (blendWeights.x + blendWeights.y + blendWeights.z);

                // 各軸方向からそれぞれノイズをサンプリング
                half noiseYZ = SAMPLE_TEXTURE2D(_NoiseTex, sampler_BaseMap, IN.worldPos.yz * inkNoiseScale).r; // X方向の投影
                half noiseXZ = SAMPLE_TEXTURE2D(_NoiseTex, sampler_BaseMap, IN.worldPos.xz * inkNoiseScale).r; // Y方向の投影
                half noiseXY = SAMPLE_TEXTURE2D(_NoiseTex, sampler_BaseMap, IN.worldPos.xy * inkNoiseScale).r; // Z方向の投影

                // 重みでブレンド
                half noiseValue = noiseYZ * blendWeights.x + noiseXZ * blendWeights.y + noiseXY * blendWeights.z;

                half inkMask = step(noiseValue, _DamageValue); // ノイズ値が閾値以下なら1、それ以外は0

                // トゥーンシェーディング(インク付着部分を除く)
                {
                    // Diffse(係数)
                    float safeBands = max(_Bands, 1.0f);
                    float diff = saturate(dot(N, lightDir));
                    float toonDiff = floor(diff * safeBands) / safeBands; // 段階化
                    float brightest = 1.0f; // 最明部の明るさ
                    float darkest   = 0.4f; // 最暗部の明るさ
                    float toonDiffMapped = lerp(darkest, brightest, toonDiff); // 明るさ調整

                    // カラーシャドウを含めたDiffuse色の計算
                    float3 diffColor = lerp(_ShadowColor.rgb, lightCol, toonDiffMapped);

                    // Specular(係数)
                    float3 H = normalize(lightDir + V);
                    float3 spec = _SpecColor.rgb * pow(max(dot(N,H), 0.0), _Shininess);

                    // リムライト
                    float backLight = max(0, dot(N, -lightDir));
                    float rim = pow(saturate(1.0f - dot(N, V)), _RimPower) * backLight;
                    float3 finalRimColor = _RimColor.rgb * rim;

                    baseColor.rgb *= diffColor + _AmbientColor.rgb;
                    baseColor.rgb += spec + finalRimColor;
                }
                half4 finalColor = lerp(baseColor, _InkColor, inkMask);
                return finalColor;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
