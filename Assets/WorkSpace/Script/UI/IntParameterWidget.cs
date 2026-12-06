using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Int型パラメータ用のUIウィジェット。整数Sliderを使って値を変更する。
/// </summary>
public class IntParameterWidget : MonoBehaviour, IParameterWidget
{
    [SerializeField] private Slider slider; // wholeNumvers=trueのSliderを想定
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
        slider.wholeNumbers = true;
        slider.minValue = param.min;
        slider.maxValue = param.max;
        slider.value = target.GetInt(param.propertyName, (int)param.defaultFloat);

        slider.onValueChanged.AddListener(value =>
        {
            target.SetInt(param.propertyName, (int)value);
        });
    }
}
