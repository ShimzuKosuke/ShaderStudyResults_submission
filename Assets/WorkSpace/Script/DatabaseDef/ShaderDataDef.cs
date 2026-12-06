using System;
using UnityEngine;

/// <summary>
/// シェーダーのカテゴリ
/// </summary>
public enum ShaderCategory
{
    CharacterShading,
    EnvironmentShading,
    UI,
    PostProcessing,
    //Other,
}

/// <summary>
/// シェーダーに渡すパラメータの型
/// </summary>
public enum ShaderParameterType
{
    Float,
    Range,
    Color,
    Toggle,
    Int,
    // textureはUIから動的に変更することは想定していないため、UI側では扱わない
}

/// <summary>
/// シェーダーに渡すパラメータの情報を格納するクラス。
/// パラメータ1つにつき1つのインスタンスを作成する。
/// </summary>
[Serializable]
public class ShaderParameter
{
    public string displayName;
    public string tooltipText;
    public string propertyName;
    public ShaderParameterType type;

    public float min;
    public float max;
    public float defaultFloat;

    public Color defaultColor = Color.white;

    public float recommendFloat; // 推奨値
    public Color recommendColor = Color.white; // 推奨値
}
