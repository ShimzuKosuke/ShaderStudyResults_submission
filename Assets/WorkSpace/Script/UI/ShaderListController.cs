using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ShaderObjectのリストを生成・表示するUIを制御するコントローラクラス
/// </summary>
public class ShaderListController : MonoBehaviour
{
    [Header("プレハブ参照")]
    [SerializeField] private Button shaderButtonPrefab;
    [SerializeField] private GameObject shaderCategoryTogglePrefab;

    [Header("カテゴリ画像")]
    [SerializeField] private List<ShaderCategoryIconEntry> shaderCategoryIcons = new List<ShaderCategoryIconEntry>();
    [SerializeField] private Color categoryIconColorOn = Color.white;
    [SerializeField] private Color categoryIconColorOff = new Color(1f, 1f, 1f, 0.35f);

    [Header("オブジェクト参照")]
    [SerializeField] private RectTransform shaderCategoryRoot;   // カテゴリトグルの座標基準となるオブジェクト
    [SerializeField] private RectTransform shaderCategoryParent; // カテゴリトグルの親オブジェクト
    [SerializeField] private Vector2 shaderCategorySpacing = new Vector2(160f, 0f);
    [SerializeField] private Transform shaderListContent;
    [SerializeField] private ToggleGroup shaderListToggleGroup;

    private readonly Dictionary<ShaderCategory, Toggle> categoryToggles = new Dictionary<ShaderCategory, Toggle>();
    private readonly Dictionary<ShaderCategory, Image> categoryIconImages = new Dictionary<ShaderCategory, Image>();
    private readonly List<Button> shaderButtons = new List<Button>();

    /// <summary>
    /// カテゴリフィルタとシェーダー一覧を初期化する。
    /// </summary>
    void Start()
    {
        BuildCategoryToggles();
        RefreshShaderList();
    }

    /// <summary>
    /// ShaderCategory ごとのカテゴリチェックボックスを生成する。
    /// </summary>
    private void BuildCategoryToggles()
    {
        if (shaderCategoryTogglePrefab == null)
        {
            Debug.LogWarning("[ShaderListController] カテゴリトグル用プレハブが設定されていません。");
            return;
        }

        if (shaderCategoryRoot == null)
        {
            Debug.LogWarning("[ShaderListController] カテゴリトグル配置用のルートオブジェクトが設定されていません。");
            return;
        }

        if (shaderCategoryRoot.GetComponent<Toggle>() != null)
        {
            shaderCategoryRoot.gameObject.SetActive(false);
        }

        int categoryIndex = 0;
        foreach (ShaderCategory category in Enum.GetValues(typeof(ShaderCategory)))
        {
            CreateCategoryToggle(category, categoryIndex);
            categoryIndex++;
        }
    }

    /// <summary>
    /// 指定カテゴリ用のチェックボックスを1つ生成する。
    /// </summary>
    /// <param name="category">生成対象のカテゴリ</param>
    /// <param name="categoryIndex">配置順を表すインデックス</param>
    private void CreateCategoryToggle(ShaderCategory category, int categoryIndex)
    {
        if (shaderCategoryParent == null)
        {
            Debug.LogWarning("[ShaderListController] カテゴリトグルの親オブジェクトが取得できません。");
            return;
        }

        var toggleObject = Instantiate(shaderCategoryTogglePrefab, shaderCategoryParent);
        toggleObject.name = $"tgl_category_{category}";

        var toggleRect = toggleObject.GetComponent<RectTransform>();
        if (toggleRect != null)
        {
            AlignCategoryToggle(toggleRect, categoryIndex);
        }

        var toggle = toggleObject.GetComponentInChildren<Toggle>(true);
        var label = toggleObject.GetComponentInChildren<TextMeshProUGUI>(true);
        if (toggle == null)
        {
            Debug.LogWarning($"[ShaderListController] カテゴリトグルの構成が不足しています: {category}");
            Destroy(toggleObject);
            return;
        }

        if (label != null)
        {
            label.gameObject.SetActive(false);
        }

        var iconImage = toggle.targetGraphic as Image;
        if (iconImage != null)
        {
            iconImage.sprite = GetCategoryIcon(category);
            iconImage.preserveAspect = true;
            categoryIconImages[category] = iconImage;
        }

        if (toggle.graphic != null)
        {
            toggle.graphic.gameObject.SetActive(false);
        }

        TooltipTrigger.Attach(toggleObject, GetCategoryTooltip(category));

        toggle.onValueChanged.RemoveAllListeners();
        toggle.SetIsOnWithoutNotify(true);
        UpdateCategoryToggleVisual(category, true);
        toggle.onValueChanged.AddListener(isOn => OnCategoryToggleValueChanged(category, isOn));
        categoryToggles[category] = toggle;
    }

