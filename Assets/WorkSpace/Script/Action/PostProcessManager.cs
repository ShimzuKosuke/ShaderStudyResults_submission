using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Actionシーン用のポストプロセスマネージャークラス(シングルトン)
/// </summary>
public class PostProcessManager : MonoBehaviour
{
    public static PostProcessManager Instance { get; private set; }

    /// <summary>
    /// ポストプロセス種別とマテリアルの紐付け情報
    /// </summary>
    [Serializable]
    private struct PostProcessMaterialBinding
    {
        public PostProcessEffect effect;
        public Material material;
    }

    /// <summary>
    /// 有効なポストプロセスエフェクトの種類
    /// </summary>
    public enum PostProcessEffect
    {
        ChromaticAberration,
        SobelFilter,
        Vignette
    }

    [Header("ポストプロセスマテリアル")]
    [SerializeField] private PostProcessMaterialBinding[] managedEffects;

    [Header("Renderer Feature")]
    [SerializeField] private string rendererFeatureName = "FullScreenPassRendererFeature";
    [SerializeField] private PostProcessEffect initialEffect = PostProcessEffect.ChromaticAberration;
    [SerializeField] private PostProcessEffect activeEffect = PostProcessEffect.ChromaticAberration;

    private UnityEngine.Object rendererFeature;
    private Material originalPassMaterial;
    private bool originalFeatureActive;
    private bool isInitialized;
    private bool isOriginalStateCaptured;
    private bool hasActiveManagedEffect;
    private readonly Dictionary<PostProcessEffect, Material> effectToMaterialMap = new Dictionary<PostProcessEffect, Material>();

    /// <summary>
    /// 有効な管理対象ポストプロセスがあるかどうかを返す。
    /// </summary>
    public bool HasActiveManagedPostProcess => hasActiveManagedEffect;

    /// <summary>
    /// 現在有効な管理対象ポストプロセスの種類を返す。
    /// </summary>
    public PostProcessEffect ActiveEffect => activeEffect;

