Shader "Custom/PostProcess/ChromaticAberration" // 色収差
{
    Properties
    {
        [float] _Offset("Offset", Range(0, 0.1)) = 0.05
        [float] _MaxOffsetScale("Max Offset Scale", Range(1, 3)) = 1.5
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline" = "UniversalPipeline" }
        LOD 100
        ZTest Always ZWrite Off Cull Off

        Pass
        {
            Name "ChromaticAberrationPass"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Offset;
            float _MaxOffsetScale;

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                half4 color;

                // 画面サイズ/中心座標を取得
                float screenWidth = _ScaledScreenParams.x;
                float screenHeight = _ScaledScreenParams.y;
                float2 screenCenter = float2(screenWidth * 0.5, screenHeight * 0.5);

                // 中心からの距離を計算
                float distanceFromCenter = distance(input.positionCS.xy, screenCenter);
                // 0~0.5の範囲を0~1に変換 
                float normalizedDistance = saturate(distanceFromCenter / (screenWidth * 0.5));
                // 距離に応じてオフセットを調整
                float2 adjustedOffset = float2(_Offset * lerp(0.0, _MaxOffsetScale, normalizedDistance), 0.0);

                color.r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + adjustedOffset).r;
                color.g = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).g;
                color.b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - adjustedOffset).b;
                color.a = 1.0;

                return color;
            }
            ENDHLSL
        }
    }
}
