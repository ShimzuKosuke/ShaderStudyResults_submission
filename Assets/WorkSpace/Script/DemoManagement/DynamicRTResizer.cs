using UnityEngine;

/// <summary>
/// RenderTextureのサイズを動的に変更するためのクラス。画面解像度に応じてRenderTextureの幅と高さを調整する。
/// </summary>
public class DynamicRTResizer : MonoBehaviour
{
    [SerializeField] private RenderTexture targetRT;
    [SerializeField] private Vector2 targetAspect = new Vector2(16f, 9f);

    private void Start()
    {
        UpdateRTSize();
    }

    public void UpdateRTSize()
    {
        if (targetRT == null) return;

        // 現在の画面の幅・高さから16:9相当の最適な描画解像度を計算
        int screenW = Screen.width;
        int screenH = Screen.height;

        // 解像度が変わっていない場合は処理スキップ
        if (targetRT.width == screenW && targetRT.height == screenH) return;

        // RenderTextureを解放して再作成
        targetRT.Release();
        targetRT.width = screenW;
        targetRT.height = Mathf.RoundToInt(screenW / (targetAspect.x / targetAspect.y));
        targetRT.Create();
    }
}