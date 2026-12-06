using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 汎用ツールチップをランタイム生成し、表示位置と可視状態を管理する。
/// </summary>
public class TooltipPresenter : MonoBehaviour
{
    private const float MaxTextWidth = 420f;
    private const float Padding = 12f;
    private const float CursorOffset = 18f;

    private static TooltipPresenter instance;
    private static TMP_FontAsset defaultTooltipFont;
    private static float defaultHoverDelaySeconds = 0.5f;

    private Canvas targetCanvas;
    private RectTransform canvasRectTransform;
    private RectTransform tooltipRectTransform;
    private TextMeshProUGUI tooltipLabel;
    private TMP_FontAsset tooltipFont;
    private float hoverDelaySeconds;

    /// <summary>
    /// 指定 Transformと同じCanvas 配下にツールチップ表示先を確保する。
    /// </summary>
    /// <param name="owner">Canvas を探索する基点</param>
    /// <returns>利用可能なツールチップ表示コンポーネント</returns>
    public static TooltipPresenter EnsureFor(Transform owner)
    {
        if (owner == null)
        {
            return instance;
        }

        if (instance != null && instance.targetCanvas != null)
        {
            return instance;
        }

        var canvas = owner.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            return instance;
        }

        var rootCanvas = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
        instance = rootCanvas.GetComponentInChildren<TooltipPresenter>(true);
        if (instance != null)
        {
            instance.Initialize(rootCanvas);
            return instance;
        }

