using UnityEngine;
using System.Linq;
using System.Collections.Generic;
using System;
using TMPro;
using UnityEngine.UI;
using UnityEngine.UIElements;

/// <summary>
/// ShaderObjectのパラメータに応じてUIを生成するコントローラクラス。
/// シェーダーの切り替え頻度が低いため、都度生成と破棄を行う設計にしている。
/// </summary>
public class ParameterUIController : MonoBehaviour
{
    /// <summary>
    /// パラメータ表示対象のタブ種別を表す。
    /// </summary>
    private enum ParameterDisplayTab
    {
        Main,
        Sub
    }

    /// <summary>
    /// パラメータ型と対応するウィジェットプレハブの組み合わせを表す。
    /// </summary>
    [Serializable]
    public struct WidgetPrefabEntry
    {
        public ShaderParameterType type;
        public GameObject prefab;
    }

    [Header("UIプレハブ設定")]
    [SerializeField] private ScrollRect scrollView;   // パラメータリストのスクロールビュー
    [SerializeField] private Transform contentParent; // 生成先(ScrollViewのContentなど)
    [SerializeField] private List<WidgetPrefabEntry> widgetPrefabs;
    [SerializeField] private UnityEngine.UI.Button btn_paramReset;
    [SerializeField] private UnityEngine.UI.Button btn_paramRecommended;
    [SerializeField] private GameObject postProcessOptionTogglePrefab;
    [SerializeField] private GameObject postProcessDisableButtonPrefab;
    [SerializeField] private GameObject tabButtonRoot;
    [SerializeField] private ParameterTabButtonWidget mainTabButton;
    [SerializeField] private ParameterTabButtonWidget subTabButton;
    [SerializeField] private string mainTabLabelText = "メインパラメータ";
    [SerializeField] private string subTabLabelText = "サブパラメータ";

    [Header("Tooltip")]
    [SerializeField] private TMP_FontAsset tooltipFont;
    [Min(0f)][SerializeField] private float tooltipHoverDelaySeconds = 0.5f;

    private Dictionary<ShaderParameterType, GameObject> prefabMap;
    private readonly List<GameObject> spawnedWidgets = new List<GameObject>();
    private ParameterDisplayTab currentTab = ParameterDisplayTab.Main;

    /// <summary>
    /// プレハブ参照辞書とツールチップ表示先を初期化する。
    /// </summary>
    void Awake()
    {
        prefabMap = widgetPrefabs.ToDictionary(entry => entry.type, entry => entry.prefab);
        TooltipPresenter.SetDefaults(tooltipFont, tooltipHoverDelaySeconds);
        var tooltipPresenter = TooltipPresenter.EnsureFor(transform);
        if (tooltipPresenter != null)
        {
            tooltipPresenter.Configure(tooltipFont, tooltipHoverDelaySeconds);
        }
    }

    /// <summary>
    /// 補助ボタンのイベント購読を設定する。
    /// </summary>
    void Start()
    {
        if (btn_paramReset && DemoViewer.Instance)
        {
            btn_paramReset.onClick.AddListener(DemoViewer.Instance.ResetCurrentShaderParameters);
        }
        else
        {
            Debug.LogWarning("[ParameterUIController] btn_paramReset または DemoViewer.Instance が設定されていません。");
        }

        if (btn_paramRecommended && DemoViewer.Instance)
        {
            btn_paramRecommended.onClick.AddListener(DemoViewer.Instance.ApplyCurrentShaderRecommendedParameters);
        }
        else
        {
            Debug.LogWarning("[ParameterUIController] btn_paramRecommended または DemoViewer.Instance が設定されていません。");
        }
    }