    /// <summary>
    /// カテゴリトグルをルートオブジェクト基準の座標へ配置する。
    /// </summary>
    /// <param name="toggleRect">配置するトグルの RectTransform</param>
    /// <param name="categoryIndex">カテゴリの並び順インデックス</param>
    private void AlignCategoryToggle(RectTransform toggleRect, int categoryIndex)
    {
        if (toggleRect == null || shaderCategoryRoot == null)
        {
            return;
        }

        toggleRect.anchorMin = shaderCategoryRoot.anchorMin;
        toggleRect.anchorMax = shaderCategoryRoot.anchorMax;
        toggleRect.pivot = shaderCategoryRoot.pivot;
        toggleRect.anchoredPosition = shaderCategoryRoot.anchoredPosition + (shaderCategorySpacing * categoryIndex);
        toggleRect.localRotation = shaderCategoryRoot.localRotation;
        toggleRect.localScale = shaderCategoryRoot.localScale;
    }

    /// <summary>
    /// カテゴリトグルの状態変更時に見た目更新と一覧再描画を行う。
    /// </summary>
    /// <param name="category">変更されたカテゴリ</param>
    /// <param name="isOn">変更後の状態</param>
    private void OnCategoryToggleValueChanged(ShaderCategory category, bool isOn)
    {
        UpdateCategoryToggleVisual(category, isOn);
        RefreshShaderList();
    }

    /// <summary>
    /// 現在のカテゴリフィルタ状態に応じてシェーダー一覧を再生成する。
    /// </summary>
    private void RefreshShaderList()
    {
        if (shaderButtonPrefab == null || shaderListContent == null)
        {
            return;
        }

        ClearShaderButtons();

        var currentShader = DemoViewer.Instance != null ? DemoViewer.Instance.CurrentShader : null;
        ShaderObject firstVisibleShader = null;
        Button firstVisibleButton = null;
        Button currentShaderButton = null;

        foreach (var shader in ShaderDemoDatabase.Instance.GetAllShaderObjects())
        {
            if (!IsShaderVisible(shader))
            {
                continue;
            }

            var buttonInstance = Instantiate(shaderButtonPrefab, shaderListContent);
            shaderButtons.Add(buttonInstance);

            var label = buttonInstance.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.text = shader.ShaderName;
            }

            var toggle = buttonInstance.GetComponentInChildren<Toggle>(true);
            if (toggle != null)
            {
                toggle.group = shaderListToggleGroup;
            }

            buttonInstance.onClick.AddListener(() => OnShaderButtonClicked(shader, buttonInstance));

            if (firstVisibleShader == null)
            {
                firstVisibleShader = shader;
                firstVisibleButton = buttonInstance;
            }

            if (shader == currentShader)
            {
                currentShaderButton = buttonInstance;
            }
        }

        if (currentShaderButton != null)
        {
            SetButtonToggleState(currentShaderButton, true);
            return;
        }