        var presenterObject = new GameObject("TooltipPresenter", typeof(RectTransform));
        presenterObject.transform.SetParent(rootCanvas.transform, false);
        instance = presenterObject.AddComponent<TooltipPresenter>();
        instance.Initialize(rootCanvas);
        return instance;
    }

    /// <summary>
    /// 以後に生成されるツールチップと既存インスタンスへ既定設定を反映する。
    /// </summary>
    /// <param name="font">使用する既定フォント</param>
    /// <param name="delaySeconds">表示開始までの既定遅延秒数</param>
    public static void SetDefaults(TMP_FontAsset font, float delaySeconds)
    {
        defaultTooltipFont = font;
        defaultHoverDelaySeconds = Mathf.Max(0f, delaySeconds);

        if (instance != null)
        {
            instance.Configure(defaultTooltipFont, defaultHoverDelaySeconds);
        }
    }

    /// <summary>
    /// ツールチップの見た目と表示設定を更新する。
    /// </summary>
    /// <param name="font">使用するフォント</param>
    /// <param name="delaySeconds">表示開始までの遅延秒数</param>
    public void Configure(TMP_FontAsset font, float delaySeconds)
    {
        tooltipFont = font;
        hoverDelaySeconds = Mathf.Max(0f, delaySeconds);
        ApplyFont();
    }

    /// <summary>
    /// ツールチップ表示開始までの遅延秒数を取得する。
    /// </summary>
    /// <returns>遅延秒数</returns>
    public float GetHoverDelaySeconds()
    {
        return hoverDelaySeconds;
    }

    /// <summary>
    /// 指定文字列のツールチップを表示する。
    /// </summary>
    /// <param name="tooltipText">表示する文言</param>
    /// <param name="screenPosition">ポインターのスクリーン座標</param>
    public void Show(string tooltipText, Vector2 screenPosition)
    {
        if (string.IsNullOrWhiteSpace(tooltipText))
        {
            Hide();
            return;
        }

        EnsureVisual();
        if (tooltipRectTransform == null || tooltipLabel == null)
        {
            return;
        }

        tooltipLabel.text = tooltipText;
        tooltipLabel.ForceMeshUpdate();

        var preferredSize = tooltipLabel.GetPreferredValues(tooltipText, MaxTextWidth, 0f);
        var tooltipSize = new Vector2(preferredSize.x + (Padding * 2f), preferredSize.y + (Padding * 2f));
        tooltipRectTransform.sizeDelta = tooltipSize;
        tooltipRectTransform.gameObject.SetActive(true);

        UpdatePosition(screenPosition, tooltipSize);
    }

    /// <summary>
    /// 表示中のツールチップ位置を更新する。
    /// </summary>
    /// <param name="screenPosition">ポインターのスクリーン座標</param>
    public void UpdateScreenPosition(Vector2 screenPosition)
    {
        if (tooltipRectTransform == null || !tooltipRectTransform.gameObject.activeSelf)
        {
            return;
        }

        // 最前列に表示するために、ツールチップの親Transform(TooltipPresenter)を最後尾に移動する。
        transform.SetAsLastSibling();

        UpdatePosition(screenPosition, tooltipRectTransform.sizeDelta);
    }

    /// <summary>
    /// ツールチップを非表示にする。
    /// </summary>
    public void Hide()
    {
        if (tooltipRectTransform != null)
        {
            tooltipRectTransform.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 対象 Canvas と内部参照を初期化する。
    /// </summary>
    /// <param name="canvas">ツールチップを配置する Canvas</param>
    private void Initialize(Canvas canvas)
    {
        targetCanvas = canvas;
        canvasRectTransform = canvas != null ? canvas.transform as RectTransform : null;
        EnsureVisual();
        Configure(defaultTooltipFont, defaultHoverDelaySeconds);
        Hide();
    }

    /// <summary>
    /// ツールチップの見た目を必要時に生成する。
    /// </summary>
    private void EnsureVisual()
    {
        if (tooltipRectTransform != null || targetCanvas == null)
        {
            return;
        }

        var tooltipObject = new GameObject("Tooltip", typeof(RectTransform), typeof(Image));
        tooltipObject.transform.SetParent(transform, false);

        tooltipRectTransform = tooltipObject.GetComponent<RectTransform>();
        tooltipRectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipRectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipRectTransform.pivot = new Vector2(0f, 1f);

        var background = tooltipObject.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.85f);
        background.raycastTarget = false;

        var labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(tooltipObject.transform, false);

        tooltipLabel = labelObject.AddComponent<TextMeshProUGUI>();
        tooltipLabel.color = Color.white;
        tooltipLabel.fontSize = 22f;
        tooltipLabel.alignment = TextAlignmentOptions.TopLeft;
        tooltipLabel.enableWordWrapping = true;
        tooltipLabel.raycastTarget = false;
        tooltipLabel.overflowMode = TextOverflowModes.Overflow;
        ApplyFont();

        var labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(Padding, Padding);
        labelRect.offsetMax = new Vector2(-Padding, -Padding);
    }

    /// <summary>
    /// 設定済みフォントをラベルへ反映する。
    /// </summary>
    private void ApplyFont()
    {
        if (tooltipLabel == null)
        {
            return;
        }

        if (tooltipFont == null)
        {
            return;
        }

        tooltipLabel.font = tooltipFont;
        tooltipLabel.fontSharedMaterial = tooltipFont.material;
        tooltipLabel.UpdateMeshPadding();
     }

    /// <summary>
    /// ツールチップをCanvas内に収めつつ表示位置を決定する。
    /// </summary>
    /// <param name="screenPosition">ポインターのスクリーン座標</param>
    /// <param name="tooltipSize">ツールチップの表示サイズ</param>
    private void UpdatePosition(Vector2 screenPosition, Vector2 tooltipSize)
    {
        if (canvasRectTransform == null || tooltipRectTransform == null)
        {
            return;
        }

        var camera = targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? targetCanvas.worldCamera
            : null;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRectTransform, screenPosition, camera, out var localPoint))
        {
            return;
        }

        var rect = canvasRectTransform.rect;
        var x = Mathf.Clamp(localPoint.x + CursorOffset, rect.xMin, rect.xMax - tooltipSize.x);
        var y = Mathf.Clamp(localPoint.y - CursorOffset, rect.yMin + tooltipSize.y, rect.yMax);
        tooltipRectTransform.anchoredPosition = new Vector2(x, y);
    }
}
