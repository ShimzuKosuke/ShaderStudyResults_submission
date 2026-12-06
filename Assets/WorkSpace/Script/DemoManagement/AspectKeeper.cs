using UnityEngine;

/// <summary>
/// 画面比率に応じてカメラの表示矩形を調整する。
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class AspectKeeper : MonoBehaviour
{
    [SerializeField] private Vector2 targetAspect = new Vector2(16f, 9f);
    private Camera targetCamera;

    /// <summary>
    /// カメラ参照を初期化して比率調整を実行する。
    /// </summary>
    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
        UpdateAspect();
    }

    /// <summary>
    /// 毎フレーム比率調整を更新する。
    /// </summary>
    private void Update()
    {
        UpdateAspect();
    }

    /// <summary>
    /// 不正値を避けつつ表示矩形を更新する。
    /// </summary>
    public void UpdateAspect()
    {
        if (targetCamera == null)
        {
            return;
        }

        if (targetAspect.x <= 0f || targetAspect.y <= 0f)
        {
            Debug.LogWarning("[AspectKeeper] targetAspect に0以下が設定されています。");
            return;
        }

        if (Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        float targetRatio = targetAspect.x / targetAspect.y;
        float currentRatio = (float)Screen.width / Screen.height;

        if (IsInvalid(targetRatio) || IsInvalid(currentRatio) || targetRatio <= 0f || currentRatio <= 0f)
        {
            return;
        }

        float ratioScale = currentRatio / targetRatio;
        if (IsInvalid(ratioScale) || ratioScale <= 0f)
        {
            return;
        }

        Rect rect;
        if (ratioScale < 1.0f)
        {
            rect = new Rect(0f, (1.0f - ratioScale) * 0.5f, 1.0f, ratioScale);
        }
        else
        {
            float width = 1.0f / ratioScale;
            rect = new Rect((1.0f - width) * 0.5f, 0f, width, 1.0f);
        }

        if (IsInvalid(rect.x) || IsInvalid(rect.y) || IsInvalid(rect.width) || IsInvalid(rect.height))
        {
            return;
        }

        targetCamera.rect = rect;
    }

    /// <summary>
    /// 浮動小数点値が不正かを判定する。
    /// </summary>
    /// <param name="value">判定対象の値</param>
    /// <returns>不正値の場合はtrue</returns>
    private static bool IsInvalid(float value)
    {
        return float.IsNaN(value) || float.IsInfinity(value);
    }
}
