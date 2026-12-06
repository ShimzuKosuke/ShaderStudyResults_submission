using System;
using UnityEngine;

/// <summary>
/// ShaderCategory と表示用アイコン画像の対応を保持する設定クラス。
/// </summary>
[Serializable]
public class ShaderCategoryIconEntry
{
    [SerializeField] private ShaderCategory category;
    [SerializeField] private Sprite iconSprite;
    [SerializeField] private string tooltipText;

    public ShaderCategory Category => category;
    public Sprite IconSprite => iconSprite;
    public string TooltipText => tooltipText;
}
