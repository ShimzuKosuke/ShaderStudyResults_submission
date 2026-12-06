using UnityEngine;

/// <summary>
/// Color型パラメータ用のUIウィジェット。RGBスライダーで値を変更する。
/// </summary>
public class ColorParameterWidget : MonoBehaviour, IParameterWidget
{
    [SerializeField] private FloatParameterWidget sliderPrefab;
    private readonly FloatParameterWidget[] sliders = new FloatParameterWidget[3];

    /// <summary>
    /// ShaderParameter の内容を UI へ反映し、色変更イベントを接続する。
    /// </summary>
    /// <param name="target">変更対象の ShaderObject</param>
    /// <param name="param">表示対象のパラメータ定義</param>
    public void Bind(ShaderObject target, ShaderParameter param)
    {
        Color color = target.GetColor(param.propertyName, param.defaultColor);
        string[] channelNames = { "R", "G", "B" };

        for (int i = 0; i < sliders.Length; i++)
        {
            if (sliders[i] == null)
            {
                sliders[i] = Instantiate(sliderPrefab, transform);
                var rect = (RectTransform)sliders[i].transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(0f, 100f - i * 100f);
            }

            int channel = i;
            sliders[i].BindValue($"{param.displayName} ({channelNames[i]})",
                param.tooltipText, 0f, 1f, color[i], value =>
                {
                    color[channel] = value;
                    target.SetColor(param.propertyName, color);
                });
        }
    }
}
