using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// 詳細ガイドのUIを制御するコントローラクラス
/// </summary>
public class DatailedGuideController : MonoBehaviour
{
    [Header("オブジェクト参照")]
    [SerializeField] private Image pnl_datailedGuide;
    [SerializeField] private Button btn_close;
    [SerializeField] private Button btn_open;

    [Header("アニメーション設定")]
    [SerializeField] private float animationDuration = 0.3f;
    [SerializeField] private Ease animationEase = Ease.InOutSine;

    private float panelAlpha_visible = 1.0f; // パネルの表示時のアルファ値(初期値はpanelのアルファ値)
    private float textAlpha_visible = 1.0f;
    private bool doingAnimation = false;
    public bool IsPanelVisible => isPanelVisible;

    private bool isPanelVisible = false;

    void Start()
    {
        if (pnl_datailedGuide)
        {
            panelAlpha_visible = pnl_datailedGuide.color.a;
        }
        else
        {
            Debug.LogWarning("[DatailedGuideController] pnl_datailedGuide が設定されていません。");
            return;
        }
        List<TextMeshProUGUI> textElements = new List<TextMeshProUGUI>(pnl_datailedGuide.GetComponentsInChildren<TextMeshProUGUI>());

        if (btn_close)
        { 
            btn_close.onClick.AddListener(() => ClosePanel(btn_close.gameObject, textElements));
        }
        else Debug.LogWarning("[DatailedGuideController] btn_close が設定されていません。");

        if (btn_open)
        {
            btn_open.onClick.AddListener(() => OpenPanel(btn_close.gameObject, textElements));
        }
        else Debug.LogWarning("[DatailedGuideController] btn_open が設定されていません。");

    }

    private void ClosePanel(GameObject coloseButton, List<TextMeshProUGUI> textElements)
    {
        if (pnl_datailedGuide)
        {
            if(doingAnimation) return;
            doingAnimation = true;
            pnl_datailedGuide.DOFade(0f, animationDuration).SetEase(animationEase).OnComplete(() =>
            {
                pnl_datailedGuide.gameObject.SetActive(false);
                coloseButton.SetActive(false);
                doingAnimation = false;
                isPanelVisible = false;
            });
            foreach (var text in textElements)
            {
                text.DOFade(0f, animationDuration).SetEase(animationEase);
            }
        }
        else Debug.LogWarning("[DatailedGuideController] pnl_datailedGuide が設定されていません。");
    }

    private void OpenPanel(GameObject closeButton, List<TextMeshProUGUI> textElements)
    {
        if (pnl_datailedGuide)
        {
            if (doingAnimation) return;
            pnl_datailedGuide.gameObject.SetActive(true);
            doingAnimation = true;
            pnl_datailedGuide.DOFade(panelAlpha_visible, animationDuration).SetEase(animationEase).OnComplete(() =>
            {
                doingAnimation = false;
                closeButton.SetActive(true);
                isPanelVisible = true;
            });
            foreach (var text in textElements)
            {
                text.DOFade(textAlpha_visible, animationDuration).SetEase(animationEase);
            }
        }
        else Debug.LogWarning("[DatailedGuideController] pnl_datailedGuide が設定されていません。");
    }
}
