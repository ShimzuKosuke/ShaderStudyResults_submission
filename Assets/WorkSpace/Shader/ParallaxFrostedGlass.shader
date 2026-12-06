Shader "Custom/ParallaxFrostedGlass"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)

        // パーリンノイズ ---------------------------------------------
        _WaveFrequency("Wave Frequency", Range(0, 1000)) = 100 // k
        _WaveOffset("Wave Offset", Range(0.001, 1)) = 0.001
        _WaveHeight("Wave Height", Range(0, 8)) = 8  // A

        // ブラー ----------------------------------------------------
        _Offset("Offset", Range(0, 0.5)) = 0

        // パララックス -----------------------------------------------
        [MainTexture] _ParallaxTexture("Parallax Texture", 2D) = "white" {}
        _Depth("Depth", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent" 
            "Queue" = "Transparent" 
            "RenderPipeline" = "UniversalPipeline"
        }
            
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off       

        Pass
        {
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;   
                float4 positionNDC : TEXCOORD1;         
                float3 worldPos    : TEXCOORD2;
                float3 normalWS    : TEXCOORD3;
                float3 tangentWS   : TEXCOORD4;
                float3 bitangentWS : TEXCOORD5;
            };

            TEXTURE2D(_ParallaxTexture);
            SAMPLER(sampler_ParallaxTexture);
            float4 _ParallaxTexture_ST;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _WaveFrequency;
                float _WaveOffset;
                float _WaveHeight;
                float _Offset;
                float _Depth;
            CBUFFER_END

            #include "Assets/WorkSpace/Shader/Common/MyShaderUtility.hlsl"

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _ParallaxTexture);
                OUT.positionNDC = GetVertexPositionInputs(IN.positionOS).positionNDC;
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);
                OUT.normalWS = normalInputs.normalWS;
                OUT.tangentWS = normalInputs.tangentWS;
                OUT.bitangentWS = normalInputs.bitangentWS;

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);
                float2 screenUV = IN.positionNDC.xy / IN.positionNDC.w;
                float4 color = 0.0;

                // 2次元パーリンノイズ
                float2 waveUV = IN.uv;
                float height = Noise2D_Perlin(waveUV * _WaveFrequency); // 中心のサンプル
                float2 slope = float2(
                    (Noise2D_Perlin(waveUV * _WaveFrequency + float2(_WaveOffset, 0.0)) - height) / _WaveOffset, // x方向の傾き
                    (Noise2D_Perlin(waveUV * _WaveFrequency + float2(0.0, _WaveOffset)) - height) / _WaveOffset  // z方向の傾き
                ) * _WaveHeight;
                N = normalize(float3(-slope.x, 1.0, -slope.y));
                screenUV += N.xz * 0.02;

                // TBN行列の作成
                // TBNの各方向に対してVがどれくらい含まれるか(近いか)を調べる
                float3 viewDirTS = float3(
                    dot(V, normalize(IN.tangentWS)),   // U方向の視線成分
                    dot(V, normalize(IN.bitangentWS)), // V方向の視線成分
                    dot(V, normalize(IN.normalWS))     // ポリゴン表面から真上(法線)への成分
                    );
                float2 parallaxSlope = viewDirTS.xy / max(viewDirTS.z, 0.1);  
                float2 offset = -parallaxSlope * _Depth;
                float2 parallaxUV = IN.uv + offset;
                parallaxUV += N.xz * 0.02; // パーリンノイズによる凹凸の影響を追加する
                color = SAMPLE_TEXTURE2D(_ParallaxTexture, sampler_ParallaxTexture, parallaxUV);

                // グリッドサンプリング
                float4 total = 0;
                for(int y = -2; y < 3; y++)
                {
                    for(int x = -2; x < 3; x++)
                    {
                        float2 offsetedUV = screenUV + float2(x, y) * _Offset* 0.05;
                        total.rgb += SampleSceneColor(offsetedUV);
                    }
                }

                color.rgb *= total.rgb / 25 * _BaseColor.rgb;
                color.a = _BaseColor.a;

                return color;
            }
            ENDHLSL
        }
    }
}
