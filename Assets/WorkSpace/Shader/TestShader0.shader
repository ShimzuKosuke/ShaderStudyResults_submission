// 学習用シェーダー
// ① シェーダー名(Unityのマテリアル選択画面に表示される)
Shader "Custom/TestShader0"
{
    // ② Inspectorで設定できるパラメーターの定義
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}

        // グラデーションの高さ範囲
        _HeightMin("Height Min", Float) = 0
        _HeightMax("Height Max", Float) = 2

        // 下部・上部の色
        _ColorBottom("Color Bottom", Color) = (0,0,1,1)
        _ColorTop("Color Top", Color) = (1,0,0,1)

        // シャドウマップ
        _ShadowMapPower("Shadow Map Power", Range(0, 1)) = 0.7
        _CascadeBlendStart("Cascade Blend Start", Range(0, 1)) = 0.7
        _PCFOffset("PCF Offset", Range(1, 10)) = 1
    }

    SubShader
    {
        // ③ レンダリング設定(URP用)
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            // URPのライト情報を受け取るためのタグ
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM

            // ④ どの関数が頂点/フラグメントシェーダーかを指定
            #pragma vertex vert
            #pragma fragment frag

            // ⑤ URPの共通ライブラリをインクルード
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // URPのライティングライブラリ(GetMainLight()等の関数が使える)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4x4 _LightViewProjMatrix; // ライトのビュー射影行列。シャドウマップを使う場合に必要。


            // ⑥ 頂点シェーダーへの入力構造体(CPUからのデータ受け取り用)
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL; // オブジェクト空間の法線ベクトル
            };
            
            // ⑦ 頂点シェーダーからフラグメントシェーダーへの受け渡し構造体
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float worldY : TEXCOORD1; // ワールドY座標をフラグメントシェーダーに渡す
                float3 normalWS : TEXCOORD2; // ワールド空間の法線ベクトルをフラグメントシェーダーに渡す
                float3 worldPos : TEXCOORD3; // ワールド空間の座標をフラグメントシェーダーに渡す
            };

            float4x4 _LightViewProjMatrix_0; // ライトのビュー射影行列。シャドウマップを使う場合に必要
            float4x4 _LightViewProjMatrix_1;
            float4 _ShadowMapTexelSize;    // xy = 1テクセルのuvサイズ
            float _CustomShadowBias; // シャドウバイアス

            // ⑧ シェーダーで使用するテクスチャと定数バッファ(サンプラー)の宣言
            TEXTURE2D(_BaseMap);
            TEXTURE2D(_ShadowMap_0);
            TEXTURE2D(_ShadowMap_1);
            SAMPLER(sampler_BaseMap);
            SAMPLER(sampler_ShadowMap);

            // ⑨ マテリアルごとに変わるパラメーターの定義(GPUへ送るためのバッファ)
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST; // テクスチャのタイリング/オフセット
                float _HeightMin;
                float _HeightMax;
                half4 _ColorBottom;
                half4 _ColorTop;
                float _ShadowMapPower; // シャドウマップの強さ
                float _CascadeBlendStart; // カスケードのブレンド開始位置
                float _PCFOffset; // PCFでサンプリングする際に参照するテクセルのオフセット  
            CBUFFER_END

            #include "Common/MyShadow.hlsl"

            // ⑩ 頂点シェーダー
            Varyings vert(Attributes IN)
            {
                // ここが座標変換の核心
                // IN.positionOS = オブジェクト空間の座標(CPUから受け取る)
                // TransformObjectToHClip() = Object → World → View → Clip　を一括で変換
                // OUT.positionHCS = クリップ空間の座標(GPUが画面描画に使用する)
                Varyings OUT;

                // オブジェクト空間 → ワールド空間 → クリップ空間と二段階で変換
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.worldPos);

                // ワールドY座標を次のシェーダーに渡す
                OUT.worldY = OUT.worldPos.y;

                // 法線もオブジェクト空間 → ワールド空間へ変換
                // 座標と同じ行列は使えない(法線専用の変換関数が必要)
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);

                // UV座標にテクスチャのタイリング/オフセットを適用
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);

                return OUT;
            }

            // ⑪ フラグメントシェーダー(: SV_Target = 画面に出力する色)
            half4 frag(Varyings IN) : SV_Target
            {
                float edgeFactor = 0.0f;
                float shadow = ComputeShadow(IN, 0.0f, edgeFactor);
                if (edgeFactor > 0.0f)
                {
                    float dummy = 0.0f;
                    float farShadow = ComputeShadow(IN, 1.0f, dummy);
                    shadow = lerp(shadow, farShadow, edgeFactor);
                }

                half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                float t = saturate((IN.worldY - _HeightMin) / (_HeightMax - _HeightMin));

                half4 heightColor = lerp(_ColorBottom, _ColorTop, t);

                half4 color = (texColor * heightColor) * shadow;
                return color;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
