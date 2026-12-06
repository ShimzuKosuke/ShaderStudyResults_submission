using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// シェーダオブジェクトを表示するためのデモビューアクラス(シングルトン)
/// </summary>
public class DemoViewer : MonoBehaviour
{
    public static DemoViewer Instance { get; private set; }

    [Header("デモ表示用のカメラ")]
    [SerializeField] private Camera demoCamera;

    [Header("スクリプト参照")]
    [SerializeField] private ParameterUIController parameterUIController;
    [SerializeField] private ShaderDetailsController shaderDetailsController;
    [SerializeField] private DemoPostProcessController postProcessController;
    [SerializeField] private R3DRaycaster r3dRaycaster;

    [Header("ポストプロセス")]
    [SerializeField] private bool keepPostProcessOnShaderSwitch;

    private ShaderObject currentShader;
    private int currentShaderIndex = 0;
    private int currentModelIndex = 0;

    public ShaderObject CurrentShader => currentShader;

    /// <summary>
    /// シングルトン初期化とポストプロセスコントローラの準備を行う。
    /// </summary>
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        postProcessController = GetComponent<DemoPostProcessController>();
        if (postProcessController == null)
        {
            postProcessController = gameObject.AddComponent<DemoPostProcessController>();
        }
    }

    /// <summary>
    /// 初期シェーダーとカメラ設定を適用する。
    /// </summary>
    void Start()
    {
        if (!demoCamera)
        {
            Debug.LogWarning("[DemoViewer] デモ表示用のカメラが設定されていません。");
        }
        else
        {
            demoCamera.enabled = true;
            EnsureDepthTextureEnabled();
            BindRaycasterToDemoCamera();
        }

        currentModelIndex = 0;
        currentShaderIndex = 0;
        currentShader = ShaderDemoDatabase.Instance.GetShaderObjectByIndex(currentShaderIndex);
        if(!currentShader)
        {
            Debug.LogWarning("[DemoViewer] 初期状態でシェーダーオブジェクトが取得できませんでした。");
            return;
        }
        SetCurrentShader(currentShader);
    }

    /// <summary>
    /// キー入力に応じてモデルとシェーダーの切り替えを行う。
    /// </summary>
    void Update()
    {
        if (currentShader == null)
        {
            return;
        }

        EnsureDepthTextureEnabled();

        var runtimeSampleObjects = ShaderDemoDatabase.Instance.GetRuntimeSampleObjects(currentShader);
        if (runtimeSampleObjects.Count == 0 && !currentShader.IsPostProcessing)
        {
            return;
        }

#if UNITY_EDITOR // 使っていない機能なので、一時的にエディタ専用にしておく
        if(Input.GetKeyDown(KeyCode.RightArrow) && runtimeSampleObjects.Count > 0)
        {
            currentModelIndex++;
            if (currentModelIndex >= runtimeSampleObjects.Count)
            {
                currentModelIndex = 0;
            }
            ShowModel(currentModelIndex);
            Debug.Log($"[DemoViewer] 現在のモデルインデックス: {currentModelIndex}");
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow) && runtimeSampleObjects.Count > 0)
        {
            currentModelIndex--;
            if (currentModelIndex < 0)
            {
                currentModelIndex = runtimeSampleObjects.Count - 1;
            }
            ShowModel(currentModelIndex);
            Debug.Log($"[DemoViewer] 現在のモデルインデックス: {currentModelIndex}");
        }
