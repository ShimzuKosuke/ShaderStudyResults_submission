Shader "Custom/BlurredUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        // uGUIのMask（ステンシル）およびRectMask2D対応用プロパティ
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0

        _Offset("Blur Offset", Range(0, 0.1)) = 0.025

        // パーリンノイズ ---------------------------------------------
        _WaveFrequency("Wave Frequency", Range(0, 1000)) = 100 // k
        _WaveOffset("Wave Offset", Range(0.001, 1)) = 0.001
        _WaveHeight("Wave Height", Range(0, 8)) = 8  // A
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        // uGUI Mask（ステンシルバッファ）設定
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "BlurredUI"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // uGUIのマスク・クリッピング用キーワード
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/WorkSpace/Shader/Common/MyShaderUtility.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float4 color        : COLOR;
                float2 uv           : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float4 color        : COLOR;
                float2 uv           : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float4 positionNDC  : TEXCOORD2;
                
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float4 _TextureSampleAdd;
                float4 _ClipRect;
                float _UIMaskSoftnessX;
                float _UIMaskSoftnessY;
                float _Offset;

                float _WaveFrequency;
                float _WaveOffset;
                float _WaveHeight;
            CBUFFER_END

            // RectMask2Dのソフトネス対応クリッピング計算関数
            float UnityGet2DClipping(in float2 position, in float4 clipRect)
            {
                float2 inside = step(clipRect.xy, position.xy) * step(position.xy, clipRect.zw);
                return inside.x * inside.y;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                OUT.worldPosition = IN.positionOS;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color * _Color;
                OUT.positionNDC = GetVertexPositionInputs(IN.positionOS).positionNDC;
                return OUT;
            }

            float4 frag(Varyings IN) : SV_Target
            {
                // テクスチャサンプリング（Alpha8フォント等への対応を含む）
                half4 texColor = (SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) + _TextureSampleAdd);
                
                float2 screenUV = IN.positionNDC.xy / IN.positionNDC.w;   
                screenUV += PerlinWaveNormal(IN.uv, _WaveFrequency, _WaveHeight, _WaveOffset).xz * 0.02;
                // グリッドサンプリング
                float4 total = float4(0,0,0,1);
                for(int y = -2; y < 3; y++)
                {
                    for(int x = -2; x < 3; x++)
                    {
                        float2 offsetedUV = screenUV + float2(x, y) * _Offset* 0.05;
                        total.rgb += SampleSceneColor(saturate(offsetedUV));
                    }
                }
                half4 finalColor = texColor * IN.color;
                finalColor.rgb *= total.rgb / 25.0;

                // RectMask2D によるクリッピング処理
                #ifdef UNITY_UI_CLIP_RECT
                    half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(IN.worldPosition.xy * 2.0 - _ClipRect.xy - _ClipRect.zw)) / max(float2(_UIMaskSoftnessX, _UIMaskSoftnessY), 0.0001));
                    finalColor.a *= m.x * m.y;
                #endif

                // Alpha Clipping 処理
                #ifdef UNITY_UI_ALPHACLIP
                    clip(finalColor.a - 0.001);
                #endif

                return finalColor;
            }
            ENDHLSL
        }
    }
}
