using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// RawImage上でのポインター入力を管理し、3DカメラからのRayを生成するためのクラス。
/// </summary>
public class R3DRaycaster : MonoBehaviour, IPointerDownHandler, IPointerMoveHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Camera mainCamera;
    private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();

    private RectTransform rawImageRect;
    private Canvas parentCanvas;
    private Camera currentEventCamera;
    private Vector2 lastPointerScreenPosition;
    private bool isPointerOverViewer;

    /// <summary>
    /// ポインターがRawImage上にある場合はtrueを返す。
    /// </summary>
    public bool IsPointerOverViewer => isPointerOverViewer;

    /// <summary>
    /// 最後に受け取ったポインター座標を返す。
    /// </summary>
    public Vector2 LastPointerScreenPosition => lastPointerScreenPosition;

    private void Awake()
    {
        rawImageRect = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
        ResolveDemoCamera();
    }

    private void Update()
    {
        isPointerOverViewer = IsPointerInsideViewer(Input.mousePosition);
    }

    /// <summary>
    /// DemoViewerから取得したカメラをRay生成用カメラとして設定する。
    /// </summary>
    public void ResolveDemoCamera()
    {
        if (mainCamera == null && DemoViewer.Instance != null)
        {
            mainCamera = DemoViewer.Instance.GetDemoCamera();
        }
    }

    /// <summary>
    /// Ray生成に使用するカメラを設定する。
    /// </summary>
    /// <param name="camera">設定するカメラ</param>
    public void SetMainCamera(Camera camera)
    {
        mainCamera = camera;
    }

    /// <summary>
    /// 指定した画面座標がデモビュー内かどうかを返す。
    /// </summary>
    /// <param name="screenPosition">画面座標</param>
    /// <returns>デモビュー内であればtrue</returns>
    public bool IsPointerInsideViewer(Vector2 screenPosition)
    {
        return TryGetViewportPosition(screenPosition, ResolveEventCamera(null), out _);
    }

    /// <summary>
    /// 指定した画面座標がデモビュー以外のUIでブロックされているかを返す。
    /// </summary>
    /// <param name="screenPosition">画面座標</param>
    /// <returns>デモビュー以外のUIが最前面ならtrue</returns>
    public bool IsBlockedByOtherUi(Vector2 screenPosition)
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        var eventData = new PointerEventData(EventSystem.current)
        {
            position = screenPosition
        };

        uiRaycastResults.Clear();
        EventSystem.current.RaycastAll(eventData, uiRaycastResults);

        foreach (var result in uiRaycastResults)
        {
            if (result.gameObject == null)
            {
                continue;
            }

            if (result.gameObject == gameObject)
            {
                return false;
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// PointerEventDataからRayを取得する。
    /// </summary>
    /// <param name="eventData">ポインターイベント情報</param>
    /// <returns>生成されたRay。失敗時はdefault。</returns>
    public Ray GetRayFromPointer(PointerEventData eventData)
    {
        if (TryGetRayFromScreenPosition(eventData.position, eventData.pressEventCamera, out Ray ray))
        {
            return ray;
        }

        return default;
    }

    /// <summary>
    /// 画面座標からRayを生成できた場合trueを返す。
    /// </summary>
    /// <param name="screenPosition">画面座標</param>
    /// <param name="eventCamera">UIイベントカメラ。null時は推定したカメラを使用</param>
    /// <param name="ray">生成されたRay</param>
    /// <returns>Ray生成に成功した場合true</returns>
    public bool TryGetRayFromScreenPosition(Vector2 screenPosition, Camera eventCamera, out Ray ray)
    {
        ray = default;

        if (rawImageRect == null)
        {
            return false;
        }

        if (mainCamera == null)
        {
            ResolveDemoCamera();
            if (mainCamera == null)
            {
                return false;
            }
        }

        if (!TryGetViewportPosition(screenPosition, ResolveEventCamera(eventCamera), out Vector2 viewportPosition))
        {
            return false;
        }

        ray = mainCamera.ViewportPointToRay(new Vector3(viewportPosition.x, viewportPosition.y, 0f));
        return true;
    }

    /// <summary>
    /// PointerDown時に座標を記録し、必要であればレイキャストを実行する。
    /// </summary>
    /// <param name="eventData">ポインターイベント情報</param>
    public void OnPointerDown(PointerEventData eventData)
    {
        UpdatePointerState(eventData, true);

        if (TryGetRayFromScreenPosition(eventData.position, eventData.pressEventCamera, out Ray ray)
            && Physics.Raycast(ray, out _))
        {
        }
    }

    /// <summary>
    /// PointerMove時に座標を更新する。
    /// </summary>
    /// <param name="eventData">ポインターイベント情報</param>
    public void OnPointerMove(PointerEventData eventData)
    {
        UpdatePointerState(eventData, true);
    }

    /// <summary>
    /// PointerEnter時にポインター状態を更新する。
    /// </summary>
    /// <param name="eventData">ポインターイベント情報</param>
    public void OnPointerEnter(PointerEventData eventData)
    {
        UpdatePointerState(eventData, true);
    }

    /// <summary>
    /// PointerExit時にポインター状態を更新する。
    /// </summary>
    /// <param name="eventData">ポインターイベント情報</param>
    public void OnPointerExit(PointerEventData eventData)
    {
        UpdatePointerState(eventData, false);
    }

    /// <summary>
    /// 画面座標をRawImage上のViewport座標へ変換する。
    /// </summary>
    /// <param name="screenPosition">画面座標</param>
    /// <param name="eventCamera">UIイベントカメラ</param>
    /// <param name="viewportPosition">変換結果のViewport座標</param>
    /// <returns>RawImage内ならtrue</returns>
    private bool TryGetViewportPosition(Vector2 screenPosition, Camera eventCamera, out Vector2 viewportPosition)
    {
        viewportPosition = default;

        if (rawImageRect == null)
        {
            return false;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rawImageRect, screenPosition, eventCamera, out Vector2 localPoint))
        {
            return false;
        }

        Rect rect = rawImageRect.rect;
        float viewportX = (localPoint.x - rect.x) / rect.width;
        float viewportY = (localPoint.y - rect.y) / rect.height;

        if (viewportX < 0f || viewportX > 1f || viewportY < 0f || viewportY > 1f)
        {
            return false;
        }

        viewportPosition = new Vector2(viewportX, viewportY);
        return true;
    }

    /// <summary>
    /// 使用するUIイベントカメラを決定する。
    /// </summary>
    /// <param name="eventCamera">明示指定されたイベントカメラ</param>
    /// <returns>利用可能なイベントカメラ。ScreenSpaceOverlay時はnull。</returns>
    private Camera ResolveEventCamera(Camera eventCamera)
    {
        if (eventCamera != null)
        {
            return eventCamera;
        }

        if (currentEventCamera != null)
        {
            return currentEventCamera;
        }

        if (parentCanvas == null)
        {
            return null;
        }

        if (parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            return null;
        }

        return parentCanvas.worldCamera;
    }

    /// <summary>
    /// ポインター関連の状態を更新する。
    /// </summary>
    /// <param name="eventData">ポインターイベント情報</param>
    /// <param name="isOverViewer">RawImage上にある場合true</param>
    private void UpdatePointerState(PointerEventData eventData, bool isOverViewer)
    {
        lastPointerScreenPosition = eventData.position;
        currentEventCamera = eventData.enterEventCamera != null ? eventData.enterEventCamera : eventData.pressEventCamera;
        isPointerOverViewer = isOverViewer;
    }
}