    /// <summary>
    /// 指定されたShaderObjectの持つパラメータに応じてUIを生成する。
    /// </summary>
    /// <param name="shader">UIを生成する対象のShaderObject</param>
    public void BuildUI(ShaderObject shader)
    {
        Clear();
        SetTabButtonsVisible(false);

        if (shader == null)
        {
            return;
        }

        var activePostShader = ResolveActiveSubParameterShader(shader);
        bool hasSubParameter = activePostShader != null;
        if (!hasSubParameter)
        {
            currentTab = ParameterDisplayTab.Main;
        }

        BuildSupplementalUI(shader, hasSubParameter, activePostShader);

        ShaderObject displayShader = ResolveDisplayShader(shader, activePostShader, hasSubParameter);
        BuildParameterWidgets(displayShader);

        // スクロールバーを最上部にリセットする
        if(scrollView != null)
        {
            scrollView.verticalNormalizedPosition = 1f;
        }
    }

    /// <summary>
    /// パラメータ一覧の前後に配置する補助UIを生成する。
    /// </summary>
    /// <param name="shader">現在選択中のShaderObject</param>
    private void BuildSupplementalUI(ShaderObject shader, bool hasSubParameter, ShaderObject activePostShader)
    {
        if (shader == null || DemoViewer.Instance == null)
        {
            return;
        }

        if (hasSubParameter)
        {
            InstantiateSupplementalWidget(postProcessDisableButtonPrefab, widgetObject =>
            {
                var widget = widgetObject.GetComponent<PostProcessDisableButtonWidget>();
                if (widget == null)
                {
                    Debug.LogWarning("[ParameterUIController] PostProcessDisableButtonWidget がプレハブに設定されていません。");
                    return;
                }

                widget.Bind(DemoViewer.Instance);
            });

            BuildTabButtons(shader, activePostShader);
        }

        if (shader.IsPostProcessing)
        {
            InstantiateSupplementalWidget(postProcessOptionTogglePrefab, widgetObject =>
            {
                var widget = widgetObject.GetComponent<PostProcessOptionToggleWidget>();
                if (widget == null)
                {
                    Debug.LogWarning("[ParameterUIController] PostProcessOptionToggleWidget がプレハブに設定されていません。");
                    return;
                }

                widget.Bind(DemoViewer.Instance);
            });
        }
    }

    /// <summary>
    /// 表示対象シェーダーのパラメータUIを生成する。
    /// </summary>
    /// <param name="displayShader">表示する ShaderObject</param>
    private void BuildParameterWidgets(ShaderObject displayShader)
    {
        if (displayShader == null)
        {
            return;
        }

        foreach (var param in displayShader.Parameters)
        {
            if (!prefabMap.TryGetValue(param.type, out var prefab))
            {
                Debug.LogWarning($"[ParameterUIController] 未対応のパラメータタイプ: {param.type}");
                continue;
            }

            var instance = Instantiate(prefab, contentParent);
            var widget = instance.GetComponent<IParameterWidget>();
            if (widget == null)
            {
                Debug.LogWarning("[ParameterUIController] IParameterWidget がプレハブに設定されていません。");
                Destroy(instance);
                continue;
            }

            widget.Bind(displayShader, param);
            spawnedWidgets.Add(instance);
        }
    }

    /// <summary>
    /// サブパラメータとして表示可能なポストプロセスシェーダーを解決する。
    /// </summary>
    /// <param name="shader">現在表示中のシェーダー</param>
    /// <returns>表示可能なサブパラメータ用 ShaderObject。なければ null</returns>
    private ShaderObject ResolveActiveSubParameterShader(ShaderObject shader)
    {
        if (shader == null || shader.IsPostProcessing || DemoViewer.Instance == null)
        {
            return null;
        }

        if (!DemoViewer.Instance.HasActivePostProcess())
        {
            return null;
        }

        return DemoViewer.Instance.GetActiveManagedPostProcessShader();
    }

