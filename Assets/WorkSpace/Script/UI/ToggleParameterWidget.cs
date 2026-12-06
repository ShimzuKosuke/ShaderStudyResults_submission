using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Toggle型パラメータ用のUIウィジェット。bool相当の値を切り替える。
/// </summary>
public class ToggleParameterWidget : MonoBehaviour, IParameterWidget
{
    [SerializeField] private Toggle toggle;
    [SerializeField] private TextMeshProUGUI label;

    /// <summary>
    /// ShaderParameter の内容を UI へ反映し、値変更イベントを接続する。
    /// </summary>
    /// <param name="target">変更対象の ShaderObject</param>
    /// <param name="param">表示対象のパラメータ定義</param>
    public void Bind(ShaderObject target, ShaderParameter param)
    {
        TooltipTrigger.Attach(gameObject, param.tooltipText);
        label.text = param.displayName;
        toggle.isOn = target.GetFloat(param.propertyName, param.defaultFloat) > 0.5f; // 0/1のbool値に変換して初期表示
        // 値変更のたびにShaderObjectのSetFloatを呼び出す。
        toggle.onValueChanged.AddListener(isOn =>
        {
            // boolからfloatに変換(内部ではfloatで管理されているため)
            target.SetFloat(param.propertyName, isOn ? 1.0f : 0.0f);
        });
    }
}
