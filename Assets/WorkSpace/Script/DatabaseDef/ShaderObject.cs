using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// シェーダーオブジェクトの情報を保持するScriptableObject(1つのシェーダーに対して1つのScriptableObjectを作成)
/// </summary>
[CreateAssetMenu(fileName = "ShaderObject", menuName = "Scriptable Objects/ShaderObject")]
public class ShaderObject : ScriptableObject
{
    [Header("基本情報")]
    [SerializeField] private string shaderName;
    [SerializeField] private Shader shader; // 実際のシェーダーアセットへの参照
    [TextArea(3, 10)][SerializeField] private string description;
    [SerializeField] private ShaderCategory category;
    [SerializeField] private Vector3 positionOffset;

    [Header("共有マテリアル")]
    [SerializeField] private List<Material> sharedMaterials;

    [Header("ポストプロセス")]
    [SerializeField] private Material postProcessMaterial;

    [Header("サンプルオブジェクト(プレハブ)")]
    // モデルインスタンスを作成するためのプレハブリスト。作成したインスタンスの参照はShaderDemoDatabaseで保持する。
    [SerializeField] private List<GameObject> samplePrefabs;

    [Header("パラメータ")]
    [SerializeField] private List<ShaderParameter> parameters;

    // ランタイムで生成されたオブジェクトのRendererを保持するリスト
    private readonly List<Renderer> runtimeRenderers = new List<Renderer>();
    // RendererごとのMaterialPropertyBlockを保持する辞書
    private readonly Dictionary<Renderer, MaterialPropertyBlock> propertyBlocks = new Dictionary<Renderer, MaterialPropertyBlock>();
    // UI Imageに割り当てた専用マテリアルと、元のマテリアルを保持する辞書
    private readonly Dictionary<Image, Material> originalImageMaterials = new Dictionary<Image, Material>();
    private readonly Dictionary<Image, Material> runtimeImageMaterials = new Dictionary<Image, Material>();
    // パラメータの現在値を保持する辞書
    private readonly Dictionary<string, float> currentFloatValues = new Dictionary<string, float>();
    private readonly Dictionary<string, int> currentIntValues = new Dictionary<string, int>();
    private readonly Dictionary<string, Color> currentColorValues = new Dictionary<string, Color>();
    // ランタイムで生成されたポストプロセスマテリアルの参照
    private Material runtimePostProcessMaterial;

    // 公開プロパティ
    public string ShaderName => shaderName;
    public Shader Shader => shader;
    public string Description => description;
    public ShaderCategory Category => category;
    public IReadOnlyList<Material> SharedMaterials => sharedMaterials;
    public IReadOnlyList<GameObject> SamplePrefabs => samplePrefabs;
    public IReadOnlyList<ShaderParameter> Parameters => parameters;
    public Material PostProcessMaterial => postProcessMaterial;
    public bool IsPostProcessing => category == ShaderCategory.PostProcessing;
    public Vector3 PositionOffset => positionOffset;

    /// <summary>
    /// ランタイムで生成されたオブジェクトのRendererとUI Imageを登録する。
    /// </summary>
    /// <param name="runtimeObjects">ランタイムで生成されたオブジェクトのコレクション</param>
    public void RegisterRuntimeObjects(IEnumerable<GameObject> runtimeObjects)
    {
        UnregisterRuntimeObjects();

        if (runtimeObjects == null) return;

        foreach (var runtimeObject in runtimeObjects)
        {
            if (runtimeObject == null) continue;

            var renderers = runtimeObject.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in renderers)
            {
                // 未登録のRendererのみを追加する
                if (renderer && !runtimeRenderers.Contains(renderer))
                {
                    runtimeRenderers.Add(renderer);
                }
            }

            if (category == ShaderCategory.UI)
            {
                RegisterRuntimeImages(runtimeObject);
            }
        }

