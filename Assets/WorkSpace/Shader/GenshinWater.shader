Shader "Custom/GenshinWater" // GenshinWater.shader
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}

        // 波の影響 -------------------------------------------------------------------
        _WaveFrequency("Wave Frequency", Range(0, 1000)) = 1000.0 // k
        _WaveHeight("Wave Height", Range(0, 1)) = 0.1  // A
        _WaveSpeed("Wave Speed", Range(0, 1)) = 0.05
        _FadeStart("Fade Start", Range(0, 1)) = 0.5
        _FadeEnd("Fade End", Range(0, 1)) = 1.0
        _WaveOffset("Wave Offset", Range(0.001, 1)) = 0.001

        // 透明度 ---------------------------------------------------------------------
        _AlphaThreshold("Alpha Threshold", Range(0, 1)) = 0.3

        // 反射 -----------------------------------------------------------------------
        _Roughness("Roughness", Range(0, 1)) = 0.5

        // スペキュラ ------------------------------------------------------------------
        _Shininess("Shininess", Range(0, 128)) = 32.0
        _SpecularColor("Specular Color", Color) = (1, 1, 1, 1)
        _SpecularIntensity("Specular Intensity", Range(0, 1)) = 1.0

        // シャドウマップ --------------------------------------------------------------
        _ShadowMapPower("Shadow Map Power", Range(0, 1)) = 0.7
        _CascadeBlendStart("Cascade Blend Start", Range(0, 1)) = 0.7
        _PCFOffset("PCF Offset", Range(1, 10)) = 1 // PCFでサンプリングする際に参照するテクセルのオフセット

    }

    SubShader
    {
        Tags
        { 
            "RenderType"     = "Transparent" 
            "Queue"          = "Transparent" 
            "RenderPipeline" = "UniversalPipeline" 
            "LightMode"      = "UniversalForward" 
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha // アルファブレンドを有効にする
            ZWrite Off

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            


            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            TEXTURE2D(_ShadowMap_0);
            TEXTURE2D(_ShadowMap_1);
            SAMPLER(sampler_BaseMap);

            float4x4 _LightViewProjMatrix_0; // ライトのビュー射影行列。シャドウマップを使う場合に必要
            float4x4 _LightViewProjMatrix_1;
            float4 _ShadowMapTexelSize;    // xy = 1テクセルのuvサイズ
            float _CustomShadowBias; // シャドウバイアス

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _AlphaThreshold;
                float _WaveFrequency;
                float _WaveHeight;
                float _Roughness;
                float _Shininess;   
                float4 _SpecularColor;
                float _SpecularIntensity;
                float _FadeStart;
                float _FadeEnd;
                float _WaveSpeed;
                float _WaveOffset;
                float _ShadowMapPower;
                float _CascadeBlendStart;
                float _PCFOffset;
            CBUFFER_END

            #include "Assets/WorkSpace/Shader/Common/MyShaderUtility.hlsl"
            #include "Assets/WorkSpace/Shader/Common/MyShadow.hlsl"

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 cosine_gradient(float x, half4 phase, half4 amp, half4 freq, half4 offset)
            {
                float TAU = 6.28318530718; // 2 * PI
                phase *= TAU;
                x *= TAU;

                return half4(
                    offset.r + amp.r * 0.5 * cos(x * freq.r + phase.r) + 0.5,
                    offset.g + amp.g * 0.5 * cos(x * freq.g + phase.g) + 0.5,
                    offset.b + amp.b * 0.5 * cos(x * freq.b + phase.b) + 0.5,
                    offset.a + amp.a * 0.5 * cos(x * freq.a + phase.a) + 0.5
                );
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;                    // クリップ空間 → スクリーン空間(0~1)
                float rawDepth = SampleSceneDepth(screenUV);                           // スクリーン空間の深度を取得
                float distCamToBackGround = LinearEyeDepth(rawDepth, _ZBufferParams);  // カメラから背景までの距離
                float distCamToWaterSurf = IN.screenPos.a;                             // カメラから水面までの距離
                float distBGToWaterSurf = distCamToBackGround - distCamToWaterSurf;    // 背景から水面までの距離

                float4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                // コサイングラデーション
                half4 phases      = half4(0.29, 0.47, 0.0,  0.0);
                half4 amplitudes  = half4(3.33, 0.28, 0.37, 0.0);
                half4 frequencies = half4(0.0,  0.61, 0.3,  0.0);
                half4 offsets     = half4(0.0,  0.0,  0.13, 0.0);
                color.rgb *= cosine_gradient(IN.uv.y, phases, amplitudes, frequencies, offsets);
                color.rgb = saturate(color.rgb);

                half3 N = normalize(IN.normalWS);
                half3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);

                // 2次元パーリンノイズ
                float2 waveUV = IN.uv - float2(0.0, _Time.y * _WaveSpeed);
                float height = Noise2D_Perlin(waveUV * _WaveFrequency); // 中心のサンプル
                float2 slope = float2(
                    (Noise2D_Perlin(waveUV * _WaveFrequency + float2(_WaveOffset, 0.0)) - height) / _WaveOffset, // x方向の傾き
                    (Noise2D_Perlin(waveUV * _WaveFrequency + float2(0.0, _WaveOffset)) - height) / _WaveOffset  // z方向の傾き
                ) * _WaveHeight;
                N = normalize(float3(-slope.x, 1.0, -slope.y));

                // Blinn-Phong
                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);
                half3 H = normalize(L + V);
                half specular = pow(max(dot(N, H), 0.0), _Shininess) * _SpecularColor.rgb * _SpecularIntensity;

                // アンチエイリアシング
                // float intensity = 15;
                // float3 unNormalizedV = _WorldSpaceCameraPos - IN.worldPos;
                // float waveInfluence = abs(ddy(length(unNormalizedV.xz))) * intensity;
                // float waveUVLength = 6.28318530718 * _WaveFrequency; // 2π * 周波数(k) = 波の周期の長さ(UV)
                // float ailiasingStartPoint = waveUVLength / 2.0;      // エイリアシングが出始めるvalueの目安
                // //_FadeStart = ailiasingStartPoint;
                // waveInfluence = 1.0 - smoothstep(_FadeStart, _FadeEnd, waveInfluence); // 反転して0〜1の範囲に収める(近いほど1, 遠いほど0)
                
                // sin(y)の傾きはcos(y)になる
                // sin(y * k + t)のkが2倍になると最大の傾きも2倍になる
                // sin(y * k + t)の傾きはk * cos(y * k + t)になる
                // 法線 = (0, 1, -z方向の傾き)を正規化して求める
                // _WaveHeight : 波の高さ
                // _WaveFrequency : 波の周波数
                // dzの最大値を_WaveHeight * _WaveFrequencyとして、最大値を0.3にしたい場合は_WaveHeightを0.02, _WaveFrequencyを15.0に設定する
                //float dz = _WaveHeight * _WaveFrequency * cos(IN.uv.y * _WaveFrequency + _Time.y);
                // sin(IN.uv.y * 15.0 + _Time.y)のz方向の傾きを求める(微分)
                //dz *= waveInfluence; // 波の高さにカメラ視点の影響を加算
                //N = normalize(float3(0.0, 1.0, -dz));
                
                // 波の影響を法線に加算
                half3 R = reflect(-V, N);
                // URPの環境反射を取得(引数: 反射ベクトル, ラフネス, オクルージョン)
                half3 refColor = GlossyEnvironmentReflection(R, IN.worldPos, _Roughness, 1.0, screenUV);
                // フレネル反射率の計算(Schlickの近似 : 水のF0はおよそ0.02)
                half NdotV = saturate(dot(N, V));
                half fresnel = 0.02 + (1.0 - 0.02) * pow(1.0 - NdotV, 5.0);

                // シャドウマップ
                float edgeFactor = 0.0f;
                float shadow = ComputeShadow(IN, 0.0f, edgeFactor);
                if (edgeFactor > 0.0f)
                {
                    float dummy = 0.0f;
                    float farShadow = ComputeShadow(IN, 1.0f, dummy);
                    shadow = lerp(shadow, farShadow, edgeFactor);
                }

                color.rgb = (lerp(color.rgb, refColor, fresnel) + specular) * shadow;
                color.a = lerp(0.0, 1.0, saturate(distBGToWaterSurf / _AlphaThreshold));

                return color;
            }

            ENDHLSL
        }
    }
}
