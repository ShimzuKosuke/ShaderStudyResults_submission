Shader "Custom/PostProcess/FishEye"
{
    Properties
    {
        _Strength("Strength", Range(-1,1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline" = "UniversalPipeline" }
        LOD 100
        ZTest Always ZWrite Off Cull Off

        Pass
        {
            Name "FishEye"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Strength;

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 centeredUV = uv * 2.0 - 1.0;

                float r = length(centeredUV); // 計算しているピクセルと中心の距離
                float2 distortedUV = centeredUV * (1.0 + _Strength * r * r); // 歪みの計算
                
                float2 finalUV = distortedUV * 0.5 + 0.5; // -1~1から0~1

                if(finalUV.x < 0.0 || finalUV.x > 1.0 || finalUV.y < 0.0 || finalUV.y > 1.0)
                {
                    return half4(0, 0, 0, 1); // 黒で塗りつぶす
                }

                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, finalUV);

                return color;
            }
            ENDHLSL
        }
    }
}
