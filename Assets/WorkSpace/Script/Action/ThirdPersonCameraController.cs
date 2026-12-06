using UnityEngine;

/// <summary>
/// プレイヤーを追従する三人称視点カメラを制御する。
/// </summary>
public class ThirdPersonCameraController : MonoBehaviour
{
    [Header("追従対象")]
    public Transform target;

    [Header("注視点のオフセット")]
    public Vector3 targetOffset = new Vector3(0.0f, 1.5f, 0.0f);

    [Header("距離の設定")]
    public float distance = 4.0f;
    public float minDistance = 1.5f;
    public float maxDistance = 8.0f;
    public float zoomSensitivity = 2.0f;

    [Header("回転の設定")]
    public float xSpeed = 120.0f;
    public float ySpeed = 80.0f;
    public float yMinLimit = -20.0f;
    public float yMaxLimit = 70.0f;

    private float x;
    private float y;

    /// <summary>
    /// 初期回転値を設定する。
    /// </summary>
    private void Start()
    {
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;
    }

    /// <summary>
    /// マウス入力に応じてカメラの回転と距離を更新する。
    /// </summary>
    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        x += Input.GetAxis("Mouse X") * xSpeed * 0.02f;
        y -= Input.GetAxis("Mouse Y") * ySpeed * 0.02f;
        y = Mathf.Clamp(y, yMinLimit, yMaxLimit);

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        distance = Mathf.Clamp(distance - scroll * zoomSensitivity, minDistance, maxDistance);

        Quaternion rotation = Quaternion.Euler(y, x, 0.0f);
        Vector3 focusPoint = target.position + targetOffset;
        Vector3 position = rotation * new Vector3(0.0f, 0.0f, -distance) + focusPoint;

        transform.rotation = rotation;
        transform.position = position;
    }
}