#endif
    }

    /// <summary>
    /// 現在のシェーダーオブジェクトを設定し、最初のモデルを表示する
    /// </summary>
    /// <param name="shader">設定するシェーダーオブジェクト</param>
    public void SetCurrentShader(ShaderObject shader)
    {
        if(!shader)
        {
            Debug.LogWarning("[DemoViewer] 渡されたシェーダーオブジェクトがnullです。");
            return;
        }

        int shaderIndex = ShaderDemoDatabase.Instance.GetAllShaderObjects().IndexOf(shader);
        if (shaderIndex >= 0)
        {
            currentShaderIndex = shaderIndex;
        }

        currentShader = shader;
        currentModelIndex = 0;

        if (shader.IsPostProcessing)
        {
            currentShader.ApplyCurrentParameters();
            if (postProcessController != null)
            {
                postProcessController.ApplyPostProcess(shader);
            }
        }
        else
        {
            if (postProcessController != null && !keepPostProcessOnShaderSwitch)
            {
                postProcessController.DisableManagedPostProcess();
            }
            currentShader.ApplyCurrentParameters();
        }

        HideAllModels();
        ShowModel(currentModelIndex);
    }

    /// <summary>
    /// 指定されたモデルインデックスのモデルを表示し、他のモデルを非表示にする
    /// </summary>
    /// <param name="modelIndex">表示するモデルのインデックス</param>
    public void ShowModel(int modelIndex)
    {
        if (currentShader == null)
        {
            Debug.LogWarning("[DemoViewer] 現在のシェーダーが設定されていません。");
            return;
        }

        var runtimeSampleObjects = ShaderDemoDatabase.Instance.GetRuntimeSampleObjects(currentShader);
        if (runtimeSampleObjects.Count == 0)
        {
            if (!currentShader.IsPostProcessing)
            {
                Debug.LogWarning($"[DemoViewer] 表示可能なモデルがありません: {currentShader.ShaderName}");
            }
        }
        else
        {
            for(int i = 0; i < runtimeSampleObjects.Count; i++)
            {
                GameObject model = runtimeSampleObjects[i];
                if (model != null)
                {
                    model.SetActive(i == modelIndex);
                }
            }
        }

        parameterUIController.BuildUI(currentShader);
        shaderDetailsController.BuildDatails(currentShader);
    }

    /// <summary>
    /// すべてのモデルを非表示にする
    /// </summary>
    public void HideAllModels()
    {
        foreach (var shaderObject in ShaderDemoDatabase.Instance.AllShaderObjects)
        {
            foreach (var model in ShaderDemoDatabase.Instance.GetRuntimeSampleObjects(shaderObject))
            {
                if (model != null) model.SetActive(false);
            }
        }
    }

    /// <summary>
    /// デモ表示用のカメラを取得する
    /// </summary>
    /// <returns>デモ表示用のカメラ</returns>
    public Camera GetDemoCamera()
    {
        return demoCamera;
    }

    /// <summary>
    /// シェーダー切り替え時にポストプロセスを維持するかを取得する。
    /// </summary>
    /// <returns>維持する場合はtrue、それ以外はfalse</returns>
    public bool GetKeepPostProcessOnShaderSwitch()
    {
        return keepPostProcessOnShaderSwitch;
    }

    /// <summary>
    /// 管理対象として現在適用されているポストプロセス用の ShaderObject を取得する。
    /// 適用されていない場合は null を返す。
    /// </summary>
    /// <returns>現在の管理対象ポストプロセスの ShaderObject、なければ null</returns>
    public ShaderObject GetActiveManagedPostProcessShader()
    {
        return postProcessController != null ? postProcessController.CurrentShaderObject : null;
    }

    /// <summary>
    /// シェーダー切り替え時にポストプロセスを維持するかを設定する。
    /// </summary>
    /// <param name="value">維持する場合はtrue</param>
    public void SetKeepPostProcessOnShaderSwitch(bool value)
    {
        keepPostProcessOnShaderSwitch = value;
    }

    /// <summary>
    /// 管理対象のポストプロセスが現在有効かを返す。
    /// </summary>
    /// <returns>有効なポストプロセスがある場合はtrue</returns>
    public bool HasActivePostProcess()
    {
        return postProcessController != null && postProcessController.HasActiveManagedPostProcess;
    }

    /// <summary>
    /// 現在有効な管理対象ポストプロセスを無効化し、関連UIを更新する。
    /// </summary>
    public void DisableActivePostProcess()
    {
        if (postProcessController == null)
        {
            return;
        }

        postProcessController.DisableManagedPostProcess();

        if (currentShader != null)
        {
            parameterUIController.BuildUI(currentShader);
            shaderDetailsController.BuildDatails(currentShader);
        }
    }

    /// <summary>
    /// デモカメラで深度テクスチャを利用できるように設定する。
    /// </summary>
    private void EnsureDepthTextureEnabled()
    {
        if (demoCamera == null)
        {
            return;
        }

        demoCamera.depthTextureMode |= DepthTextureMode.Depth;

        if (demoCamera.TryGetComponent(out UniversalAdditionalCameraData cameraData))
        {
            cameraData.requiresDepthTexture = true;
        }
    }

    /// <summary>
    /// R3DRaycasterに現在のデモカメラを連携する。
    /// </summary>
    private void BindRaycasterToDemoCamera()
    {
        if (r3dRaycaster == null)
        {
            r3dRaycaster = FindObjectOfType<R3DRaycaster>();
        }

        if (r3dRaycaster != null)
        {
            r3dRaycaster.SetMainCamera(demoCamera);
        }
    }

    /// <summary>
    /// 現在表示中のシェーダーパラメータを初期値に戻す。
    /// </summary>
    public void ResetCurrentShaderParameters()
    {
        if (currentShader == null)
        {
            Debug.LogWarning("[DemoViewer] リセット対象のシェーダーが設定されていません。");
            return;
        }

        currentShader.ApplyDefaultParameters();
        parameterUIController.BuildUI(currentShader);
        shaderDetailsController.BuildDatails(currentShader);
    }

    /// <summary>
    /// 現在表示中のシェーダーパラメータを推奨値に設定する。
    /// </summary>
    public void ApplyCurrentShaderRecommendedParameters()
    {
        if (currentShader == null)
        {
            Debug.LogWarning("[DemoViewer] 推奨値適用対象のシェーダーが設定されていません。");
            return;
        }

        currentShader.ApplyRecommendedParameters();
        parameterUIController.BuildUI(currentShader);
        shaderDetailsController.BuildDatails(currentShader);
    }

    /// <summary>
    /// 破棄時にシングルトン参照を解放する。
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}