        ApplyCurrentParameters();
    }

    /// <summary>
    /// UIカテゴリのランタイムImageに専用マテリアルを割り当てる。
    /// </summary>
    /// <param name="runtimeObject">Imageを検索するランタイムオブジェクト</param>
    private void RegisterRuntimeImages(GameObject runtimeObject)
    {
        var images = runtimeObject.GetComponentsInChildren<Image>(true);
        foreach (var image in images)
        {
            if (image == null || runtimeImageMaterials.ContainsKey(image))
            {
                continue;
            }

            var originalMaterial = image.material;
            if (originalMaterial == null)
            {
                Debug.LogWarning($"[ShaderObject] Imageのマテリアルが設定されていません: {shaderName}", image);
                continue;
            }

            var runtimeMaterial = new Material(originalMaterial)
            {
                name = $"{originalMaterial.name} ({shaderName} Runtime)",
                hideFlags = HideFlags.DontSave
            };

            originalImageMaterials.Add(image, originalMaterial);
            runtimeImageMaterials.Add(image, runtimeMaterial);
            image.material = runtimeMaterial;
        }
    }

    /// <summary>
    /// ランタイムオブジェクトの参照を解除し、UI用マテリアルを元に戻して解放する。
    /// </summary>
    public void UnregisterRuntimeObjects()
    {
        RestoreRuntimeImageMaterials();
        runtimeRenderers.Clear();
        propertyBlocks.Clear();
    }

    /// <summary>
    /// UI Imageのマテリアルを元に戻し、生成したインスタンスを破棄する。
    /// </summary>
    private void RestoreRuntimeImageMaterials()
    {
        foreach (var entry in runtimeImageMaterials)
        {
            var image = entry.Key;
            var runtimeMaterial = entry.Value;

            if (image != null && image.material == runtimeMaterial && originalImageMaterials.TryGetValue(image, out var originalMaterial))
            {
                image.material = originalMaterial;
            }

            DestroyRuntimeMaterial(runtimeMaterial);
        }

        runtimeImageMaterials.Clear();
        originalImageMaterials.Clear();
    }

    /// <summary>
    /// ShaderParameterのデフォルト値を全てのランタイムオブジェクトに適用する
    /// </summary>
    public void ApplyDefaultParameters()
    {
        if (parameters == null) return;

        foreach (var parameter in parameters)
        {
            ApplyDefaultParameter(parameter);
        }
    }

    /// <summary>
    /// 保持中のパラメータ値を全てのランタイムオブジェクトに適用する。
    /// 保持値が存在しないパラメータにはデフォルト値を使用する。
    /// </summary>
    public void ApplyCurrentParameters()
    {
        if (parameters == null) return;

        foreach (var parameter in parameters)
        {
            ApplyCurrentParameter(parameter);
        }
    }

    /// <summary>
    /// ShaderParameterの推奨値を全てのランタイムオブジェクトに適用する
    /// </summary>
    public void ApplyRecommendedParameters()
    {
        if (parameters == null) return;

        foreach (var parameter in parameters)
        {
            ApplyRecommendedParameter(parameter);
        }
    }

    /// <summary>
    /// ShaderParameterのデフォルト値を全てのランタイムオブジェクトに適用する。
    /// 単一のShaderParameterに対して適用する場合はこちらを使用する。
    /// </summary>
    /// <param name="parameter">適用するShaderParameter</param>
    private void ApplyDefaultParameter(ShaderParameter parameter)
    {
        if (parameter == null)
        {
            return;
        }

        ApplyParameterValue(parameter, parameter.defaultFloat, parameter.defaultColor);
    }

    /// <summary>
    /// ShaderParameterの推奨値を全てのランタイムオブジェクトに適用する。
    /// 単一のShaderParameterに対して適用する場合はこちらを使用する。
    /// </summary>
    /// <param name="parameter">適用するShaderParameter</param>
    private void ApplyRecommendedParameter(ShaderParameter parameter)
    {
        if (parameter == null)
        {
            return;
        }

        ApplyParameterValue(parameter, parameter.recommendFloat, parameter.recommendColor);
    }

    /// <summary>
    /// 保持中の値、または未保持時はデフォルト値を単一のShaderParameterへ適用する。
    /// </summary>
    /// <param name="parameter">適用するShaderParameter</param>
    private void ApplyCurrentParameter(ShaderParameter parameter)
    {
        if (parameter == null)
        {
            return;
        }

        switch (parameter.type)
        {
            case ShaderParameterType.Color:
                SetColor(parameter.propertyName, GetCachedColor(parameter));
                break;
            case ShaderParameterType.Int:
                SetInt(parameter.propertyName, GetCachedInt(parameter));
                break;
            default:
                SetFloat(parameter.propertyName, GetCachedFloat(parameter));
                break;
        }
    }

    /// <summary>
    /// 指定されたShaderParameterへ値を適用する。
    /// </summary>
    /// <param name="parameter">適用対象のShaderParameter</param>
    /// <param name="floatValue">Float系パラメータへ適用する値</param>
    /// <param name="colorValue">Color系パラメータへ適用する値</param>
    private void ApplyParameterValue(ShaderParameter parameter, float floatValue, Color colorValue)
    {
        if (parameter == null)
        {
            return;
        }

        switch (parameter.type)
        {
            case ShaderParameterType.Color:
                SetColor(parameter.propertyName, colorValue);
                break;
            case ShaderParameterType.Int:
                SetInt(parameter.propertyName, Mathf.RoundToInt(floatValue));
                break;
            default:
                SetFloat(parameter.propertyName, floatValue);
                break;
        }
    }

