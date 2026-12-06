using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// パラメータ表示タブのラベルとクリックイベントを管理するウィジェット。
/// </summary>
public class ParameterTabButtonWidget : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private Color selectedTabColor = new Color(0.75f, 0.9f, 1f, 1f);

    private Color normalTabColor = Color.white;
    private bool hasCachedNormalColor;

    /// <summary>
    /// タブの通常色を初期化する。
    /// </summary>
    private void Awake()
    {
        CacheNormalTabColor();
    }

    /// <summary>
    /// タブ表示内容とクリック時の処理を設定する。
    /// </summary>
    /// <param name="labelText">ボタンに表示するラベル</param>
    /// <param name="isActive">現在選択中タブなら true</param>
    /// <param name="onClick">クリック時に実行する処理</param>
    public void Bind(string labelText, bool isActive, Action onClick)
    {
        CacheNormalTabColor();

        if (label != null)
        {
            label.text = labelText;
        }

        if (button == null)
        {
            Debug.LogWarning("[ParameterTabButtonWidget] Button が設定されていません。");
            return;
        }

        button.onClick.RemoveAllListeners();
        if (onClick != null)
        {
            button.onClick.AddListener(() => onClick());
        }

        ApplyTabColor(isActive);
    }

    /// <summary>
    /// 通常時のタブ色をキャッシュする。
    /// </summary>
    private void CacheNormalTabColor()
    {
        if (hasCachedNormalColor || button == null || button.targetGraphic == null)
        {
            return;
        }

        normalTabColor = button.targetGraphic.color;
        hasCachedNormalColor = true;
    }

    /// <summary>
    /// タブの選択状態に応じてボタン色を適用する。
    /// </summary>
    /// <param name="isActive">選択中のタブなら true</param>
    private void ApplyTabColor(bool isActive)
    {
        if (button == null || button.targetGraphic == null)
        {
            return;
        }

        button.targetGraphic.color = isActive ? selectedTabColor : normalTabColor;
    }
}
