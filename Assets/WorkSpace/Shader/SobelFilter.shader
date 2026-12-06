	Shader "Custom/PostProcess/SobelFilter"
	{
		Properties
		{
			[float] _EdgeThreshold("Edge Threshold", Range(0.001, 1)) = 0.2
			[float] _SomeRange("Some Range", Range(0, 1)) = 0.1
			[Toggle] _IsAntialiasing("Is Antialiasing", Float) = 1
		}

		SubShader
		{
			Tags { "RenderType"="Opaque" "RenderPipeline" = "UniversalPipeline" }
			LOD 100
			ZTest Always ZWrite Off Cull Off

			Pass
			{
				Name "SobelFilter"
				HLSLPROGRAM
				#pragma vertex Vert
				#pragma fragment frag

				#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
				#include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

				float _EdgeThreshold;
				float _SomeRange;
				float _IsAntialiasing;

				half4 frag(Varyings input) : SV_Target
				{
					float2 uv = input.texcoord;
					float3x3 Gx = float3x3( -1, 0, 1, // X方向のエッジ検出用のカーネル
											-2, 0, 2,
											-1, 0, 1);
					float3x3 Gy = float3x3( 1, 2, 1,  // Y方向のエッジ検出用のカーネル 
											0, 0, 0,
											-1, -2, -1);
					
					float3 colors[3][3] = {
						{
							SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(-_BlitTexture_TexelSize.x, -_BlitTexture_TexelSize.y)).rgb,
							SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(0.0, -_BlitTexture_TexelSize.y)).rgb,
							SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(_BlitTexture_TexelSize.x, -_BlitTexture_TexelSize.y)).rgb
						},
						{
							SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(-_BlitTexture_TexelSize.x, 0.0)).rgb,
							SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(0.0, 0.0)).rgb,
							SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(_BlitTexture_TexelSize.x, 0.0)).rgb
						},
						{
							SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(-_BlitTexture_TexelSize.x, _BlitTexture_TexelSize.y)).rgb,
							SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(0.0, _BlitTexture_TexelSize.y)).rgb,
							SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(_BlitTexture_TexelSize.x, _BlitTexture_TexelSize.y)).rgb
						}
					};

					// colorsのグレースケール化
					float grayScaleColors[3][3];
					for(int i = 0; i < 3; i++)
					{
						for (int j = 0; j < 3; j++)
						{
							float gray = dot(colors[i][j].rgb, float3(0.299, 0.587, 0.114));
							grayScaleColors[i][j] = gray;
						}
					}

					// Sobelフィルタの適用
					float sumX = 0.0;
					float sumY = 0.0;
					for(int i = 0; i < 3; i++)
					{
						for (int j = 0; j < 3; j++)
						{
							sumX += grayScaleColors[i][j] * Gx[i][j];
							sumY += grayScaleColors[i][j] * Gy[i][j];
						}
					}

					float edge = length(float2(sumX, sumY));
					// アンチエイリアスの有無に応じてエッジの閾値処理を変更
					if(_IsAntialiasing > 0.5)
					{
						edge = smoothstep(_EdgeThreshold, _EdgeThreshold + _SomeRange, edge); 
					}
					else
					{
						edge = step(_EdgeThreshold, edge);
					}
					return half4(edge, edge, edge, 1.0);
				}
				ENDHLSL
			}
		}
	}
