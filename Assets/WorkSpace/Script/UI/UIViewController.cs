using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UIの表示/非表示を制御するコントローラクラス。
/// ShaderDatails, ParameterUI, ShaderListなどの表示制御を行う。
/// </summary>
public class UIViewController : MonoBehaviour
{
    [Header("オブジェクト参照")]
    [SerializeField] private Button btn_rootShaderRelated; // ShaderDatails, ParameterUIの親オブジェクト
    [SerializeField] private Button btn_shaderList;

    [Header("アニメーション設定")]
    [SerializeField] private float animationDuration = 0.5f; // アニメーションの時間
    [SerializeField] private Ease animationEase = Ease.InOutSine; // アニメーションのイージング
    [SerializeField] private Vector3 visiblePosition_shaderRelated = Vector3.zero;            // 表示時の位置(rootShaderRaleted)
    [SerializeField] private Vector3 hiddenPosition_shaderRelated = new Vector3(-1000, 0, 0); // 非表示時の位置(rootShaderRaleted)
    [SerializeField] private Vector3 visiblePosition_shaderList = new Vector3(-1000, 0, 0);   // 非表示時の位置(shaderList)
    [SerializeField] private Vector3 hiddenPosition_shaderList = Vector3.zero;                // 表示時の位置(shaderList)

    private bool isShaderRelatedVisible = true;
    private TextMeshProUGUI txt_label_ShaderRelated;
    private TextMeshProUGUI txt_label_ShaderList;

    private void Start()
    {
        if(btn_rootShaderRelated)
        {
            btn_rootShaderRelated.onClick.AddListener(Btnfunc_ViewShaderRelated);
            txt_label_ShaderRelated = btn_rootShaderRelated.GetComponentInChildren<TextMeshProUGUI>();
        }
        if(btn_shaderList)
        {
            btn_shaderList.onClick.AddListener(Btnfunc_ViewShaderList);
            txt_label_ShaderList = btn_shaderList.GetComponentInChildren<TextMeshProUGUI>();
            btn_shaderList.transform.localPosition = visiblePosition_shaderList;
        }
    }

    void Btnfunc_ViewShaderRelated()
    {
        if (!btn_rootShaderRelated) return;

        if(isShaderRelatedVisible)
        {
            // 非表示にする
            btn_rootShaderRelated.transform.DOLocalMove(hiddenPosition_shaderRelated, animationDuration).SetEase(animationEase).OnComplete(() =>
            {
                if (txt_label_ShaderRelated) txt_label_ShaderRelated.text = "<";
            });
            isShaderRelatedVisible = false;
        }
        else
        {
            // 表示する
            btn_rootShaderRelated.transform.DOLocalMove(visiblePosition_shaderRelated, animationDuration).SetEase(animationEase).OnComplete(() =>
            {
                if (txt_label_ShaderRelated) txt_label_ShaderRelated.text = ">";
            });
            isShaderRelatedVisible = true;
        }
    }

    void Btnfunc_ViewShaderList()
    {
        if (!btn_shaderList)
        {
            return;
        }
        // shaderListの表示/非表示を切り替える
        if (btn_shaderList.transform.localPosition == visiblePosition_shaderList)
        {
            // 非表示にする
            btn_shaderList.transform.DOLocalMove(hiddenPosition_shaderList, animationDuration).SetEase(animationEase).OnComplete(() =>
            {
                if (txt_label_ShaderList) txt_label_ShaderList.text = ">";
            });

        }
        else
        {
            // 表示する
            btn_shaderList.transform.DOLocalMove(visiblePosition_shaderList, animationDuration).SetEase(animationEase).OnComplete(() =>
            {
                if (txt_label_ShaderList) txt_label_ShaderList.text = "<";
            });
        }
    }
}
