using UnityEngine;
using TMPro;

/// <summary>
/// ShaderObjectの詳細情報を表示するUIを制御するコントローラクラス
/// </summary>
public class ShaderDetailsController : MonoBehaviour
{
    [SerializeField] private GameObject pnl_datails;
    [SerializeField] private TextMeshProUGUI txt_shaderName;
    [SerializeField] private TextMeshProUGUI txt_description;

    [SerializeField] private bool isActiveDatails;

    /// <summary>
    /// ShaderObjectの詳細情報をUIに表示する
    /// </summary>
    /// <param name="shader">表示するShaderObject</param>
    public void BuildDatails(ShaderObject shader)
    {
        if (shader == null)
        {
            Debug.LogError($"[ShaderDetailsController] {shader.ShaderName} はnullです");
            return;
        }
        pnl_datails.SetActive(isActiveDatails);
        txt_shaderName.text = shader.ShaderName;
        txt_description.text = shader.Description;
    }
}
