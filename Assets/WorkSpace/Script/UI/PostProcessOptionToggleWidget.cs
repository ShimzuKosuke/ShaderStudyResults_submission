using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PostProcessOptionToggleWidget : MonoBehaviour
{
    [SerializeField] private Toggle toggle;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private string labelText = "変更時に起動状態を維持する";

    public void Bind(DemoViewer viewer)
    {
        if (viewer == null)
        {
            return;
        }

        if (label != null)
        {
            label.text = labelText;
        }

        if (toggle == null)
        {
            Debug.LogWarning("[PostProcessOptionToggleWidget] Toggle が設定されていません。");
            return;
        }

        toggle.onValueChanged.RemoveAllListeners();
        toggle.SetIsOnWithoutNotify(viewer.GetKeepPostProcessOnShaderSwitch());
        toggle.onValueChanged.AddListener(viewer.SetKeepPostProcessOnShaderSwitch);
    }
}
