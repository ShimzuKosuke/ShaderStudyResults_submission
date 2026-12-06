using UnityEngine;

/// <summary>
/// リセット動作の確認用クラス。
/// Rキーで現在表示中のシェーダーパラメータを初期値へ戻す。
/// </summary>
public class ShaderParameterResetTester : MonoBehaviour
{
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            if (DemoViewer.Instance != null)
            {
                DemoViewer.Instance.ResetCurrentShaderParameters();
            }
        }
    }
}
