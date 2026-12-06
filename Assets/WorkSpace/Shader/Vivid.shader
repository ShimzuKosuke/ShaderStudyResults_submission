Shader "Custom/PostProcess/Vivid"
{
    Properties
    {
        _Intensity("Intensity", Range(1,3)) = 2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline" = "UniversalPipeline" }
        LOD 100
        ZTest Always ZWrite Off Cull Off

        Pass
        {
            Name "VividPass"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Intensity;

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float vivid = dot(color.rgb, half3(0.299, 0.587, 0.114));
                color.rgb = lerp(vivid.xxx, color.rgb,  _Intensity);

                return color;
            }
            ENDHLSL
        }
    }
}