    /// <summary>
    /// 現在のタブ状態から表示対象シェーダーを決定する。
    /// </summary>
    /// <param name="mainShader">メインパラメータ側のシェーダー</param>
    /// <param name="subShader">サブパラメータ側のシェーダー</param>
    /// <param name="hasSubParameter">サブパラメータ表示が可能か</param>
    /// <returns>scrollView に表示する ShaderObject</returns>
    private ShaderObject ResolveDisplayShader(ShaderObject mainShader, ShaderObject subShader, bool hasSubParameter)
    {
        if (hasSubParameter && currentTab == ParameterDisplayTab.Sub && subShader != null)
        {
            return subShader;
        }

        return mainShader;
    }

    /// <summary>
    /// ポストプロセス有効時の既存タブボタンを設定する。
    /// </summary>
    /// <param name="mainShader">メインパラメータ側シェーダー</param>
    /// <param name="subShader">サブパラメータ側シェーダー</param>
    private void BuildTabButtons(ShaderObject mainShader, ShaderObject subShader)
    {
        if (mainTabButton == null || subTabButton == null)
        {
            Debug.LogWarning("[ParameterUIController] mainTabButton または subTabButton が設定されていません。");
            return;
        }

        SetTabButtonsVisible(true);

        string mainLabel = string.IsNullOrEmpty(mainTabLabelText) ? "メインパラメータ" : mainTabLabelText;
        mainTabButton.Bind(mainLabel, currentTab == ParameterDisplayTab.Main, () =>
        {
            currentTab = ParameterDisplayTab.Main;
            Debug.Log($"[ParameterUIController] Main tab selected. CurrentTab: {currentTab}");
            BuildUI(mainShader);
        });

        string subLabel = string.IsNullOrEmpty(subTabLabelText)
            ? (subShader != null && !string.IsNullOrEmpty(subShader.ShaderName) ? $"サブ: {subShader.ShaderName}" : "サブパラメータ")
            : subTabLabelText;

        subTabButton.Bind(subLabel, currentTab == ParameterDisplayTab.Sub, () =>
        {
            currentTab = ParameterDisplayTab.Sub;
            Debug.Log($"[ParameterUIController] Sub tab selected. CurrentTab: {currentTab}");
            BuildUI(mainShader);
        });
    }

    /// <summary>
    /// タブボタンUIの表示状態を切り替える。
    /// </summary>
    /// <param name="visible">表示する場合は true</param>
    private void SetTabButtonsVisible(bool visible)
    {
        if (tabButtonRoot != null)
        {
            tabButtonRoot.SetActive(visible);
            return;
        }

        if (mainTabButton != null)
        {
            mainTabButton.gameObject.SetActive(visible);
        }

        if (subTabButton != null)
        {
            subTabButton.gameObject.SetActive(visible);
        }
    }

    /// <summary>
    /// 補助ウィジェットを生成し、必要な初期化処理を実行する。
    /// </summary>
    /// <param name="prefab">生成対象プレハブ</param>
    /// <param name="bindAction">生成直後に呼び出す初期化処理</param>
    private void InstantiateSupplementalWidget(GameObject prefab, Action<GameObject> bindAction)
    {
        InstantiateSupplementalWidget(prefab, contentParent, bindAction);
    }

    /// <summary>
    /// 指定された親オブジェクト配下に補助ウィジェットを生成し、必要な初期化処理を実行する。
    /// </summary>
    /// <param name="prefab">生成対象プレハブ</param>
    /// <param name="parent">生成先の親オブジェクト</param>
    /// <param name="bindAction">生成直後に呼び出す初期化処理</param>
    private void InstantiateSupplementalWidget(GameObject prefab, Transform parent, Action<GameObject> bindAction)
    {
        if (prefab == null)
        {
            return;
        }

        var resolvedParent = parent != null ? parent : contentParent;
        var instance = Instantiate(prefab, resolvedParent);
        bindAction?.Invoke(instance);
        spawnedWidgets.Add(instance);
    }

    /// <summary>
    /// 生成済みのUIウィジェットを全て破棄する。
    /// </summary>
    public void Clear()
    {
        foreach(var go in spawnedWidgets)
        {
            Destroy(go);
        }
        spawnedWidgets.Clear();
    }
}
