using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

/// <summary>
/// アプリの終了処理とそのUIの制御を行うクラス
/// </summary>
public class QuitController : MonoBehaviour
{
    [Header("UI参照")]
    [SerializeField] private CanvasGroup quitUI;
    [SerializeField] private Slider quitSlider;
    [SerializeField] private TextMeshProUGUI quitText;

    [Header("UIアニメーション設定")]
    [SerializeField] private float fadeInDuration = 0.1f;
    [SerializeField] private float fadeOutDuration = 0.2f;

    [Header("終了処理設定")]
    [SerializeField] private float quitHoldTime = 1.0f;

    private float quitTimer = 0.0f;
    private bool isAnimating = false;
    private bool isHoldingQuitKey = false;

    void Start()
    {
        
    }

    void Update()
    {
        if(Input.GetKey(KeyCode.Escape))
        {
            if(!isAnimating)
            {
                isAnimating = true;
                isHoldingQuitKey = true;
                quitUI.alpha = 0.0f;
                quitUI.DOFade(1.0f, fadeInDuration).OnComplete(() => isAnimating = false);
            }

            quitTimer += Time.deltaTime;
            if (quitTimer >= quitHoldTime)
            {
                quitText.text = "終了します";
                Application.Quit();
                Debug.Log("Application Quit");
            }
        }
        else
        {
            isHoldingQuitKey = false;
            quitTimer = 0.0f;
            if(!isHoldingQuitKey && quitUI.gameObject.activeSelf)
            {
                isAnimating = true;
                quitUI.DOFade(0.0f, fadeOutDuration).OnComplete(() =>
                {
                    isAnimating = false;
                });
            }
        }

        quitSlider.value = quitTimer / quitHoldTime;

    }
}
