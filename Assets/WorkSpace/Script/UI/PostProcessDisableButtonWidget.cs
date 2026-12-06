using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PostProcessDisableButtonWidget : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private string labelText = "ポストプロセス解除";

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

        if (button == null)
        {
            Debug.LogWarning("[PostProcessDisableButtonWidget] Button が設定されていません。");
            return;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(viewer.DisableActivePostProcess);
    }
}
