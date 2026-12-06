// 学習用シェーダー2
// カメラと自身の距離が遠いほど透明になるシェーダー
Shader "Custom/TestShader1"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}

        // 完全透明になる距離
        _FadeDistance("Fade Distance", Float) = 10
    }

    SubShader
    {
        // ① Queueを"Transparent"にしないと半透明オブジェクトの描画順が正しくならない
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            // ① Blend命令: アルファブレンディングを有効化
            // Blend SrcAlpha OneMinusSrcAlpha = 一般的な半透明合成
            // 出力色 = (シェーダーの色 * alpha) + (背景色 * (1 - alpha))
            Blend SrcAlpha OneMinusSrcAlpha

            // ① アルファ値が小さいピクセルも深度バッファに書き込まないようにする
            ZWrite Off

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // C# → 頂点シェーダーへの入力構造体
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            // 頂点シェーダー → フラグメントシェーダーへの受け渡し構造体
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                // ③ ワールド空間座標をフラグメントシェーダーに渡す
                float3 positionWS : TEXCOORD1;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            // C# → シェーダーへの定数バッファ(グローバル変数)の宣言
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _FadeDistance; // ④ CBUFFERへの追加を忘れずに
            CBUFFER_END

            // 頂点シェーダー
            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                // ③ ワールド空間座標を計算してフラグメントシェーダーに渡す
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            // フラグメントシェーダー
            half4 frag(Varyings IN) : SV_Target
            {
                // ② _WorldSpaceCameraPos はUnity組み込み変数
                // CBUFFERに自分で定義する必要はない
                float dist = distance(_WorldSpaceCameraPos, IN.positionWS);

                // 距離を 0〜1 に正規化してアルファを計算
                // 近い(0) → alpha=1(不透明)  遠い(_FadeDistance以上) → alpha=0(透明)
                float alpha = saturate(1.0 - dist / _FadeDistance);

                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                color.a *= alpha; // 計算した透明度を適用
                return color;
            }
            ENDHLSL
        }
    }
}
