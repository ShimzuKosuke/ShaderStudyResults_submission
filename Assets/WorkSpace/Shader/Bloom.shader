Shader "Custom/PostProcess/Bloom"
{
	Properties
	{
		_Threshold("Threshold", Range(0,1)) = 1
		_ThresholdSoftness("Threshold Softness", Range(0,1)) = 0.1
		_BlurRadius("Blur Radius", Range(0,0.05)) = 0.01
	}

	SubShader
	{
		Tags { "RenderType"="Opaque" "RenderPipeline" = "UniversalPipeline" }
		LOD 100
		ZTest Always ZWrite Off Cull Off

		Pass
		{
			Name "Bloom"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment frag

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

			float _Threshold;
			float _ThresholdSoftness;
			float _BlurRadius;

			float Hash(float2 p)
			{
				return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
			}


			half4 frag(Varyings input) : SV_Target
			{
				float2 uv = input.texcoord;
				half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

				float4 brightColor = float4(0,0,0,1);

				// 輝度が閾値を超えた部分をぼかす
				int sampleCount = 16;
				float randomAngle = Hash(uv) * 6.28318530718; // ピクセルごとに異なる回転角を生成
				for(int i = 0; i < sampleCount; i++)
				{
					float angle = (i / (float)sampleCount) * 6.28318530718 + randomAngle;
					float2 sampleOffset = float2(cos(angle), sin(angle)) * _BlurRadius;

					half4 samplingColor = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + sampleOffset);
					half samplingLuminance = dot(samplingColor.rgb, float3(0.299, 0.587, 0.114));
					brightColor += samplingColor * smoothstep(_Threshold, _Threshold + _ThresholdSoftness, samplingLuminance);
				}
				brightColor /= sampleCount; // 中心+サンプル数で平均を取る
				// 「周囲からどれだけ光がにじんでくるか」を求めたいので、中心を除いたサンプル数で割ってcolorに加算する

				return color + brightColor;
			}
			ENDHLSL
		}
	}
}
