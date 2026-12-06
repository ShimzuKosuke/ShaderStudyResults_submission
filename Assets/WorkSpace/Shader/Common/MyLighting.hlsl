#ifndef MY_LIGHTING_INCLUDED
#define MY_LIGHTING_INCLUDED

// ShaderStudy
// 最終更新 : 26/11/23

#include "Assets/WorkSpace/Shader/Common/MyShaderUtility.hlsl"

// 環境マップの反射色を計算
// envTex : 環境マップのテクスチャ
// envSampler : 環境マップのサンプラー
// normalWS : 法線ベクトル(ワールド空間)
// viewWS : ビュー方向ベクトル(ワールド空間)
// metallic : 金属度(0.0f: 非金属, 1.0f: 金属)
// metalColor : 金属の色(非金属の場合は無視される)
float4 EnvReflection(Texture2D envTex, sampler envSampler, float3 normalWS, float3 viewWS, float metallic, float3 metalColor)
{
    float3 viewNormal = TransformWorldToViewDir(normalWS, true);
    float2 envUV = viewNormal.xy * 0.5 + 0.5; // -1~1 -> 0~1
    half3 envColor = SAMPLE_TEXTURE2D(envTex, envSampler, envUV).rgb;
    envColor *= metalColor * metallic; // 金属の色と金属度を反映
    return float4(envColor, 1.0f);
}

// 法線マップから法線ベクトルを計算
// normalTex : 法線マップのテクスチャ
// normalSampler : 法線マップのサンプラー
// uv : テクスチャ座標
// normalWS : ワールド空間の法線ベクトル(未正規化)
// tangentWS : ワールド空間の接線ベクトル(未正規化)
float3 GetNormalFromNormalMap(Texture2D normalTex, sampler normalSampler, float2 uv, float3 normalWS, float4 tangentWS)
{
    float3 normalizedN = normalize(normalWS);
    float4 T = float4(normalize(tangentWS.xyz), tangentWS.w);
    T.xyz = normalize(T.xyz - normalizedN * dot(normalizedN, T.xyz)); // T.xyzを、Nに対して直交する成分だけにする
    float3 B = normalize(cross(normalizedN, T.xyz) * T.w);   // 接線空間の法線を求める
    float3x3 TBN = float3x3(T.xyz, B, normalizedN);          // 接線空間のTBN行列を作る
    float3 normal = SAMPLE_TEXTURE2D(normalTex, normalSampler, uv).xyz * 2.0f - 1.0f; // 法線マップの値を[-1,1]に変換
    return normalize(mul(normal, TBN));      // 接線空間の法線をワールド空間に変換
}

// 発光色をパルスさせる
// emissiveColor : 発光色
// emissiveStrength : 発光の強さ
// emissiveFrequency : 発光の周波数
// time : 時間
float4 EmissivePulse(float4 emissiveColor, float emissiveStrength, float emissiveFrequency, float time)
{
    float TAU = 6.28318530718;
    float rad = time * TAU * (emissiveFrequency * 0.5); // absで倍速されるのでfreqを半分にする
    float sinWave = abs(sin(rad));
    return emissiveColor * sinWave * emissiveStrength;
}

// Dissolve
// noiseTex : ノイズテクスチャ
// noiseSampler : ノイズテクスチャのサンプラー
// uv : テクスチャ座標
// dissolveAmount : Dissolveの量(0.0f: 完全に溶けている, 1.0f: 完全に残っている)
// edgeWidth : Dissolveのエッジの幅
// edgeColor : Dissolveのエッジの色
// edgeEmission : Dissolveのエッジの発光の強さ
// 戻り値 : Dissolveの結果の色(溶けている部分なら0を返す)
float4 Dissolve(Texture2D noiseTex, sampler noiseSampler, float2 uv, float dissolveAmount, 
    float edgeWidth, float4 edgeColor, float edgeEmission)
{
    float noise = SAMPLE_TEXTURE2D(noiseTex, noiseSampler, uv).r;
    if(noise < dissolveAmount) return float4(0, 0, 0, 0);
    if(dissolveAmount <= 0) edgeWidth = 0;

    float edgeFactor = 0;
    if(noise < dissolveAmount + edgeWidth)
    {
        edgeFactor = 1.0 - ((noise - dissolveAmount) / edgeWidth);
    }
    float3 glowColor = edgeColor.rgb * edgeFactor * edgeEmission;
    return float4(glowColor, 1.0);
}

