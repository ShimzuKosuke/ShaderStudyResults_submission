Shader "Custom/CRT_Update"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
    }

    SubShader
    {
        Pass
        {
            Name "Update"

            Blend SrcAlpha OneMinusSrcAlpha

            ColorMask RGB
                
            CGINCLUDE

            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment frag
            #include "UnityCustomRenderTexture.cginc"

            ENDCG

            CGPROGRAM

            float4 _BaseColor;
            sampler2D sampler_BaseMap;

            float4 frag(v2f_customrendertexture IN) : SV_Target
            {

                fixed4 col = tex2D(sampler_BaseMap, IN.localTexcoord.xy);
                return col * _BaseColor;
            }

            ENDCG

        }
    }
}
