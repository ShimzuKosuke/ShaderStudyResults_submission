Shader "Custom/PostProcess/ColorSplash"
{
	Properties
	{
		_PickUpColor("Pick Up Color", Color) = (1,0,0,1)
		_Tolerance("Tolerance", Range(0,3)) = 0.1 // ピックアップカラーとの差の許容範囲(rgb)

		_Tolerance_r("Tolerance R", Range(0,1)) = 0.1 // ピックアップカラーとの差の許容範囲(r)
		_Tolerance_g("Tolerance G", Range(0,1)) = 0.1 // ピックアップカラーとの差の許容範囲(g)
		_Tolerance_b("Tolerance B", Range(0,1)) = 0.1 // ピックアップカラーとの差の許容範囲(b)
	}

	SubShader
	{
		Tags { "RenderType"="Opaque" "RenderPipeline" = "UniversalPipeline" }
		LOD 100
		ZTest Always ZWrite Off Cull Off

		Pass
		{
			Name "ColorSplash"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment frag

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

			float4 _PickUpColor;
			float _Tolerance;
			float _Tolerance_r;
			float _Tolerance_g;
			float _Tolerance_b;

			half4 frag(Varyings input) : SV_Target
			{
				float2 uv = input.texcoord;
				half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

				// ピックアップカラーとの差を計算
				float colorDistance = distance(color.rgb, _PickUpColor.rgb);

				float colorDistance_r = abs(color.r - _PickUpColor.r);
				float colorDistance_g = abs(color.g - _PickUpColor.g);
				float colorDistance_b = abs(color.b - _PickUpColor.b);

				// 許容範囲内であればそのままの色を返し、それ以外はグレースケールにする
				if (colorDistance > _Tolerance || colorDistance_r > _Tolerance_r || colorDistance_g > _Tolerance_g || colorDistance_b > _Tolerance_b)
				{
					float gray = dot(color.rgb, float3(0.299, 0.587, 0.114));
					color.rgb = float3(gray, gray, gray);
				}

				return color;
			}
			ENDHLSL
		}
	}
}
