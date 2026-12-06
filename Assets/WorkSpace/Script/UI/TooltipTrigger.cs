using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 汎用UI上のポインターホバーを検知し、ツールチップ表示を制御する。
/// </summary>
public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    [SerializeField] private string tooltipText;

    private TooltipPresenter presenter;
    private Coroutine hoverCoroutine;
    private bool isHovering;
    private bool isTooltipVisible;
    private Vector2 lastPointerPosition;

    /// <summary>
    /// 対象オブジェクトへツールチップトリガーコンポーネントを設定する。
    /// 動的に生成されたUIオブジェクトに対しても使用可能。
    /// </summary>
    /// <param name="targetObject">ホバー対象オブジェクト</param>
    /// <param name="text">表示するツールチップ文言</param>
    public static void Attach(GameObject targetObject, string text)
    {
        if (targetObject == null)
        {
            return;
        }

        var trigger = targetObject.GetComponent<TooltipTrigger>();
        if (trigger == null)
        {
            trigger = targetObject.AddComponent<TooltipTrigger>();
        }

        trigger.tooltipText = text;
        trigger.presenter = TooltipPresenter.EnsureFor(targetObject.transform);
    }

    /// <summary>
    /// 表示するツールチップ文言を更新する。
    /// </summary>
    /// <param name="text">表示するツールチップ文言</param>
    public void SetTooltipText(string text)
    {
        tooltipText = text;
    }

    /// <summary>
    /// ポインターが侵入したタイミングで遅延表示処理を開始する。
    /// </summary>
    /// <param name="eventData">ポインターイベント情報</param>
    public void OnPointerEnter(PointerEventData eventData)
    {
        presenter = presenter != null ? presenter : TooltipPresenter.EnsureFor(transform);
        if (presenter == null)
        {
            return;
        }

        lastPointerPosition = eventData.position;
        isHovering = true;
        isTooltipVisible = false;
        CancelPendingDisplay();
        presenter.Hide();
        hoverCoroutine = StartCoroutine(ShowTooltipAfterDelay());
    }

    /// <summary>
    /// ポインター移動に追従してツールチップ位置を更新する。
    /// </summary>
    /// <param name="eventData">ポインターイベント情報</param>
    public void OnPointerMove(PointerEventData eventData)
    {
        lastPointerPosition = eventData.position;

        if (presenter == null)
        {
            return;
        }

        if (isTooltipVisible)
        {
            presenter.UpdateScreenPosition(eventData.position);
        }
    }

    /// <summary>
    /// ポインター退出時にツールチップを隠す。
    /// </summary>
    /// <param name="eventData">ポインターイベント情報</param>
    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        isTooltipVisible = false;
        CancelPendingDisplay();

        if (presenter == null)
        {
            return;
        }

        presenter.Hide();
    }

    /// <summary>
    /// 設定秒数だけホバーが継続した場合にツールチップを表示する。
    /// </summary>
    /// <returns>コルーチン列挙子</returns>
    private IEnumerator ShowTooltipAfterDelay()
    {
        if (presenter == null)
        {
            yield break;
        }

        var delaySeconds = presenter.GetHoverDelaySeconds();
        if (delaySeconds > 0f)
        {
            yield return new WaitForSeconds(delaySeconds);
        }

        if (!isHovering)
        {
            yield break;
        }

        presenter.Show(tooltipText, lastPointerPosition);
        isTooltipVisible = true;
        hoverCoroutine = null;
    }

    /// <summary>
    /// 保留中のツールチップ表示処理を停止する。
    /// </summary>
    private void CancelPendingDisplay()
    {
        if (hoverCoroutine == null)
        {
            return;
        }

        StopCoroutine(hoverCoroutine);
        hoverCoroutine = null;
    }
}
