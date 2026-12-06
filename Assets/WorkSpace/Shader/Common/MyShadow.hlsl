#ifndef MY_LIGHTING_INCLUDED
#define MY_LIGHTING_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// シャドウマップの影を計算
// 戻り値 : シャドウの強さ(0.0f: 完全に影, 1.0f: 影なし)
// out : シャドウマップの端に近いほど1.0に近づく補間係数
// シェーダー側に_LightViewProjMatrix_0, _LightViewProjMatrix_1, _ShadowMap_0, 
// _ShadowMap_1, _ShadowMapTexelSize, _CascadeBlendStart, _ShadowMapPower, _PCFOffsetを定義しておく必要がある
float ComputeShadow(Varyings IN, float cascadeNum, out float edgeFactor)
{
    // 行列とマップの選択・UV計算・PCF・範囲外判定

    // カスケードの選択 ------------------------------------------------------------------------------------------------------------
    float4x4 lightVP = cascadeNum < 0.5f ? _LightViewProjMatrix_0 : _LightViewProjMatrix_1; // カスケードの切り替え

    // ライト空間のUV座標計算 -------------------------------------------------------------------------------------------------------
    float4 lightClipPos = mul(lightVP, float4(IN.worldPos, 1.0f)); // ライト空間のクリップ座標
    float3 lightNDC = lightClipPos.xyz / lightClipPos.w;           // ライト空間のNDC座標(.z : ライト視点の深度)
    float2 shadowUV = lightNDC.xy * 0.5f + 0.5f;                   // ライト空間のUV座標に変換
#if UNITY_UV_STARTS_AT_TOP
    shadowUV.y = 1.0f - shadowUV.y; // シャドウマップのUV座標系が上下逆なので反転
#endif

    // シャドウマップの範囲外かどうか判定 ---------------------------------------------------------------------------------------------
    float edgeCloseness = max(abs(lightNDC.x), abs(lightNDC.y));
    edgeFactor = smoothstep(_CascadeBlendStart, 1.0f, edgeCloseness);
    bool isOutsideMap = any(shadowUV < 0.0f) || any(shadowUV > 1.0f) || lightNDC.z < 0.0f || lightNDC.z > 1.0f;
    if(isOutsideMap) return 1.0f; // 範囲外なら影なし扱い(zの範囲は考慮しない)

    // Percentage Closer Filtering(PCF) ------------------------------------------------------------------------------------------
    // 周囲3x3のshadowの平均を中心ピクセルのshadowとする(Percentage Closer Filtering/PCF)
    float shadowTotal = 0.0f;
    for (int x = -1; x <= 1; x++)
    {
        for (int y = -1; y <= 1; y++)
        {
            float2 sampleUV = shadowUV + float2(x, y) * (_ShadowMapTexelSize.xy * _PCFOffset);

            float sampleDepth = cascadeNum < 0.5f ? 
                SAMPLE_TEXTURE2D_LOD(_ShadowMap_0, sampler_PointClamp, sampleUV, 0).r : 
                SAMPLE_TEXTURE2D_LOD(_ShadowMap_1, sampler_PointClamp, sampleUV, 0).r; // 周囲の深度値
#if UNITY_REVERSED_Z // 0 → 1
            shadowTotal += step(sampleDepth, lightNDC.z + _CustomShadowBias); // sampleDepth < lightNDC.z + shadowBias ? 1.0 : 0.0
#else // 1 → 0
            shadowTotal += step(lightNDC.z - _CustomShadowBias, sampleDepth);
#endif
        }
    }
    float shadow = shadowTotal / 9.0f;
    
    shadow = lerp(1.0f, shadow, _ShadowMapPower); // シャドウマップの影響度を調整
    return shadow;
}

#endif // MY_LIGHTING_INCLUDED