// トライプラナーマッピング(マスク値)
// noiseTex : ノイズテクスチャ
// noiseSampler : ノイズテクスチャのサンプラー
// N : 法線ベクトル(ワールド空間)(正規化済み)
// V : ビュー方向ベクトル(ワールド空間)(正規化済み)
// wPos : ワールド空間の位置
// amount : マスクの閾値
float TriPlanarMask(Texture2D noiseTex, sampler noiseSampler, float3 N, float3 V, 
    float3 wPos, float amount)
{
    half scale = 0.01f;
    half3 blendWeights = abs(N);
    blendWeights /= (blendWeights.x + blendWeights.y + blendWeights.z);

    half noiseYZ = SAMPLE_TEXTURE2D(noiseTex, noiseSampler, wPos.yz * scale).r; // X方向の投影
    half noiseXZ = SAMPLE_TEXTURE2D(noiseTex, noiseSampler, wPos.xz * scale).r; // Y方向の投影
    half noiseXY = SAMPLE_TEXTURE2D(noiseTex, noiseSampler, wPos.xy * scale).r; // Z方向の投影

    half noise = noiseYZ * blendWeights.x + noiseXZ * blendWeights.y + noiseXY * blendWeights.z;
    return step(noise, amount);
}

// ノイズ歪み
float2 NoiseDistortion(Texture2D noiseTex, sampler noiseSampler, float2 uv, float speed, float scale, float strength)
{
    float time = _Time.y * speed;
    float2 timeOffset1 = float2(time, time * 0.7);
    float2 timeOffset2 = float2(-time * 0.6, time * 1.1);
    
    float2 noise1 = SAMPLE_TEXTURE2D(noiseTex, noiseSampler, uv * scale + timeOffset1).rg;
    float2 noise2 = SAMPLE_TEXTURE2D(noiseTex, noiseSampler, uv * scale + timeOffset2 + float2(17.3, 43.1)).rg;
    noise1 = noise1 * 2.0 - 1.0;
    noise2 = noise2 * 2.0 - 1.0;

    float2 distortedUV = uv + (noise1 + noise2)  * strength * 0.5;
    return distortedUV;
}

// フレネル
float Fresnel(float fresnelPower, float3 N, float3 V)
{
    float fresnelPowerInv = 1.0 / fresnelPower;
    float fresnel = pow(1.0 - saturate(dot(N, V)), fresnelPowerInv);
    return fresnel;
}

// リム
float Rim(float rimPower, float3 N, float3 V, float3 lightDir)
{
    float rimPowerInv = 1.0 - rimPower;
    float backLight = max(0, dot(N, lightDir));
    float rim = pow(saturate(dot(N, V)), rimPowerInv) * backLight;
    return rim;
}

// Lambert反射
// N : 法線ベクトル(正規化済み)
// L : ライトの方向ベクトル(正規化済み)
// ambient : 輝度補正(黒潰れ防止)
float Lambert(float3 N, float3 L, float ambient)
{
    return saturate(dot(N, L) + ambient);
}

// HalfLambert反射
// N : 法線ベクトル(正規化済み)
// L : ライトの方向ベクトル(正規化済み)
float HalfLambert(float3 N, float3 L)
{
    float lambert = Lambert(N, L, 0) * 0.5 + 0.5;
    return lambert * lambert;
}

// Blinn-Phong反射
// N : 法線ベクトル(正規化済み)
// V : 視線ベクトル(正規化済み)
// L : ライトの方向ベクトル(正規化済み)
// shininess : スペキュラの鋭さ
float BlinnPhong(float3 N, float3 V, float3 L, float shininess)
{
    float3 H = normalize(L + V);
    float NdotH = saturate(dot(N, H));
    float spec = pow(NdotH, shininess);
    return spec;
}

// トゥーンシェーディング(段階化&輝度補正)
// color : 現在の色
// bands : 段階数
// darkest : 最低輝度
// brightest : 最高輝度
float4 ToonShading(float4 color, float bands, float darkest, float brightest)
{
    float sBands = max(bands, 1);
    float4 toonColor = floor(color * sBands) / sBands;
    toonColor.rgb = lerp(darkest, brightest, toonColor.rgb);
    return toonColor;
}

// グリッター
// position : 座標(任意の座標系)
// N : 法線ベクトル(正規化済み)
// V : 視線ベクトル(正規化済み)
// L : ライトの法線ベクトル(正規化済み)
// lightColor : ライトの色
// glitterScale : 粒の細かさ
// roughness : 輝きの粗さ
// glitterShininess : 輝きの分布の広さ
// threshold : 輝きの閾値
float4 Glitter(float3 position, float3 N, float3 V, float3 L, float3 lightColor, float glitterScale, float roughness, 
    float glitterShininess, float threshold)
{
    float3 cellPos = floor(position * glitterScale);
    float3 randVal = hash33(cellPos);
    float3 glitterNormal = normalize(N + (randVal - 0.5) * roughness);
    float3 H = normalize(L + V);
    float3 NdotH = saturate(dot(glitterNormal, H));
    float spec = pow(NdotH, glitterShininess);
    float sparkle = smoothstep(threshold, 1, spec * randVal.z);

    float3 randCol = float3(
        frac(randVal.x * 3),
        frac(randVal.y * 5),
        frac(randVal.z * 7)
    );
    float4 glitterCol = float4(lerp(lightColor.rgb, randCol, 0.5), 1);
    float4 finalGlitter = glitterCol * sparkle;
    return finalGlitter; 
}



#endif // MY_LIGHTING_INCLUDED
