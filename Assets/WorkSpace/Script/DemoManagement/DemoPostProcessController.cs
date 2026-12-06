using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;

/// <summary>
/// DemoViewerのポストプロセスを管理するコントローラクラス
/// </summary>
public class DemoPostProcessController : MonoBehaviour
{
    [Header("ポストプロセス設定")]
    [SerializeField] private string rendererFeatureName = "FullScreenPassRendererFeature";

    private UnityEngine.Object rendererFeature;
    private Material originalPassMaterial;
    private bool originalFeatureActive;
    private ShaderObject currentShaderObject;
    private bool isInitialized;
    private bool isOriginalStateCaptured;

    public bool HasActiveManagedPostProcess => currentShaderObject != null;
    public ShaderObject CurrentShaderObject => currentShaderObject;

    /// <summary>
    /// 指定されたShaderObjectのポストプロセスを適用する。ShaderObjectがポストプロセスを持たない場合は何もせずfalseを返す。
    /// </summary>
    /// <param name="shaderObject">適用するShaderObject</param>
    /// <returns>ポストプロセスが適用された場合はtrue、それ以外はfalse</returns>
    public bool ApplyPostProcess(ShaderObject shaderObject)
    {
        if (shaderObject == null || !shaderObject.IsPostProcessing)
        {
            return false;
        }

        if (!EnsureInitialized())
        {
            return false;
        }

        Material material = shaderObject.GetRuntimePostProcessMaterial();
        if (material == null)
        {
            Debug.LogWarning($"[DemoPostProcessController] PostProcessing 用マテリアルが未設定です: {shaderObject.ShaderName}");
            return false;
        }

        SetPassMaterial(material);
        SetFeatureActive(true);
        currentShaderObject = shaderObject;
        return true;
    }

    /// <summary>
    /// 現在適用されているポストプロセスを無効化し、ポストプロセスが無効な状態に戻す
    /// </summary>
    public void DisableManagedPostProcess()
    {
        if (!EnsureInitialized())
        {
            return;
        }

        RestoreOriginalMaterialReference();
        SetFeatureActive(false);
        currentShaderObject = null;
    }

    /// <summary>
    /// 現在のポストプロセスを無効化し、初期のマテリアルと状態に戻す。初期状態がキャプチャされていない場合は何もせず終了する。
    /// </summary>
    public void RestoreOriginalState()
    {
        if (!EnsureInitialized())
        {
            return;
        }

        RestoreOriginalMaterialReference();
        SetFeatureActive(originalFeatureActive);
        currentShaderObject = null;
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
            Debug.LogWarning("[DemoPostProcessController] 現在の RenderPipeline から RendererData を取得できませんでした。");
            return false;
        }

        rendererFeature = FindRendererFeature(rendererData);
        if (rendererFeature == null)
        {
            Debug.LogWarning($"[DemoPostProcessController] RendererFeature '{rendererFeatureName}' が見つかりませんでした。");
            return false;
        }

        EnsureDepthRequirementEnabled();
        CaptureOriginalState();
        return true;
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
    /// RendererFeatureのDepth要求フラグを有効化する。設定項目が見つからない場合は何もせず終了する。
    /// </summary>
    private void EnsureDepthRequirementEnabled()
    {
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
    /// RendererFeatureのアクティブ状態を設定する。設定に失敗した場合は何もせず終了する。
    /// </summary>
    /// <param name="isActive">設定するアクティブ状態</param>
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

    private void OnDestroy()
    {
        if (rendererFeature != null && isOriginalStateCaptured)
        {
            RestoreOriginalState();
        }
    }
}
