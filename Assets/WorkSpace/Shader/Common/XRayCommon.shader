Shader "Custom/XRayCommon"
{
    Properties
    {
        _BaseMap("Base Map", 2D) = "white" {}
        _BaseMap_ST("Base Map ST", Vector) = (1, 1, 0, 0)
        _XRayColor("XRay Color", Color) = (1, 0, 0, 1)
    }

    SubShader
    {
        Tags
        { 
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"

            "LightMode" = "UniversalForward"
            "Queue" = "Geometry+1"
        }

        // 壁裏表示パス -----------------------------------------------------------------------------------------------------
        // 使用する側のシェーダーのプロパティに_XRayColorを追加しておく必要がある
        // 使用する側のシェーダーのTagを"Queue"="Geometry+1", "LightMode"="UniversalForward"にしておく必要がある
        Pass
        {
            Tags{ "lightMode" = "SRPDefaultUnlit" }
            ZTest Greater
            ZWrite Off
            Name "XRAY_PASS"
            Stencil
            {
                Ref 1
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : NORMAL;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);


            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _XRayColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                return _XRayColor;
            }
            ENDHLSL
        }
    }
}
