#ifndef MY_SHADER_UTILITY_INCLUDED
#define MY_SHADER_UTILITY_INCLUDED

// ShaderStudy
// 最終更新 : 26/11/23

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// 3D座標から一意のハッシュ値を生成する関数
// Input : 3D座標 (float3)
// Output: 一意のハッシュ値 (float3)
float3 hash33(float3 p)
{
    p = frac(p * float3(443.8975, 397.2973, 491.1871));
    p += dot(p, p.yzx + 19.19);
    return frac((p.xxy + p.yzz) * p.zyx);
}

// 2D座標から一意のハッシュ値を生成する関数
// Input : 2D座標 (float2)
// Output: 一意のハッシュ値 (float2)
float2 hash22(float2 p)
{
    p = frac(p * float2(443.8975, 397.2973));
    p += dot(p, p.yx + 19.19);
    return frac((p.xx + p.yy) * p.yx);
}

// 2D座標から一意のハッシュ値を生成する関数 (Perlin/Valueノイズ用)
// Input : 2D座標 (float2)
// Output: 一意のハッシュ値 (float) [0, 1) の範囲
float hash2D(float2 p) {
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

// 2次元バリューノイズ関数
// p: 入力座標
float Noise2D(float2 p)
{
    float a = hash2D(floor(p));
    float b = hash2D(floor(p + float2(1.0, 0.0)));
    float c = hash2D(floor(p + float2(0.0, 1.0)));
    float d = hash2D(floor(p + float2(1.0, 1.0)));
    float2 f = frac(p);
    float2 s = smoothstep(0.0, 1.0, f);
    float fx0 = lerp(a, b, s.x);
    float fx1 = lerp(c, d, s.x);
    return lerp(fx0, fx1, s.y);
}

// グリッドサンプリングでブラーを掛ける(自身含め周囲25マス)
// uv     : 中心のUV座標
// offset : サンプリングしに行くピクセルまでの距離
// tex    : ブラーを掛ける対象テクスチャ
// sampler_name : サンプラー
// Output : ブラーカラー
float4 Blur_Grid25(float offset, TEXTURE2D_PARAM(tex, sampler_name), float2 uv)
{
    float4 total = 0;
    for(int y = -2; y < 3; y++)
    {
        for(int x = -2; x < 3; x++)
        {
            float2 offsetedUV = uv + float2(x, y) * offset * 0.05;
            // サンプリング時もマクロを使用
            total += SAMPLE_TEXTURE2D_LOD(tex, sampler_name, offsetedUV, 0);
        }
    }
    return total / 25;
}

// ランダムな2次元ベクトルの生成(Noise2D_Perlin用)
// p : 入力座標
float2 RandomVector2(float2 p)
{
    float angle = hash2D(p) * 6.28318530718; // 0~2πの範囲でランダムな角度を生成
    return float2(cos(angle), sin(angle));   // 単位円上のランダムな2Dベクトルを返す
}

// 2次元パーリンノイズ関数
// p: 入力座標
float Noise2D_Perlin(float2 p)
{
    // 各点のランダムな2次元ベクトルの生成
    float2 a = RandomVector2(floor(p));
    float2 b = RandomVector2(floor(p + float2(1.0, 0.0)));
    float2 c = RandomVector2(floor(p + float2(0.0, 1.0)));
    float2 d = RandomVector2(floor(p + float2(1.0, 1.0)));

    // 入力座標の小数部分(所属するマスの中での位置)を取得し、補間係数を計算
    float2 f = frac(p);
    float2 s = smoothstep(0.0, 1.0, f);

    // 各点の勾配ベクトルと入力座標の差を計算
    float2 deltaA = f - float2(0.0, 0.0);
    float2 deltaB = f - float2(1.0, 0.0);
    float2 deltaC = f - float2(0.0, 1.0);
    float2 deltaD = f - float2(1.0, 1.0);

    // 各点の勾配ベクトルと入力座標の差の内積を計算
    float dotA = dot(a, deltaA);
    float dotB = dot(b, deltaB);
    float dotC = dot(c, deltaC);
    float dotD = dot(d, deltaD);

    // 補間
    float fx0 = lerp(dotA, dotB, s.x); // a:b(x方向)
    float fx1 = lerp(dotC, dotD, s.x); // c:d(x方向)
    return lerp(fx0, fx1, s.y);        // (a:b):(c:d)(y方向)
}

// 2次元パーリンノイズで法線を波状に加工する
// uv : テクスチャ座標
// waveFrequency : 波の周波数
// waveHeight : 波の高さ
// waveOffset : 波の位置調整
// time : 経過時間(_Time.y)
// waveSpeed : 波の速さ
float3 PerlinWaveNormal(float2 uv, float waveFrequency, float waveHeight, float waveOffset, 
    float time = 0.0, float waveSpeed = 0.0)
{
    float2 waveUV = uv - float2(0.0, time * waveSpeed);
    float height = Noise2D(waveUV * waveFrequency); // 中心のサンプル
    float2 slope = float2(
        // x方向の傾き
        (Noise2D(waveUV * waveFrequency + float2(waveOffset, 0.0)) - height) / waveOffset,
        // z方向の傾き
        (Noise2D(waveUV * waveFrequency + float2(waveOffset, 0.0)) - height) / waveOffset
    ) * waveHeight;
    return normalize(float3(-slope.x, 1.0, -slope.y));
}

#endif // MY_SHADER_UTILITY_INCLUDED
