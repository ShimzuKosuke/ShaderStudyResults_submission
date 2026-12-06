// 学習用シェーダー3
// これまで学んだ内容の総復習サンプル
// ・ランバート反射によるライティング
// ・時間による色のアニメーション
// ・カメラ距離によるフェードアウト(透明)
Shader "Custom/TestShader2"
{
	Properties
	{
		[MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
		[MainTexture] _BaseMap("Base Map", 2D) = "white" {}

		// 環境光の強さ
		_AmbientStrength("Ambient Strength", Range(0, 1)) = 0.15

		// 時間アニメーションの速度
		_PulseSpeed("Pulse Speed", Float) = 1.0

		// フェードアウトの距離設定
		_FadeStart("Fade Start Distance", Float) = 5.0
		_FadeEnd("Fade End Distance", Float) = 15.0
	}

	SubShader
	{
		// 透明描画の3点セット
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

		Pass
		{
			Tags { "LightMode" = "UniversalForward" }

			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off

			HLSLPROGRAM

			#pragma vertex vert
			#pragma fragment frag

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

			// CPU → 頂点シェーダーへの入力構造体
			struct Attributes
			{
				float4 positionOS : POSITION;
				float2 uv         : TEXCOORD0;
				float3 normalOS   : NORMAL;      // ランバート反射に必要
			};

			// 頂点シェーダー → フラグメントシェーダーへの受け渡し構造体
			struct Varyings
			{
				float4 positionHCS : SV_POSITION;
				float2 uv          : TEXCOORD0;
				float3 normalWS    : TEXCOORD1;  // ワールド空間の法線(ランバート反射用)
				float3 positionWS  : TEXCOORD2;  // ワールド空間の座標(カメラ距離計算用)
			};

			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);

			CBUFFER_START(UnityPerMaterial)
				half4 _BaseColor;
				float4 _BaseMap_ST;
				float _AmbientStrength;
				float _PulseSpeed;
				float _FadeStart;
				float _FadeEnd;
			CBUFFER_END

			// 頂点シェーダー
			Varyings vert(Attributes IN)
			{
				Varyings OUT;

				// オブジェクト空間 → ワールド空間 → クリップ空間
				OUT.positionWS  = TransformObjectToWorld(IN.positionOS.xyz);
				OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);

				// 法線をオブジェクト空間 → ワールド空間へ変換(法線専用関数を使う)
				OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);

				OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
				return OUT;
			}

			// フラグメントシェーダー
			half4 frag(Varyings IN) : SV_Target
			{
				// -------------------------------------------------------
				// ① テクスチャサンプリング
				// -------------------------------------------------------
				half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);

				// -------------------------------------------------------
				// ② ランバート反射によるライティング
				// -------------------------------------------------------
				Light mainLight = GetMainLight();

				// 補間でズレた法線を正規化してからdot()に使う
				float3 normalWS = normalize(IN.normalWS);

				// 明るさ = max(0, dot(法線, ライト方向))
				float lambert = max(0.0, dot(normalWS, mainLight.direction));

				// 環境光 + ランバート反射
				float3 lighting = mainLight.color * lambert + _AmbientStrength;

				// -------------------------------------------------------
				// ③ _Time.y を使った輝度の脈動アニメーション
				//    sin()で-1~1に振動 → *0.5+0.5で0~1に変換
				// -------------------------------------------------------
				float pulse = sin(_Time.y * _PulseSpeed) * 0.5 + 0.5;

				// -------------------------------------------------------
				// ④ カメラ距離によるフェードアウト
				//    FadeStart以内: 完全不透明 / FadeEnd以降: 完全透明
				// -------------------------------------------------------
				float dist  = distance(_WorldSpaceCameraPos, IN.positionWS);
				float alpha = 1.0 - saturate((dist - _FadeStart) / (_FadeEnd - _FadeStart));

				// -------------------------------------------------------
				// ⑤ すべてを合成して出力
				// -------------------------------------------------------
				half4 color = texColor * _BaseColor;
				color.rgb *= lighting;          // ライティングを適用
				color.rgb *= (0.7 + pulse * 0.3); // 輝度を 0.7~1.0 の範囲で脈動
				color.a   *= alpha;             // 距離フェードを適用

				return color;
			}
			ENDHLSL
		}
	}

	Fallback "Universal Render Pipeline/Lit"
}
