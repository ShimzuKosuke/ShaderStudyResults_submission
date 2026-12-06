using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

/// <summary>
/// Float/Range型パラメータ用のUIウィジェット。Sliderを使って値を変更する。
/// </summary>
public class FloatParameterWidget : MonoBehaviour, IParameterWidget
{
    [SerializeField] private Slider slider;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private TextMeshProUGUI valueLabel;
    private UnityAction<float> valueChangedListener;

    /// <summary>
    /// ShaderParameter の内容を UI へ反映し、値変更イベントを接続する。
    /// </summary>
    /// <param name="target">変更対象の ShaderObject</param>
    /// <param name="param">表示対象のパラメータ定義</param>
    public void Bind(ShaderObject target, ShaderParameter param)
    {
        BindValue(param.displayName, param.tooltipText, param.min, param.max,
            target.GetFloat(param.propertyName, param.defaultFloat),
            value => target.SetFloat(param.propertyName, value));
    }

    /// <summary>
    /// 表示する範囲と初期値を設定し、値変更時の処理を接続する。
    /// </summary>
    public void BindValue(string displayName, string tooltip, float min, float max,
        float initialValue, UnityAction<float> onValueChanged)
    {
        if (valueChangedListener != null)
        {
            slider.onValueChanged.RemoveListener(valueChangedListener);
        }

        TooltipTrigger.Attach(gameObject, tooltip);
        label.text = displayName;
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(initialValue);
        valueLabel.text = slider.value.ToString("F3");

        valueChangedListener = value =>
        {
            onValueChanged(value);
            valueLabel.text = value.ToString("F3");
        };
        slider.onValueChanged.AddListener(valueChangedListener);
    }
}
