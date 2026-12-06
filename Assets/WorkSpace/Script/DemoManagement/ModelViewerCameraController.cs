using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

public class ModelViewerCameraController : MonoBehaviour
{
    [Header("注視点の設定")]
    public Transform target;
    public Vector3 targetOffset;

    [Header("距離の設定")]
    public float distance = 3.0f;
    public float minDistance = 0.2f;
    public float maxDistance = 10.0f;
    public float zoomSensitivity = 2.0f;

    [Header("回転の設定")]
    public float xSpeed = 120.0f;
    public float ySpeed = 120.0f;
    public float yMinLimit = -80f;
    public float yMaxLimit = 80f;

    [Header("パンの設定")]
    // パン : 注視点を移動させる操作
    public float panSpeed = 0.3f;

    [Header("カメラコンポーネント")]
    public Camera cam;

    [Header("注視点の移動設定")]
    [SerializeField] private float focusMoveDuration = 0.5f;      // 注視点移動のイージング時間
    [SerializeField] private Ease focusMoveEase = Ease.InOutSine; // 注視点移動のイージングタイプ

    [Header("その他の設定")]
    [SerializeField] private DatailedGuideController dgController; // 詳細ガイドが表示されているときはカメラ操作を無効化するために使用
    [SerializeField] private R3DRaycaster r3dRaycaster;

    private float x = 0.0f;
    private float y = 0.0f;
    private Vector3 currentTargetPos;
    private bool doEaseMove = false;
    private bool isRotateOperationActive = false;
    private bool isPanOperationActive = false;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;

        if (target != null)
        {
            currentTargetPos = target.position + targetOffset;
        }

        if (cam == null) cam = GetComponent<Camera>();

        if (r3dRaycaster == null)
        {
            r3dRaycaster = FindObjectOfType<R3DRaycaster>();
        }
    }

    void LateUpdate()
    {
        if (!target) return;

        bool isGuideVisible = dgController != null && dgController.IsPanelVisible;
        bool isPointerOnDemoView = IsPointerOnDemoView();
        bool isPointerBlockedByUi = IsPointerBlockedByUi();
        bool canControlView = isPointerOnDemoView && !isPointerBlockedByUi && !isGuideVisible;

        UpdateOperationState(canControlView, isGuideVisible);

        // 回転操作 (マウス右クリックドラッグ)(詳細ガイドが表示されていない場合のみ)
        if (Input.GetMouseButton(1) && isRotateOperationActive)
        {
            x += Input.GetAxis("Mouse X") * xSpeed * 0.02f;
            y -= Input.GetAxis("Mouse Y") * ySpeed * 0.02f;
            y = Mathf.Clamp(y, yMinLimit, yMaxLimit);
        }

        // パン操作 / 注視点移動 (マウス中クリックドラッグまたはLShift)(詳細ガイドが表示されていない場合のみ)
        if ((Input.GetMouseButton(2) || Input.GetKey(KeyCode.LeftShift))
            && isPanOperationActive)
        {
            Vector3 pan = transform.right * (-Input.GetAxis("Mouse X") * panSpeed) +
                          transform.up * (-Input.GetAxis("Mouse Y") * panSpeed);
            currentTargetPos += pan;
        }

        // 左クリックでフォーカス位置変更
        // フォーカス変更にはモデルにコライダーが必要。MeshColliderなら各パーツにこれを付与し、メッシュ欄に"対応するメッシュ"をアタッチする。
        if (Input.GetMouseButtonDown(0) && canControlView && TryGetPointerRay(out Ray ray))
        {
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                Vector3 focusPoint = hit.point;
                if (doEaseMove) cam.transform.DOKill();
                doEaseMove = true;
                cam.transform.DOMove(focusPoint - cam.transform.forward * distance, focusMoveDuration)
                    .SetEase(focusMoveEase)
                    .OnComplete(() =>
                    {
                        currentTargetPos = focusPoint;
                        doEaseMove = false;
                    });
            }
        }

        // ズーム操作
        if (canControlView)
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            distance = Mathf.Clamp(distance - scroll * zoomSensitivity, minDistance, maxDistance);
        }

        // Dynamic Near Clip (寄るほどNearClipを小さくしてめり込み表示を防ぐ)
        if (cam != null)
        {
            cam.nearClipPlane = Mathf.Clamp(distance * 0.05f, 0.01f, 0.3f);
        }

        // 座標と回転の適用
        Quaternion rotation = Quaternion.Euler(y, x, 0);
        Vector3 negDistance = new Vector3(0.0f, 0.0f, -distance);
        Vector3 position = rotation * negDistance + currentTargetPos;

        transform.rotation = rotation;
        if (!doEaseMove) transform.position = position;
    }

    /// <summary>
    /// 現在のポインターがデモビュー上にあるかを判定する。
    /// </summary>
    /// <returns>デモビュー上にある場合はtrue</returns>
    private bool IsPointerOnDemoView()
    {
        if (r3dRaycaster != null)
        {
            return r3dRaycaster.IsPointerInsideViewer(Input.mousePosition);
        }

        return EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
    }

    /// <summary>
    /// デモビュー以外のUI上にポインターがある場合trueを返す。
    /// </summary>
    /// <returns>視点操作をブロックすべきUIホバー状態ならtrue</returns>
    private bool IsPointerBlockedByUi()
    {
        if (r3dRaycaster != null)
        {
            return r3dRaycaster.IsBlockedByOtherUi(Input.mousePosition);
        }

        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    /// <summary>
    /// 回転操作とパン操作の継続状態を更新する。
    /// </summary>
    /// <param name="canControlView">このフレームで新規操作を開始できる場合true</param>
    /// <param name="isGuideVisible">詳細ガイド表示中ならtrue</param>
    private void UpdateOperationState(bool canControlView, bool isGuideVisible)
    {
        bool isRotateInputActive = Input.GetMouseButton(1);
        bool isPanInputActive = Input.GetMouseButton(2) || Input.GetKey(KeyCode.LeftShift);

        if (!isRotateInputActive || isGuideVisible)
        {
            isRotateOperationActive = false;
        }
        else if (canControlView)
        {
            isRotateOperationActive = true;
        }

        if (!isPanInputActive || isGuideVisible)
        {
            isPanOperationActive = false;
        }
        else if (canControlView)
        {
            isPanOperationActive = true;
        }
    }

    /// <summary>
    /// ポインター位置からデモカメラ用のRayを生成する。
    /// </summary>
    /// <param name="ray">生成結果のRay</param>
    /// <returns>Ray生成に成功した場合true</returns>
    private bool TryGetPointerRay(out Ray ray)
    {
        if (r3dRaycaster != null && r3dRaycaster.TryGetRayFromScreenPosition(Input.mousePosition, null, out ray))
        {
            return true;
        }

        if (cam != null)
        {
            ray = cam.ScreenPointToRay(Input.mousePosition);
            return true;
        }

        ray = default;
        return false;
    }
}