    /// <summary>
    /// 初期化時にエフェクト定義テーブルを構築する。
    /// </summary>
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        RebuildEffectTable();
    }

    /// <summary>
    /// 初期エフェクトを適用する。
    /// </summary>
    private void Start()
    {
        if (!EnsureInitialized())
        {
            Debug.LogWarning("[PostProcessManager] RendererFeatureの初期化に失敗しました。");
            return;
        }

        if (!ApplyEffect(initialEffect))
        {
            Debug.LogWarning($"[PostProcessManager] 初期エフェクト '{initialEffect}' の適用に失敗しました。");
        }
    }

    /// <summary>
    /// インスペクター変更時にエフェクト定義テーブルを再構築する。
    /// </summary>
    private void OnValidate()
    {
        RebuildEffectTable();
    }

    /// <summary>
    /// アクティブなエフェクトを更新する。
    /// </summary>
    private void Update()
    {
        if (!hasActiveManagedEffect)
        {
            return;
        }

        switch (activeEffect)
        {
            case PostProcessEffect.ChromaticAberration:
                if (TryGetMaterial(activeEffect, out Material chromaticMaterial))
                {
                    float maxOffset = 0.01f;
                    float frequency = 5.0f;
                    chromaticMaterial.SetFloat("_Offset", Mathf.Abs(Mathf.Sin(Time.time * frequency) * maxOffset));
                }
                break;

            case PostProcessEffect.SobelFilter:
                break;

            case PostProcessEffect.Vignette:
                break;
        }
    }

    /// <summary>
    /// 指定したエフェクトを有効化する。
    /// </summary>
    /// <param name="effect">有効化するエフェクト種類</param>
    /// <returns>適用に成功した場合はtrue、それ以外はfalse</returns>
    public bool ApplyEffect(PostProcessEffect effect)
    {
        if (!TryGetMaterial(effect, out Material material))
        {
            Debug.LogWarning($"[PostProcessManager] エフェクト '{effect}' に対応するマテリアルが未設定です。");
            return false;
        }

        return ApplyMaterialInternal(effect, material);
    }

    /// <summary>
    /// 現在適用されている管理対象ポストプロセスを無効化する。
    /// </summary>
    public void DisableManagedPostProcess()
    {
        if (!EnsureInitialized())
        {
            return;
        }

        RestoreOriginalMaterialReference();
        SetFeatureActive(false);
        hasActiveManagedEffect = false;
    }

    /// <summary>
    /// ポストプロセスの状態を起動時点の状態に戻す。
    /// </summary>
    public void RestoreOriginalState()
    {
        if (!EnsureInitialized())
        {
            return;
        }

        RestoreOriginalMaterialReference();
        SetFeatureActive(originalFeatureActive);
        hasActiveManagedEffect = false;
    }

    /// <summary>
    /// 指定されたエフェクトに対応するマテリアルを取得する。
    /// </summary>
    /// <param name="effect">取得対象のエフェクト種類</param>
    /// <param name="material">取得したマテリアル</param>
    /// <returns>取得に成功した場合はtrue、それ以外はfalse</returns>
    private bool TryGetMaterial(PostProcessEffect effect, out Material material)
    {
        RebuildEffectTable();
        return effectToMaterialMap.TryGetValue(effect, out material) && material != null;
    }

    /// <summary>
    /// エフェクトとマテリアルの対応テーブルを再構築する。
    /// </summary>
    private void RebuildEffectTable()
    {
        effectToMaterialMap.Clear();

        if (managedEffects != null)
        {
            foreach (PostProcessMaterialBinding binding in managedEffects)
            {
                if (binding.material == null)
                {
                    continue;
                }

                effectToMaterialMap[binding.effect] = binding.material;
            }
        }
    }

    /// <summary>
    /// マテリアルを適用し、該当エフェクトを有効化する。
    /// </summary>
    /// <param name="effect">適用対象エフェクト</param>
    /// <param name="material">適用するマテリアル</param>
    /// <returns>適用に成功した場合はtrue、それ以外はfalse</returns>
    private bool ApplyMaterialInternal(PostProcessEffect effect, Material material)
    {
        if (!EnsureInitialized())
        {
            return false;
        }

        if (material == null)
        {
            return false;
        }

        SetPassMaterial(material);
        SetFeatureActive(true);
        activeEffect = effect;
        hasActiveManagedEffect = true;
        return true;
    }

    /// <summary>
    /// RendererFeatureの初期化を行う。既に初期化済みの場合は何もせずtrueを返す。初期化に失敗した場合はfalseを返す。
    /// </summary>
    /// <returns>初期化に成功した場合はtrue、それ以外はfalse</returns>
    private bool EnsureInitialized()
    {
        if (rendererFeature != null)
        {
            return true;
        }

        if (isInitialized)
        {
            return false;
        }

        isInitialized = true;

        UnityEngine.Object rendererData = ResolveCurrentRendererData();
        if (rendererData == null)
        {
            Debug.LogWarning("[PlayerDamageEffect] 現在の RenderPipeline から RendererData を取得できませんでした。");
            return false;
        }

        rendererFeature = FindRendererFeature(rendererData);
        if (rendererFeature == null)
        {
            Debug.LogWarning($"[PlayerDamageEffect] RendererFeature '{rendererFeatureName}' が見つかりませんでした。");
            return false;
        }

        EnsureDepthRequirementEnabled();
        CaptureOriginalState();
        return true;
    }

    /// <summary>
    /// RendererFeatureの元の状態(マテリアルとアクティブ状態)をキャプチャする。既にキャプチャ済みの場合は何もせず終了する。
    /// </summary>
    private void CaptureOriginalState()
    {
        if (isOriginalStateCaptured || rendererFeature == null)
        {
            return;
        }

        originalPassMaterial = GetPassMaterial();
        originalFeatureActive = GetFeatureActive();
        isOriginalStateCaptured = true;
    }

    /// <summary>
    /// RendererFeatureのpassMaterialフィールドを取得する。取得に失敗した場合はnullを返す。
    /// </summary>
    /// <returns>取得に成功した場合はMaterial、それ以外はnull</returns>
    private Material GetPassMaterial()
    {
        FieldInfo passMaterialField = rendererFeature.GetType().GetField("passMaterial", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return passMaterialField?.GetValue(rendererFeature) as Material;
    }

    /// <summary>
    /// RendererFeatureのpassMaterialフィールドを指定されたマテリアルに設定する。設定に失敗した場合は何もせず終了する。
    /// </summary>
    /// <param name="material">設定するマテリアル</param>
    private void SetPassMaterial(Material material)
    {
        FieldInfo passMaterialField = rendererFeature.GetType().GetField("passMaterial", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        passMaterialField?.SetValue(rendererFeature, material);
    }

    /// <summary>
    /// RendererFeatureのアクティブ状態を取得する。取得に失敗した場合はfalseを返す。
    /// </summary>
    /// <returns>取得に成功した場合はtrue、それ以外はfalse</returns>
    private bool GetFeatureActive()
    {
        FieldInfo activeField = rendererFeature.GetType().GetField("m_Active", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (activeField != null)
        {
            return (bool)activeField.GetValue(rendererFeature);
        }

        return false;
    }

    /// <summary>
    /// RendererFeatureの有効/無効を切り替える。
    /// </summary>
    /// <param name="isActive">有効にする場合はtrue、無効にする場合はfalse</param>
    private void SetFeatureActive(bool isActive)
    {
        MethodInfo setActiveMethod = rendererFeature.GetType().GetMethod("SetActive", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (setActiveMethod != null)
        {
            setActiveMethod.Invoke(rendererFeature, new object[] { isActive });
            return;
        }

        FieldInfo activeField = rendererFeature.GetType().GetField("m_Active", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        activeField?.SetValue(rendererFeature, isActive);
    }

    /// <summary>
    /// 元のマテリアル参照を復元(originalPassMaterialをpassMaterialに設定)する。元の状態がキャプチャされていない場合は何もせず終了する。
    /// </summary>
    private void RestoreOriginalMaterialReference()
    {
        if (!isOriginalStateCaptured)
        {
            return;
        }

        SetPassMaterial(originalPassMaterial);
    }

    /// <summary>
    /// 現在の RenderPipelineからRendererDataを取得する。取得に失敗した場合はnullを返す。
    /// </summary>
    /// <returns>取得に成功した場合は RendererData、それ以外は null</returns>
    private UnityEngine.Object ResolveCurrentRendererData()
    {
        RenderPipelineAsset renderPipelineAsset = GraphicsSettings.currentRenderPipeline;
        if (renderPipelineAsset == null)
        {
            renderPipelineAsset = GraphicsSettings.defaultRenderPipeline;
        }

        if (renderPipelineAsset == null)
        {
            return null;
        }

        FieldInfo rendererDataListField = renderPipelineAsset.GetType().GetField("m_RendererDataList", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo defaultRendererIndexField = renderPipelineAsset.GetType().GetField("m_DefaultRendererIndex", BindingFlags.Instance | BindingFlags.NonPublic);
        if (rendererDataListField == null || defaultRendererIndexField == null)
        {
            return null;
        }

        Array rendererDataList = rendererDataListField.GetValue(renderPipelineAsset) as Array;
        if (rendererDataList == null || rendererDataList.Length == 0)
        {
            return null;
        }

        int defaultRendererIndex = (int)defaultRendererIndexField.GetValue(renderPipelineAsset);
        if (defaultRendererIndex < 0 || defaultRendererIndex >= rendererDataList.Length)
        {
            defaultRendererIndex = 0;
        }

        return rendererDataList.GetValue(defaultRendererIndex) as UnityEngine.Object;
    }

    /// <summary>
    /// 指定されたRendererDataからRendererFeatureを取得する。取得に失敗した場合はnullを返す。
    /// </summary>
    /// <param name="rendererData">RendererDataオブジェクト</param>
    /// <returns>取得に成功した場合は RendererFeature、それ以外は null</returns>
    private UnityEngine.Object FindRendererFeature(UnityEngine.Object rendererData)
    {
        FieldInfo rendererFeaturesField = rendererData.GetType().GetField("m_RendererFeatures", BindingFlags.Instance | BindingFlags.NonPublic);
        if (rendererFeaturesField == null)
        {
            return null;
        }

        IList rendererFeatures = rendererFeaturesField.GetValue(rendererData) as IList;
        if (rendererFeatures == null)
        {
            return null;
        }

        foreach (object featureObject in rendererFeatures)
        {
            UnityEngine.Object feature = featureObject as UnityEngine.Object;
            if (feature == null)
            {
                continue;
            }

            if (feature.name == rendererFeatureName || feature.GetType().Name == rendererFeatureName)
            {
                return feature;
            }
        }

        foreach (object featureObject in rendererFeatures)
        {
            UnityEngine.Object feature = featureObject as UnityEngine.Object;
            if (feature != null && feature.GetType().Name.Contains("FullScreenPassRendererFeature", StringComparison.Ordinal))
            {
                return feature;
            }
        }

        return null;
    }

    /// <summary>
    /// RendererFeatureのDepth要求フラグを有効化する。設定項目が見つからない場合は何もせず終了する。
    /// </summary>
    private void EnsureDepthRequirementEnabled()
    {
        if (rendererFeature == null)
        {
            return;
        }

        FieldInfo requirementsField = rendererFeature.GetType().GetField("requirements", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (requirementsField == null)
        {
            return;
        }

        if (!(requirementsField.GetValue(rendererFeature) is int requirementsValue))
        {
            return;
        }

        const int depthFlag = 1;
        int newValue = requirementsValue | depthFlag;
        if (newValue != requirementsValue)
        {
            requirementsField.SetValue(rendererFeature, newValue);
        }
    }

    /// <summary>
    /// 破棄時にポストプロセス状態を復元する。
    /// </summary>
    private void OnDestroy()
    {
        if (rendererFeature != null && isOriginalStateCaptured)
        {
            RestoreOriginalState();
        }
    }
}
