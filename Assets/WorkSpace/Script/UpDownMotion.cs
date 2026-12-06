using UnityEngine;

/// <summary>
/// sin波でオブジェクトを上下に移動させるスクリプト
/// </summary>
public class UpDownMotion : MonoBehaviour
{
    void Update()
    {
        float sin = Mathf.Sin(Time.time);
        transform.position = new Vector3(0, sin, 0);
    }
}