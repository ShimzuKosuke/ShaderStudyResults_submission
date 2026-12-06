using UnityEngine;

public class MainCameraGetter : MonoBehaviour
{
    [Header("Canvas")]
    [SerializeField] private Canvas canvas;

    void Start()
    {
        Debug.Log("[MainCameraGetter] メインカメラの取得を開始");
        if(!canvas) 
        {
            Debug.LogError("[MainCameraGetter] Canvasがnullです。");
            return;
        }
        canvas.worldCamera = Camera.main;
        if(!canvas.worldCamera)
        {
            Debug.LogError("[MainCameraGetter] worldCameraがnullです。");
        }
    }
}
