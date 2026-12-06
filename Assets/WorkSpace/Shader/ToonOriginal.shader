Shader "Custom/ToonOriginal"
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
        [float] _SpecCorrection("SpecCorrection", float) = 0.25 
        [float] _ToonBrightness("Toon Brightness", Range(0, 2)) = 1.1
        [float] _AmbientColor("Ambient Color", Color) = (0.2, 0.2, 0.2, 1)
        [float] _SpecularColor("Specular Color", Color) = (1.0, 1.0, 1.0, 1)
        [float] _Bands("Bands", Range(1, 10)) = 4
        [float] _ShadowColor("Shadow Color", Color) = (0.5, 0.5, 0.5, 1)
        [float] _Shininess("Shininess", Range(0, 1)) = 0.5
        [float] _RimPower("Rim Power", Range(0, 200)) = 50
        [float] _RimColor("Rim Color", Color) = (1, 1,  1, 1)

        [float] _OutlineColor("Outline Color", Color) = (0, 0, 0, 1)
        [float] _OutlineWidth("Outline Width", Range(0, 10)) = 0.01


        [float] _ShadowMapPower("Shadow Map Power", Range(0, 1)) = 0.7
        [float] _CascadeBlendStart("Cascade Blend Start", Range(0, 1)) = 0.7
        [float] _PCFOffset("PCF Offset", Range(1, 10)) = 1 // PCFでサンプリングする際に参照するテクセルのオフセット

        [float] _AOPower("AO Power", Range(0, 1)) = 1 // デバッグ用

        _XRayColor("XRay Color", Color) = (1, 0, 0, 1) // XRAY_PASSで使用

    }
        // _SpecCorrectionは、SpecMap未割り当てパーツ用の基礎スペキュラ強度。マテリアル固有の値のためUI非公開
        // 未割当の場合に使われるテクスチャがblack(0,0,0)だとスペキュラが効かないので、white(1,1,1)とした上で計算結果に
        // この値を乗算することで実質的なSpecMaskの代わりとして使う。スペキュラマップありは1、なしは0.02などの微弱な値にする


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

        // メインの描画パス -----------------------------------------------------------------------------------------------------
        Pass
        {
            Name"ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual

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
                float4 tangentOS  : TANGENT; // xyz=方向 / w=接線空間の法線の向き(handedness,-1~1)
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS  : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float3 worldNormal  : TEXCOORD1;
                float3 worldPos     : TEXCOORD2;
                float4 worldTangent : TEXCOORD3;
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

            float4x4 _LightViewProjMatrix_0; // ライトのビュー射影行列。シャドウマップを使う場合に必要
            float4x4 _LightViewProjMatrix_1;
            float4 _ShadowMapTexelSize;    // xy = 1テクセルのuvサイズ
            float _CustomShadowBias; // シャドウバイアス

            // cbufferに相当。
            // cbuffer Xxx : register(bN) {...} ではなく、
            // 以下のようにブロックで囲むことで、Unityのマテリアルプロパティとして扱えるようになる。
            // half4 : float4の半精度版。float4よりもメモリ使用量が少ない。
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _ToonBrightness;
                half4 _AmbientColor;
                half4 _SpecularColor;
                float _Bands;
                half4 _ShadowColor;
                half _Shininess;
                float _RimPower;
                half3 _RimColor;
                float _SpecCorrection;
                // アウトライン
                half4 _OutlineColor;
                float _OutlineWidth;

                // シャドウマップ
                float _ShadowMapPower;
                float _CascadeBlendStart;
                float _PCFOffset;

                float _AOPower; 
            CBUFFER_END

            #include "Common/MyShadow.hlsl"


            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS); // Worldマトリクスを自前で持たなくてよい
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);    // Worldマトリクスを自前で持たなくてよい
                OUT.worldTangent = float4(TransformObjectToWorldDir(IN.tangentOS), IN.tangentOS.w);  // Worldマトリクスを自前で持たなくてよい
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

                // Diffse(係数)
                float safeBands = max(_Bands, 1.0f);
                float diff = saturate(dot(N, lightDir));
                diff *= shadow;
                float toonDiff = floor(diff * safeBands) / safeBands; // 段階化
                float brightest = 1.0f; // 最明部の明るさ
                float darkest   = 0.4f; // 最暗部の明るさ
                float toonDiffMapped = lerp(darkest, brightest, toonDiff); // 明るさ調整

                // カラーシャドウを含めたDiffuse色の計算
                float3 diffColor = lerp(_ShadowColor.rgb, lightCol, toonDiffMapped);

                // Specular(係数)
                float3 H = normalize(lightDir + V);
                float specMask = SAMPLE_TEXTURE2D(_SpecMap, sampler_SpecMap, IN.uv).r;
                float3 spec = _SpecularColor.rgb * pow(max(dot(N,H), 0.0), _Shininess) * specMask * _SpecCorrection;

                // リムライト
                float rimMask = SAMPLE_TEXTURE2D(_RimMap, sampler_RimMap, IN.uv).r;
                float backLight = max(0, dot(N, -lightDir));
                float rim = pow(saturate(1.0f - dot(N, V)), _RimPower) * backLight;
                float3 finalRimColor = _RimColor.rgb * rim * rimMask;

                // 環境マップ
                float3 viewNormal = TransformWorldToViewDir(N, true); // 法線をビュー空間に変換
                float2 envUV = viewNormal.xy * 0.5 + 0.5;             // -1 ~ 1の範囲を0~1に変換
                float3 envColor = SAMPLE_TEXTURE2D(_EnvMap, sampler_EnvMap, envUV).rgb;

                // アンビエントオクルージョン
                float sampledAo = SAMPLE_TEXTURE2D(_AOMap, sampler_AOMap, IN.uv).r;

                // デバッグ用にパワーを調整できるようにする(AOPowerが高いほどAOの影響が強くなる)
                float ao = lerp(1.0, sampledAo, _AOPower); 

                diffColor *= ao;     // AOをDiffuseに反映

                baseColor.rgb *= diffColor + (_AmbientColor.rgb * ao);
                baseColor.rgb += spec * shadow + finalRimColor + envColor;
                return baseColor;
            }
            ENDHLSL
        }

        // アウトライン描画パス -----------------------------------------------------------------------------------------------------
        Pass
        {
            Name "ToonOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual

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
                float _RimPower;
                half3 _RimColor;
                float _SpecCorrection;
                // アウトライン
                half4 _OutlineColor;
                float _OutlineWidth;

                float _AOPower; 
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
