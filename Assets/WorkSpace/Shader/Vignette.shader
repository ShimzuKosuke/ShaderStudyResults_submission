Shader "Custom/PostProcess/Vignette"
{   
    Properties
    {
        _VignetteColor("Vignette Color", Color) = (0, 0, 0, 1)
        _VignetteInner("Vignette Inner", Range(0, 1)) = 0.3     // ビネットが効き始める距離
        _VignetteOuter("Vignette Outer", Range(0, 1.5)) = 0.75  // ビネットが完全に効く距離(以上なら最大強度)
    }
    SubShader
    {
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        ENDHLSL

        Tags { "RenderType"="Opaque" }
        LOD 100
        ZWrite Off Cull Off
        Pass
        {
            Name "Vignette"

            HLSLPROGRAM
            
            #pragma vertex Vert
            #pragma fragment Frag

            float4 _VignetteColor;
            float _VignetteInner;
            float _VignetteOuter;

            float4 Frag (Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float4 color = SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv).rgba;

                float2 center = float2(0.5,0.5);
                float dist = distance(uv, center);

                // distがInner~Outerの範囲内なら0~1の倍率に変換し、範囲外なら0または1にする
                float vignette = smoothstep(_VignetteInner, _VignetteOuter, dist);

                color.rgb = lerp(color.rgb, _VignetteColor.rgb, vignette);
                return color;
            }
            
            ENDHLSL
        }
    }
}
