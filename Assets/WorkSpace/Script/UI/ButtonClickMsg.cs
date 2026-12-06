using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ボタンクリック時に一定時間ラベルにメッセージを表示するためのクラス
/// </summary>
public class ButtonClickMsg : MonoBehaviour
{
    [Header("ボタン参照")]
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI txt_label;

    [Header("メッセージ")]
    [SerializeField] private string message = "Button Clicked!";

    [Header("表示時間")]
    [SerializeField] private float displayDuration = 1f;

    private string originalText;

    void OnEnable()
    {
        button.onClick.AddListener(OnButtonClick);
    }

    void OnDisable()
    {
        button.onClick.RemoveListener(OnButtonClick);
    }

    private void OnButtonClick()
    {
        originalText = txt_label.text;
        txt_label.text = message;
        button.interactable = false;
        Invoke("ResetOriginalText", displayDuration);

    }

    private void ResetOriginalText()
    {
        button.interactable = true;
        txt_label.text = originalText; 
    }
}