#if UNITY_EDITOR
    [ContextMenu("プレハブからマテリアルを自動収集")]
    private void CollectMaterialsFromPrefabs()
    {
        var collected = new List<Material>();

        foreach (var prefab in samplePrefabs)
        {
            if (prefab == null) continue;

            // プレハブ自体（ルート）と全ての子を含めてRendererを走査する
            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in renderers)
            {
                foreach (var mat in renderer.sharedMaterials)
                {
                    // 同じシェーダーを使っているマテリアルだけを対象にする。
                    // 重複登録を避けるため、collectedにまだ無いものだけ追加する。
                    if (mat != null && mat.shader == this.shader && !collected.Contains(mat))
                        collected.Add(mat);
                }
            }
        }

        sharedMaterials = collected;
        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"{collected.Count}件のマテリアルを収集しました（{name}）");
    }
#endif

    /// <summary>
    /// 指定したパラメータの保持中Float値を取得し、未保持時はデフォルト値を返す。
    /// </summary>
    /// <param name="parameter">取得対象のShaderParameter</param>
    /// <returns>適用に使用するFloat値</returns>
    private float GetCachedFloat(ShaderParameter parameter)
    {
        if (parameter != null && currentFloatValues.TryGetValue(parameter.propertyName, out float value))
        {
            return value;
        }

        return parameter != null ? parameter.defaultFloat : 0f;
    }

    /// <summary>
    /// 指定したパラメータの保持中Int値を取得し、未保持時はデフォルト値を返す。
    /// </summary>
    /// <param name="parameter">取得対象のShaderParameter</param>
    /// <returns>適用に使用するInt値</returns>
    private int GetCachedInt(ShaderParameter parameter)
    {
        if (parameter != null && currentIntValues.TryGetValue(parameter.propertyName, out int value))
        {
            return value;
        }

        return parameter != null ? Mathf.RoundToInt(parameter.defaultFloat) : 0;
    }

    /// <summary>
    /// 指定したパラメータの保持中色値を取得し、未保持時はデフォルト値を返す。
    /// </summary>
    /// <param name="parameter">取得対象のShaderParameter</param>
    /// <returns>適用に使用する色値</returns>
    private Color GetCachedColor(ShaderParameter parameter)
    {
        if (parameter != null && currentColorValues.TryGetValue(parameter.propertyName, out Color value))
        {
            return value;
        }

        return parameter != null ? parameter.defaultColor : Color.white;
    }

    /// <summary>
    /// 指定されたRendererに対応するMaterialPropertyBlockを取得または生成する。
    /// </summary>
    /// <param name="renderer">対象のRenderer</param>
    /// <returns>取得または生成したMaterialPropertyBlock</returns>
    private MaterialPropertyBlock GetOrCreatePropertyBlock(Renderer renderer)
    {
        if (!propertyBlocks.TryGetValue(renderer, out var propertyBlock))
        {
            propertyBlock = new MaterialPropertyBlock();
            propertyBlocks[renderer] = propertyBlock;
        }

        renderer.GetPropertyBlock(propertyBlock);
        return propertyBlock;
    }

    /// <summary>
    /// ポストプロセスマテリアルを取得できるか判定する。
    /// </summary>
    /// <param name="material">取得したポストプロセスマテリアル</param>
    /// <returns>取得できた場合はtrue、それ以外はfalse</returns>
    private bool TryGetPostProcessMaterial(out Material material)
    {
        material = GetRuntimePostProcessMaterial();
        return material != null;
    }

    /// <summary>
    /// ポストプロセス用のランタイムマテリアルを取得し、未生成時は生成する。
    /// </summary>
    /// <returns>ランタイムマテリアル。対象外の場合はnull</returns>
    public Material GetRuntimePostProcessMaterial()
    {
        if (!IsPostProcessing || postProcessMaterial == null)
        {
            return null;
        }

        if (runtimePostProcessMaterial == null)
        {
            runtimePostProcessMaterial = Instantiate(postProcessMaterial);
            runtimePostProcessMaterial.name = $"{postProcessMaterial.name} (Runtime)";
            runtimePostProcessMaterial.hideFlags = HideFlags.DontSave;
        }

        return runtimePostProcessMaterial;
    }

    /// <summary>
    /// 生成済みのランタイムリソースを解放する。
    /// </summary>
    public void ReleaseRuntimeResources()
    {
        if (runtimePostProcessMaterial != null)
        {
            DestroyRuntimeMaterial(runtimePostProcessMaterial);
            runtimePostProcessMaterial = null;
        }

        RestoreRuntimeImageMaterials();
    }

    /// <summary>
    /// ランタイムで生成したマテリアルを実行状態に応じて破棄する。
    /// </summary>
    /// <param name="material">破棄するマテリアル</param>
    private void DestroyRuntimeMaterial(Material material)
    {
        if (material == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(material);
        }
        else
        {
            DestroyImmediate(material);
        }
    }

    /// <summary>
    /// 全てのランタイムRendererへ同一の処理を適用する。
    /// </summary>
    /// <param name="apply">MaterialPropertyBlockへ適用する処理</param>
    private void ApplyToRuntimeRenderers(Action<MaterialPropertyBlock> apply)
    {
        foreach (var renderer in runtimeRenderers)
        {
            if (renderer == null)
            {
                continue;
            }

            var propertyBlock = GetOrCreatePropertyBlock(renderer);
            apply(propertyBlock);
            renderer.SetPropertyBlock(propertyBlock);
        }
    }

    /// <summary>
    /// 全てのUI Imageに割り当てたランタイムマテリアルへ同一の処理を適用する。
    /// </summary>
    /// <param name="apply">各Imageのランタイムマテリアルへ適用する処理</param>
    private void ApplyToRuntimeImages(Action<Material> apply)
    {
        foreach (var material in runtimeImageMaterials.Values)
        {
            if (material != null)
            {
                apply(material);
            }
        }
    }

    /// <summary>
    /// 最初に見つかったランタイムRendererのMaterialPropertyBlockを取得する。
    /// </summary>
    /// <param name="propertyBlock">取得したMaterialPropertyBlock</param>
    /// <returns>取得できた場合はtrue、それ以外はfalse</returns>
    private bool TryGetFirstRuntimePropertyBlock(out MaterialPropertyBlock propertyBlock)
    {
        foreach (var renderer in runtimeRenderers)
        {
            if (renderer == null)
            {
                continue;
            }

            propertyBlock = GetOrCreatePropertyBlock(renderer);
            return true;
        }

        propertyBlock = null;
        return false;
    }

    // パラメータ変更を全ランタイムオブジェクトへ一括反映するメソッド群

    /// <summary>
    /// Float系パラメータを保持し、全ランタイムオブジェクトへ反映する。
    /// </summary>
    /// <param name="propertyName">対象プロパティ名</param>
    /// <param name="value">設定する値</param>
    public void SetFloat(string propertyName, float value)
    {
        currentFloatValues[propertyName] = value;

        if (TryGetPostProcessMaterial(out var material))
        {
            if (material.HasProperty(propertyName))
            {
                material.SetFloat(propertyName, value);
            }
            return;
        }

        ApplyToRuntimeRenderers(block => block.SetFloat(propertyName, value));
        ApplyToRuntimeImages(material =>
        {
            if (material.HasProperty(propertyName))
            {
                material.SetFloat(propertyName, value);
            }
        });
    }

    /// <summary>
    /// Color系パラメータを保持し、全ランタイムオブジェクトへ反映する。
    /// </summary>
    /// <param name="propertyName">対象プロパティ名</param>
    /// <param name="value">設定する色値</param>
    public void SetColor(string propertyName, Color value)
    {
        currentColorValues[propertyName] = value;

        if (TryGetPostProcessMaterial(out var material))
        {
            if (material.HasProperty(propertyName))
            {
                material.SetColor(propertyName, value);
            }
            return;
        }

        ApplyToRuntimeRenderers(block => block.SetColor(propertyName, value));
        ApplyToRuntimeImages(material =>
        {
            if (material.HasProperty(propertyName))
            {
                material.SetColor(propertyName, value);
            }
        });
    }

    /// <summary>
    /// Int系パラメータを保持し、全ランタイムオブジェクトへ反映する。
    /// </summary>
    /// <param name="propertyName">対象プロパティ名</param>
    /// <param name="value">設定する値</param>
    public void SetInt(string propertyName, int value)
    {
        currentIntValues[propertyName] = value;

        if (TryGetPostProcessMaterial(out var material))
        {
            if (material.HasProperty(propertyName))
            {
                material.SetInt(propertyName, value);
            }
            return;
        }

        ApplyToRuntimeRenderers(block => block.SetInt(propertyName, value));
        ApplyToRuntimeImages(material =>
        {
            if (material.HasProperty(propertyName))
            {
                material.SetInt(propertyName, value);
            }
        });
    }

    /// <summary>
    /// Float系パラメータの現在値を取得する。
    /// </summary>
    /// <param name="propertyName">対象プロパティ名</param>
    /// <param name="fallback">未取得時に返す値</param>
    /// <returns>現在値、または未取得時の代替値</returns>
    public float GetFloat(string propertyName, float fallback = 0f)
    {
        if (currentFloatValues.TryGetValue(propertyName, out float cachedValue))
        {
            return cachedValue;
        }

        if (TryGetPostProcessMaterial(out var material) && material.HasProperty(propertyName))
        {
            return material.GetFloat(propertyName);
        }

        if (TryGetFirstRuntimePropertyBlock(out var propertyBlock))
        {
            return propertyBlock.GetFloat(propertyName);
        }

        if (sharedMaterials != null)
        {
            foreach (var sharedMaterial in sharedMaterials)
            {
                if (sharedMaterial != null && sharedMaterial.HasProperty(propertyName))
                {
                    return sharedMaterial.GetFloat(propertyName);
                }
            }
        }

        return fallback;
    }

    /// <summary>
    /// Color系パラメータの現在値を取得する。
    /// </summary>
    /// <param name="propertyName">対象プロパティ名</param>
    /// <param name="fallback">未取得時に返す色値</param>
    /// <returns>現在値、または未取得時の代替値</returns>
    public Color GetColor(string propertyName, Color fallback)
    {
        if (currentColorValues.TryGetValue(propertyName, out Color cachedValue))
        {
            return cachedValue;
        }

        if (TryGetPostProcessMaterial(out var material) && material.HasProperty(propertyName))
        {
            return material.GetColor(propertyName);
        }

        if (TryGetFirstRuntimePropertyBlock(out var propertyBlock))
        {
            return propertyBlock.GetColor(propertyName);
        }

        if (sharedMaterials != null)
        {
            foreach (var sharedMaterial in sharedMaterials)
            {
                if (sharedMaterial != null && sharedMaterial.HasProperty(propertyName))
                {
                    return sharedMaterial.GetColor(propertyName);
                }
            }
        }

        return fallback;
    }

    /// <summary>
    /// Int系パラメータの現在値を取得する。
    /// </summary>
    /// <param name="propertyName">対象プロパティ名</param>
    /// <param name="fallback">未取得時に返す値</param>
    /// <returns>現在値、または未取得時の代替値</returns>
    public int GetInt(string propertyName, int fallback = 0)
    {
        if (currentIntValues.TryGetValue(propertyName, out int cachedValue))
        {
            return cachedValue;
        }

        if (TryGetPostProcessMaterial(out var material) && material.HasProperty(propertyName))
        {
            return material.GetInt(propertyName);
        }

        if (TryGetFirstRuntimePropertyBlock(out var propertyBlock))
        {
            return propertyBlock.GetInt(propertyName);
        }

        if (sharedMaterials != null)
        {
            foreach (var sharedMaterial in sharedMaterials)
            {
                if (sharedMaterial != null && sharedMaterial.HasProperty(propertyName))
                {
                    return sharedMaterial.GetInt(propertyName);
                }
            }
        }

        return fallback;
    }

    /// <summary>
    /// 無効化時に生成済みランタイムリソースを解放する。
    /// </summary>
    private void OnDisable()
    {
        ReleaseRuntimeResources();
    }
}
