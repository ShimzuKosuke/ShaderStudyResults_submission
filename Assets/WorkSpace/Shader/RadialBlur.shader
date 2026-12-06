Shader "Custom/PostProcess/RadialBlur"
{
    Properties
    {
        _BlurInner("Blur Inner", Range(0, 1))   = 0.3   // ブラーが効き始める距離
        _BlurOuter("Blur Outer", Range(0, 1.5)) = 0.75  // ブラーが完全に効く距離(以上なら最大強度)
        _Intensity("Intensity",  Range(0, 0.3)) = 0.15  // 強度
   }

    SubShader
    {
        Tags 
        { 
            "RenderType"="Opaque" 
            "RenderPipeline" = "UniversalPipeline" 
        }
        LOD 100
        ZTest Always 
        ZWrite Off 
        Cull Off

        Pass
        {
            Name "RadialBlur"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _BlurInner;
            float _BlurOuter;
            float _Intensity;

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float2 center = float2(0.5, 0.5);
                float dist = distance(center, uv);
                float2 centerVec = center - uv;

                float4 total = 0;
                int sampleCount = 8;
                float mask = smoothstep(_BlurInner, _BlurOuter, dist);
                for(int i = 0; i < sampleCount; i++)
                {
                    float t = (float)i / (float)sampleCount; // 進行割合
                    float2 offsetedUV = uv + (centerVec * (t * _Intensity)) * mask;
                    total += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, offsetedUV);
                }
                color = total / sampleCount;

                return color;
            }
            ENDHLSL
        }
    }
}