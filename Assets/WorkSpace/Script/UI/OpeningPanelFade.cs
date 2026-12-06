using UnityEngine;
using DG.Tweening;

/// <summary>
/// 起動時にパネルフェードを行うためのクラス。
/// </summary>
public class OpeningPanelFade : MonoBehaviour
{
    enum FadeMode
    {
        BuildOnly,  // ビルド環境でのみフェードする
        EditorOnly, // エディタ環境でのみフェードする
        Always,     // エディタ環境でもフェードする
    }

    [Header("フェード設定")]
    [SerializeField] private FadeMode fadeMode = FadeMode.BuildOnly;
    [SerializeField] private float fadeDuration = 1.0f;

    [Header("UI参照")]
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    

    void Start()
    {
        if(!fadeCanvasGroup)
        {
            Debug.LogError("[OpeningPanelFade] フェード用のCanvasGroupが設定されていません。");
            return;
        }

        if (fadeMode == FadeMode.BuildOnly && Application.isEditor)
        {
            fadeCanvasGroup.alpha = 0.0f;
            return;
        }
        else if (fadeMode == FadeMode.EditorOnly && !Application.isEditor)
        {
            fadeCanvasGroup.alpha = 0.0f;
            return;
        }

        fadeCanvasGroup.alpha = 1.0f;
        fadeCanvasGroup.DOFade(0.0f, fadeDuration);
    }
}
