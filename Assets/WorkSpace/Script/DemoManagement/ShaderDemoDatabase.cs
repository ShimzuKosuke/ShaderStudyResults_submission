using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 全てのシェーダーオブジェクトを保持するデータベースクラス(シングルトン)
/// </summary>
public class ShaderDemoDatabase : MonoBehaviour
{
    public static ShaderDemoDatabase Instance { get; private set; }

    [Header("シェーダーオブジェクト")]
    [SerializeField] private List<ShaderObject> shaderObjects;

    [SerializeField] private Canvas canvas;

    /// <summary>
    /// 各ShaderObjectに対応する生成済みのサンプルオブジェクトを保持する辞書。
    /// キーはShaderObject、値はそのShaderObjectに対応する生成済みのサンプルオブジェクトのリスト。
    /// </summary>
    private readonly Dictionary<ShaderObject, List<GameObject>> runtimeSampleObjectsByShader = 
        new Dictionary<ShaderObject, List<GameObject>>();

    public IReadOnlyList<ShaderObject> AllShaderObjects => shaderObjects;


    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            CreateObjects();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 各ShaderObjectのsamplePrefabsの中身を生成する
    /// </summary>
    private void CreateObjects()
    {
        runtimeSampleObjectsByShader.Clear();

        for (int i = 0; i < shaderObjects.Count; i++) // シェーダーごとのループ
        {
            ShaderObject shaderObject = shaderObjects[i];
            var runtimeSampleObjects = new List<GameObject>();
            runtimeSampleObjectsByShader[shaderObject] = runtimeSampleObjects;

            for (int j = 0; j < shaderObject.SamplePrefabs.Count; j++) // 各シェーダーのサンプルプレハブごとのループ
            {
                var prefab = shaderObject.SamplePrefabs[j];
                if (prefab != null)
                {
                    GameObject newObj = null;

                    if(shaderObject.Category == ShaderCategory.UI)
                    {
                        newObj = Instantiate(prefab, canvas.transform, false);
                        RectTransform rect = newObj.GetComponent<RectTransform>();
                        // 現在は複数プレハブで共有のオフセットを利用するため、今後分離する
                        rect.anchoredPosition += (Vector2)shaderObject.PositionOffset;
                    }
                    else
                    {
                        newObj = Instantiate(prefab, transform);
                        // 現在は複数プレハブで共有のオフセットを利用するため、今後分離する
                        newObj.transform.localPosition += shaderObject.PositionOffset; 
                    }
                    newObj.SetActive(false);
                    runtimeSampleObjects.Add(newObj);
                }
            }

            shaderObject.RegisterRuntimeObjects(runtimeSampleObjects);
        }
    }

    /// <summary>
    /// 指定された名前のShaderObjectを取得する
    /// </summary>
    /// <param name="shaderName">取得するShaderObjectの名前</param>
    /// <returns>指定された名前のShaderObject</returns>
    public ShaderObject GetShaderObjectByName(string shaderName)
    {
        ShaderObject result = shaderObjects.Find(shader => shader.ShaderName == shaderName);
        if(!result) Debug.LogWarning($"[ShaderDemoDatabase] 名前に合うShaderObjectが見つかりません: {shaderName}");
        return result;
    }

    /// <summary>
    /// 指定されたインデックスのShaderObjectを取得する
    /// </summary>
    /// <param name="index">取得するShaderObjectのインデックス</param>
    /// <returns>指定されたインデックスのShaderObject</returns>
    public ShaderObject GetShaderObjectByIndex(int index)
    {
        if (index < 0 || index >= shaderObjects.Count)
        {
            Debug.LogWarning($"[ShaderDemoDatabase] インデックスが範囲外です: {index}");
            return null;
        }
        return shaderObjects[index];
    }

    /// <summary>
    /// 指定されたShaderObjectに対応する生成済みのサンプルオブジェクト配列を取得する
    /// </summary>
    /// <param name="shaderObject">取得するShaderObject</param>
    /// <returns>指定されたShaderObjectに対応する生成済みのサンプルオブジェクト配列</returns>
    public IReadOnlyList<GameObject> GetRuntimeSampleObjects(ShaderObject shaderObject)
    {
        if (shaderObject == null)
        {
            Debug.LogWarning("[ShaderDemoDatabase] ShaderObject が null です。");
            return System.Array.Empty<GameObject>();
        }

        if (!runtimeSampleObjectsByShader.TryGetValue(shaderObject, out var runtimeSampleObjects))
        {
            Debug.LogWarning($"[ShaderDemoDatabase] 生成済みモデルが見つかりません: {shaderObject.ShaderName}");
            return System.Array.Empty<GameObject>();
        }

        return runtimeSampleObjects;
    }

    /// <summary>
    /// データベース破棄時に登録済みオブジェクトとランタイムリソースを解放する。
    /// </summary>
    private void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }

        foreach (var shaderObject in shaderObjects)
        {
            if (shaderObject == null)
            {
                continue;
            }

            shaderObject.UnregisterRuntimeObjects();
            shaderObject.ReleaseRuntimeResources();
        }

        Instance = null;
    }

    /// <summary>
    /// 全てのShaderObjectを取得する
    /// </summary>
    /// <returns>全てのShaderObjectのリスト</returns>
    public List<ShaderObject> GetAllShaderObjects()
    {
        return shaderObjects;
    }
}
