Shader "Custom/ToonHair"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [Texture2D] _SpecMap("Specular Mask", 2D) = "white" {}
        [Texture2D] _NormalMap("Normal Map", 2D) = "bump" {}
        [Texture2D] _RimMap("Rim Mask", 2D) = "white" {}
        [Texture2D] _EnvMap("Environment Map", 2D) = "black" {}
        [Texture2D] _AOMap("Ambient Occlusion", 2D) = "white" {}
        [float] _ToonBrightness("Toon Brightness", Range(0, 2)) = 1.1
        [float] _AmbientColor("Ambient Color", Color) = (0.2, 0.2, 0.2, 1)
        [float] _Bands("Bands", Range(1, 10)) = 4
        [float] _ShadowColor("Shadow Color", Color) = (0.5, 0.5, 0.5, 1)
        [float] _SpecularColor("Specular Color", Color) = (1,1,1,1)
        [float] _Shininess("Shininess", Range(0, 1)) = 0.5
        [float] _SpecCorrection("Spec Correction (per-material, no UI)", Range(0, 1)) = 1
        [float] _RimPower("Rim Power", Range(0, 50)) = 10
        [float] _RimColor("Rim Color", Color) = (1, 1, 1)

        // Kajiya-Kay 異方性ハイライト（髪専用）
        [float] _HairSpecColor("Hair Specular Color", Color) = (1, 1, 1, 1)
        [float] _HairShininess("Hair Shininess", Range(1, 200)) = 80

        // 2本目のハイライト
        [float] _SecondarySpecColor("Secondary Hair Specular Color", Color) = (1, 1, 1, 1)
        [float] _SecondaryShininess("Secondary Hair Shininess", Range(0, 100)) = 80
        [float] _SecondaryShift("Secondary Hair Shift", Range(-1, 1)) = 0.5
        [float] _SecondaryHighlightPower("Secondary Hair Highlight Power", Range(0, 1)) = 1
        [float] _SecondaryHighlightEdge("Secondary Hair Edge", Range(0.01, 1)) = 0.4

        // アウトライン
        [float] _OutlineColor("Outline Color", Color) = (0, 0, 0, 1)
        [float] _CascadeSplit("Cascade Split", Range(0, 50)) = 3

        // シャドウマップ
        [float] _ShadowMapPower("Shadow Map Power", Range(0, 1)) = 0.7
        [float] _CascadeBlendStart("Cascade Blend Start", Range(0, 1)) = 0.7
        [float] _PCFOffset("PCF Offset", Range(1, 10)) = 1 // PCFでサンプリングする際に参照するテクセルのオフセット

        [float] _AOPower("AO Power", Range(0, 1)) = 1 // デバッグ用

        _XRayColor("XRay Color", Color) = (1, 0, 0, 1) // XRAY_PASSで使用
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Opaque" 
            "RenderPipeline" = "UniversalPipeline" 

            "Queue" = "Geometry+1"
            "LightMode" = "UniversalForward"
        }

        //UsePass "Custom/XRayCommon/XRAY_PASS" // 壁裏表示パス

        // メインの描画パス
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;   // xyz=方向, w=handedness（ToonOriginalから追加）
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS  : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float3 worldNormal  : TEXCOORD1;
                float3 worldPos     : TEXCOORD2;
                float4 worldTangent : TEXCOORD3;   // 追加。w成分にhandednessをそのまま保持
            };

            TEXTURE2D(_BaseMap);
            TEXTURE2D(_SpecMap);
            TEXTURE2D(_NormalMap);
            TEXTURE2D(_RimMap);
            TEXTURE2D(_EnvMap);
            TEXTURE2D(_AOMap);
            TEXTURE2D(_ShadowMap_0);
            TEXTURE2D(_ShadowMap_1);
            SAMPLER(sampler_BaseMap);
            SAMPLER(sampler_SpecMap);
            SAMPLER(sampler_NormalMap);
            SAMPLER(sampler_RimMap);
            SAMPLER(sampler_EnvMap);
            SAMPLER(sampler_AOMap);


            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _ToonBrightness;
                half4 _AmbientColor;
                half4 _SpecularColor;
                float _Bands;
                half4 _ShadowColor;
                half _Shininess;
                float _SpecCorrection; // SpecMap未割り当てパーツ用の基礎スペキュラ強度。マテリアル固有の値のためUI非公開
                float _RimPower;
                half3 _RimColor;
                half4 _HairSpecColor;
                float _HairShininess;
                half4 _SecondarySpecColor;
                float _SecondaryShift;
                float _SecondaryShininess;
                float _SecondaryHighlightEdge;
                half4 _OutlineColor;
                float _OutlineWidth;
                float _ShadowMapPower;
                float _CascadeBlendStart;
                float _PCFOffset;
                float _AOPower;

                float _SecondaryHighlightPower; // デバッグ用
            CBUFFER_END

            float4x4 _LightViewProjMatrix_0; // ライトのビュー射影行列。シャドウマップを使う場合に必要
            float4x4 _LightViewProjMatrix_1; // ライトのビュー射影行列。シャドウマップを使う場合に必要
            float4 _ShadowMapTexelSize;    // xy = 1テクセルのuvサイズ
            float _CustomShadowBias; // シャドウバイアス
            
            
            #include "Common/MyShadow.hlsl"

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.worldTangent = float4(TransformObjectToWorldDir(IN.tangentOS.xyz), IN.tangentOS.w);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // まず近景(カスケード0)で、lightNDC, shadowUVのマップの端への近さを計算する
                float edgeFactor = 0.0f;
                float shadow = ComputeShadow(IN, 0.0f, edgeFactor);
                // edgeFactorが0以上なら端に近いか範囲外なので、遠景(カスケード1)のシャドウも計算してlerpする
                // 完全に遠景であればedgeFactor=1.0なので、遠景のシャドウ値がそのまま使われる
                if (edgeFactor > 0.0f)
                {
                    float dummy = 0.0f;
                    float farShadow = ComputeShadow(IN, 1.0f, dummy);
                    shadow = lerp(shadow, farShadow, edgeFactor);
                }
                //return half4(shadow, shadow, shadow, 1.0f);

                float3 WN = normalize(IN.worldNormal);
                float4 T = float4(normalize(IN.worldTangent.xyz), IN.worldTangent.w);
                T.xyz = normalize(T.xyz - WN * dot(WN, T.xyz)); // T.xyzを、Nに対して直交する成分だけにする
                float3 B = normalize(cross(WN, T.xyz) * T.w);   // 接線空間の法線を求める
                float3x3 TBN = float3x3(T.xyz, B, WN);          // 接線空間のTBN行列を作る
                float3 normalMap = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, IN.uv).xyz * 2.0f - 1.0f; // 法線マップの値を[-1,1]に変換
                float3 N = normalize(mul(normalMap, TBN));      // 接線空間の法線をワールド空間に変換

                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);
                Light mainLight = GetMainLight();
                float3 lightDir = mainLight.direction;
                float3 lightCol = mainLight.color;

                float4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor * _ToonBrightness;

                if(baseColor.w < 0.01f) discard;

                // Diffuse(係数)
                float safeBands = max(_Bands, 1.0f);
                float diff = saturate(dot(N, lightDir));
                diff *= shadow;
                float toonDiff = floor(diff * safeBands) / safeBands;
                float brightest = 1.0f;
                float darkest   = 0.4f;
                float toonDiffMapped = lerp(darkest, brightest, toonDiff);
                float3 diffColor = lerp(_ShadowColor.rgb, lightCol, toonDiffMapped);

                // Specular(等方性)
                float3 H = normalize(lightDir + V);
                float specMask = SAMPLE_TEXTURE2D(_SpecMap, sampler_SpecMap, IN.uv).r;
                float3 spec = _SpecularColor.rgb * pow(max(dot(N,H), 0.0), _Shininess) * specMask * _SpecCorrection;

                // Kajiya-Kay 異方性ハイライト(髪)
                float3 T1 = normalize(IN.worldTangent.xyz);
                float TdotH = dot(T1, H);
                float sinTH = sqrt(saturate(1.0 - TdotH * TdotH)); // 1 - cos^2(TH) = sin^2(TH)
                float3 hairSpec1 = _HairSpecColor.rgb * pow(sinTH, _HairShininess);

                // 2本目(Tangentを従法線方向にずらして計算)
                float3 T2 = normalize(T.xyz  * cos(_SecondaryShift) + B * sin(_SecondaryShift));
                float T2dotH = dot(T2, H);
                float sinT2H = sqrt(saturate(1.0 - T2dotH * T2dotH));
                // 境界を滑らかにする
                float softSinT2H = smoothstep(_SecondaryHighlightEdge, 1.0, sinT2H);
                float3 hairSpec2 = _SecondarySpecColor.rgb * pow(softSinT2H, _SecondaryShininess);

                float3 hairSpec = hairSpec1 + (hairSpec2 * _SecondaryHighlightPower);

                // リムライト
                float rimMask = SAMPLE_TEXTURE2D(_RimMap, sampler_RimMap, IN.uv).r;
                float backLight = max(0, dot(N, -lightDir));
                float rim = pow(saturate(1.0f - dot(N, V)), _RimPower) * backLight;
                float3 finalRimColor = _RimColor.rgb * rim * rimMask;

                // 環境マップ反射
                float3 viewNormal = TransformWorldToViewDir(N, true);
                float2 envUV = viewNormal.xy * 0.5 + 0.5;
                float3 envColor = SAMPLE_TEXTURE2D(_EnvMap, sampler_EnvMap, envUV).rgb;

                // アンビエントオクルージョン
                float ao = SAMPLE_TEXTURE2D(_AOMap, sampler_AOMap, IN.uv).r;
                ao *= _AOPower; // デバッグ用

                baseColor.rgb *= diffColor + (_AmbientColor.rgb * ao);
                baseColor.rgb += (spec + hairSpec) * shadow + finalRimColor + envColor;
                return baseColor;
            }
            ENDHLSL
        }

        
        // アウトライン描画パス
        Pass
        {
            Name "ToonOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest Less // 深度が誤差含め同じ場合は描画しない。これにより、アウトラインが重なった部分は描画されない
            //Offset 1, 1 // Z-fightingを避けるために、アウトラインの深度を少しだけ奥にずらす(不要そうなのでいったんコメントアウト)

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            // CBUFFERは全ての描画パスで同じ構成である必要がある
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _ToonBrightness;
                half4 _AmbientColor;
                half4 _SpecularColor;
                float _Bands;
                half4 _ShadowColor;
                half _Shininess;
                float _SpecCorrection; // SpecMap未割り当てパーツ用の基礎スペキュラ強度。マテリアル固有の値のためUI非公開
                float _RimPower;
                half3 _RimColor;
                half4 _HairSpecColor;
                float _HairShininess;
                half4 _SecondarySpecColor;
                float _SecondaryShininess;
                float _SecondaryShift;
                float _SecondaryHighlightEdge;
                half4 _OutlineColor;
                float _OutlineWidth;
                float _AOPower;

                float _SecondaryHighlightPower; // デバッグ用
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                float3 worldPos = TransformObjectToWorld(IN.positionOS.xyz);

                float3 offset = worldNormal * _OutlineWidth * 0.01; // インスペクターから幅を調整しやすいようにさらに小さい値にする
                OUT.positionHCS = TransformWorldToHClip(worldPos + offset);

                return OUT;
            }



            half4 frag(Varyings IN) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }

    }
}