        if (firstVisibleShader != null && firstVisibleButton != null && DemoViewer.Instance != null)
        {
            DemoViewer.Instance.SetCurrentShader(firstVisibleShader);
            SetButtonToggleState(firstVisibleButton, true);
        }
    }

    /// <summary>
    /// 現在表示中のシェーダーボタンだけを破棄する。
    /// </summary>
    private void ClearShaderButtons()
    {
        foreach (var shaderButton in shaderButtons)
        {
            if (shaderButton != null)
            {
                Destroy(shaderButton.gameObject);
            }
        }

        shaderButtons.Clear();
    }

    /// <summary>
    /// 指定されたシェーダーが現在のカテゴリフィルタで表示対象かどうかを返す。
    /// </summary>
    /// <param name="shader">判定対象のシェーダー</param>
    /// <returns>表示対象なら true</returns>
    private bool IsShaderVisible(ShaderObject shader)
    {
        if (shader == null)
        {
            return false;
        }

        return IsCategoryEnabled(shader.Category);
    }

    /// <summary>
    /// 指定カテゴリのチェックボックスがONかどうかを返す。
    /// </summary>
    /// <param name="category">判定対象のカテゴリ</param>
    /// <returns>カテゴリが ON の場合 true</returns>
    private bool IsCategoryEnabled(ShaderCategory category)
    {
        if (!categoryToggles.TryGetValue(category, out var toggle) || toggle == null)
        {
            return true;
        }

        return toggle.isOn;
    }

    /// <summary>
    /// 指定カテゴリに対応するアイコン画像を取得する。
    /// </summary>
    /// <param name="category">取得対象のカテゴリ</param>
    /// <returns>対応する Sprite。未設定時は null</returns>
    private Sprite GetCategoryIcon(ShaderCategory category)
    {
        for (int i = 0; i < shaderCategoryIcons.Count; i++)
        {
            var entry = shaderCategoryIcons[i];
            if (entry != null && entry.Category == category)
            {
                return entry.IconSprite;
            }
        }

        return null;
    }

    /// <summary>
    /// 指定カテゴリに対応するツールチップ文言を取得する。
    /// </summary>
    /// <param name="category">取得対象のカテゴリ</param>
    /// <returns>対応するツールチップ文言。未設定時は空文字列</returns>
    private string GetCategoryTooltip(ShaderCategory category)
    {
        for (int i = 0; i < shaderCategoryIcons.Count; i++)
        {
            var entry = shaderCategoryIcons[i];
            if (entry != null && entry.Category == category)
            {
                return entry.TooltipText;
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// 指定カテゴリトグルの画像表示を ON/OFF 状態に合わせて更新する。
    /// </summary>
    /// <param name="category">更新対象のカテゴリ</param>
    /// <param name="isOn">現在のトグル状態</param>
    private void UpdateCategoryToggleVisual(ShaderCategory category, bool isOn)
    {
        if (!categoryIconImages.TryGetValue(category, out var iconImage) || iconImage == null)
        {
            return;
        }

        iconImage.color = isOn ? categoryIconColorOn : categoryIconColorOff;
    }

    /// <summary>
    /// シェーダーボタン配下のトグル状態を更新する。
    /// </summary>
    /// <param name="button">対象のボタン</param>
    /// <param name="isOn">設定する状態</param>
    private void SetButtonToggleState(Button button, bool isOn)
    {
        if (button == null)
        {
            return;
        }

        var toggle = button.GetComponentInChildren<Toggle>(true);
        if (toggle != null)
        {
            toggle.SetIsOnWithoutNotify(isOn);
        }
    }

    /// <summary>
    /// ShaderObjectのボタンがクリックされたときの処理。
    /// 対象のShaderObjectをDemoViewerに設定し、クリックされたボタンのToggleをONにする。
    /// </summary>
    /// <param name="shader">変更先のShaderObject</param>
    /// <param name="clickedButton">クリックされたボタン。トグルの状態を変更するために使用される</param>
    private void OnShaderButtonClicked(ShaderObject shader, Button clickedButton)
    {
        DemoViewer.Instance.SetCurrentShader(shader);

        // クリックされたボタンの配下からToggleを取得する
        Toggle toggle = clickedButton.GetComponentInChildren<Toggle>();
        if (toggle != null)
        {
            toggle.isOn = true;
        }
        else
        {
            Debug.LogWarning("[ShaderListController] ボタンプレハブ内にトグルコンポーネントが見つかりません。");
        }
    }
}
