Shader "Custom/PostProcess/DepthOfField"
{
	Properties
	{
		_FocusDistance("Focus Distance", Range(0,20)) = 5
		_FocusRange("Focus Range", Range(0,20)) = 2		 // フォーカスが合っていると見なす範囲の半径
		_BlurRadius("Blur Radius", Range(0,0.05)) = 0.01 // 最大ぼかし量
		_DeadZone("Dead Zone", Range(0,10)) = 5			 // ピントの近くはボケないようにする範囲
	}

	SubShader
	{
		Tags { "RenderType"="Transparent" "RenderPipeline" = "UniversalPipeline" }
		LOD 100
		ZTest Always ZWrite Off Cull Off

		Pass
		{
			Name "DepthOfField"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment frag

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

			float _FocusDistance;
			float _FocusRange;
			float _BlurRadius;
			float _DeadZone;

			float Hash(float2 p)
			{
				return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
			}

		 	half4 frag(Varyings input) : SV_Target
		 	{
		 		float2 uv = input.texcoord;

		 		float rawDepth = SampleSceneDepth(uv);	
		 		
		 		// 実際のスケールに変換して距離として扱えるようにする
		 		float linearDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
				float linear01Depth = Linear01Depth(rawDepth, _ZBufferParams);
 
		 		// Circle of Confusion(錯乱円) : ピントからどれだけ離れているか
		 		float coc = abs(linearDepth - _FocusDistance);
				coc = max(0, coc - _DeadZone);
				float blurAmount = saturate(coc / max(_FocusRange, 0.0001));
		 		blurAmount = blurAmount * blurAmount; // ボケはじめを緩やかにする
 
		 		half4 blurredColor = 0;
				float coc_sampleTotal = 0; // 色の重み合計
		 		int sampleCount = 16;
		 		float randomAngle = Hash(uv) * 6.28318530718; // ピクセルごとに異なる回転角を生成

				// ピントが合っている場合はぼかしが不要なので、リングサンプリングせずにそのまま返す
				if(coc < 0.0001) return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv); 
 
		 		for (int i = 0; i < sampleCount; i++)
		 		{
		 			float angle = (i / (float)sampleCount) * 6.28318530718 + randomAngle;
		 			float2 sampleOffset = float2(cos(angle), sin(angle)) * _BlurRadius * blurAmount;

					// 各点の深度を取り、ピントからの距離を色の重みとして使う
					float linearDepth_sample = LinearEyeDepth(SampleSceneDepth(uv + sampleOffset), _ZBufferParams);
					float coc_sample = abs(linearDepth_sample - _FocusDistance);
					coc_sample = max(0, coc_sample - _DeadZone);

					coc_sampleTotal += coc_sample;
					
					half4 sampleColor = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + sampleOffset);

					// ピントから離れているほど色の寄与が大きくなり、ピントから近いほど寄与が小さくなるようにする
					// これにより、背景とピントが合っているオブジェクトの境界で、背景の色にピントが合っているオブジェクトの色が滲まないようにする
		 			blurredColor += sampleColor * coc_sample;
		 		}

				// coc_sampleTotalが低すぎた場合は、ぼかしを適用せずに元の色を返す(リングサンプリングで寄与が小さいピクセルが多かった場合の対策)
				float threshold = _FocusRange * 0.05f; 
				if(coc_sampleTotal < threshold)
				{
					return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv); 
				}
				else
				{
		 			blurredColor /= max(coc_sampleTotal, 0.0001);
				}
 
				// デバッグ用 : 深度を可視化する
				//return half4(linear01Depth, linear01Depth, linear01Depth, 1.0);
				return blurredColor;
		 	}
			ENDHLSL
		}
	}
}