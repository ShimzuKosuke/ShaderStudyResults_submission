using System;
using System.Collections.Generic;
using UnityEngine;

public class WaterSurf : MonoBehaviour
{
    [Header("上下運動")]
    [SerializeField] private float amplitude = 1.0f;
    [SerializeField] private float frequency = 1.0f;
    [SerializeField] private bool enableMovement = true;

    [Header("浮遊オブジェクト")]
    [SerializeField] private List<GameObject> floatingObjects;

    void OnEnable()
    {
        // 浮遊オブジェクトを自身の子に設定
        foreach (var obj in floatingObjects)
        {
            if(obj)
            {
                //obj.transform.SetParent(transform);
                obj.AddComponent<FloatingObject>();
                Debug.Log($"Set {transform.name} as child of {obj.name}");
            }
            else
            {
                Debug.LogWarning($"Failed to set {transform.name} as child of {obj?.name ?? "null"}");
            }
        }
    }

    void Update()
    {
        if (enableMovement)
        {
            float newY = amplitude * Mathf.Sin(Time.time * frequency);
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.tag == "Player")
        {
            PostProcessManager.Instance.ApplyEffect(PostProcessManager.PostProcessEffect.SobelFilter);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if(other.gameObject.tag == "Player")
        {
            PostProcessManager.Instance.ApplyEffect(PostProcessManager.PostProcessEffect.ChromaticAberration);
        }
    }
}

/// <summary>
/// 浮遊オブジェクト用クラス
/// RigidbodyとColliderを必須とする
/// </summary>
[RequireComponent(typeof(Collider), typeof(Rigidbody))]
public class FloatingObject : MonoBehaviour
{
    private Collider objectCollider;
    private Rigidbody rb;

    void Awake()
    {
        objectCollider = GetComponent<Collider>();
        if (!objectCollider)
        {
            Debug.LogError("Collider component is required for FloatingObject.");
        }
        rb = GetComponent<Rigidbody>();
        if (!rb)
        {
            Debug.LogError("Rigidbody component is required for FloatingObject.");
        }
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        Debug.Log($"<color=blue>FloatingObject initialized: {transform.name}</color>");
    }

    private void OnTriggerEnter(Collider collision)
    {
        if(collision.gameObject.tag == "Ground") return;
        if(collision.gameObject.TryGetComponent<CharacterController>(out var player))
        {
            player.transform.SetParent(transform);

            // 着地時に一瞬沈む
            if(rb)
            {
                rb.AddForce(Vector3.down * 5.0f, ForceMode.Impulse);
                Debug.Log($"Applied downward force to {transform.name}");
            }
        }
    }

    private void OnTriggerExit(Collider collision)
    {
        if(collision.gameObject.tag == "Ground") return;
        if(collision.gameObject.TryGetComponent<CharacterController>(out var player))
        {
            player.transform.SetParent(null);
        }
    }
}
