using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class MaterialReplacerWindow : EditorWindow
{
    // 検索・置換対象の条件設定
    private List<Shader> sourceShaders = new List<Shader> { null }; // 変更前シェーダーリスト（複数指定可）
    private Shader targetShader;                                    // 変更先シェーダー

    // パス・命名設定
    private string outputFolderPath = "Assets/DuplicatedMaterials"; // マテリアルの保存先フォルダ
    private string suffix = "_Custom";                              // 付与するサフィックス

    private Vector2 scrollPosition;

    [MenuItem("Tools/Material Replacer Window")]
    public static void ShowWindow()
    {
        GetWindow<MaterialReplacerWindow>("Material Replacer");
    }

    private void OnGUI()
    {
        GUILayout.Label("Shader Replacement Settings", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // 1. 変更前シェーダーの設定
        EditorGUILayout.LabelField("1. Source Shaders to Replace (Matches ANY)");
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(120));

        for (int i = 0; i < sourceShaders.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            sourceShaders[i] = (Shader)EditorGUILayout.ObjectField($"Source Shader {i + 1}", sourceShaders[i], typeof(Shader), false);

            if (GUILayout.Button("-", GUILayout.Width(25)))
            {
                sourceShaders.RemoveAt(i);
                break;
            }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        if (GUILayout.Button("+ Add Source Shader"))
        {
            sourceShaders.Add(null);
        }

        EditorGUILayout.Space(15);

        // 2. 変更後シェーダーの設定
        targetShader = (Shader)EditorGUILayout.ObjectField("2. Target Shader", targetShader, typeof(Shader), false);

        EditorGUILayout.Space(10);

        // 3. 命名・パス設定
        suffix = EditorGUILayout.TextField("3. Asset Suffix", suffix);
        outputFolderPath = EditorGUILayout.TextField("4. Material Output Folder", outputFolderPath);

        EditorGUILayout.Space(20);

        // 実行ボタン
        GUI.enabled = targetShader != null && GetValidSourceShaderCount() > 0;
        if (GUILayout.Button("Duplicate Prefabs & Materials", GUILayout.Height(35)))
        {
            ProcessSelectedPrefabs();
        }
        GUI.enabled = true;

        if (targetShader == null)
        {
            EditorGUILayout.HelpBox("Target Shader を設定してください。", MessageType.Warning);
        }
        if (GetValidSourceShaderCount() == 0)
        {
            EditorGUILayout.HelpBox("Source Shader を1つ以上設定してください。", MessageType.Warning);
        }
    }

    private int GetValidSourceShaderCount()
    {
        int count = 0;
        foreach (var s in sourceShaders)
        {
            if (s != null) count++;
        }
        return count;
    }

    private void ProcessSelectedPrefabs()
    {
        // 有効な Source Shader のハッシュセットを作成（高速判定用）
        HashSet<Shader> validSourceShaders = new HashSet<Shader>();
        foreach (var shader in sourceShaders)
        {
            if (shader != null) validSourceShaders.Add(shader);
        }

        // マテリアル保存先フォルダがなければ作成
        if (!AssetDatabase.IsValidFolder(outputFolderPath))
        {
            string parentFolder = Path.GetDirectoryName(outputFolderPath);
            string folderName = Path.GetFileName(outputFolderPath);
            AssetDatabase.CreateFolder(parentFolder, folderName);
        }

        GameObject[] selectedObjects = Selection.gameObjects;
        if (selectedObjects.Length == 0)
        {
            Debug.LogWarning("Project ウィンドウで対象のモデルまたはプレハブを選択してください。");
            return;
        }

        int processedPrefabCount = 0;
        int duplicatedMaterialCount = 0;
        int replacedShaderCount = 0;

        foreach (GameObject obj in selectedObjects)
        {
            string assetPath = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(assetPath)) continue;

            // 元のプレハブの中身をメモリに読み込む
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(assetPath);
            Renderer[] renderers = prefabRoot.GetComponentsInChildren<Renderer>(true);

            // 同じマテリアルを複数回複製しないためのキャッシュ（元マテリアル -> 複製後マテリアル）
            Dictionary<Material, Material> materialCache = new Dictionary<Material, Material>();

            foreach (Renderer renderer in renderers)
            {
                Material[] sharedMats = renderer.sharedMaterials;
                Material[] newMats = new Material[sharedMats.Length];

                for (int i = 0; i < sharedMats.Length; i++)
                {
                    Material originalMat = sharedMats[i];

                    if (originalMat == null)
                    {
                        newMats[i] = null;
                        continue;
                    }

                    // すでに複製済みのマテリアルがあれば再利用
                    if (materialCache.TryGetValue(originalMat, out Material cachedMat))
                    {
                        newMats[i] = cachedMat;
                    }
                    else
                    {
                        // 1. マテリアルアセットの複製（対象シェーダーでなくてもすべて複製）
                        Material newMat = new Material(originalMat);
                        newMat.name = $"{originalMat.name}{suffix}";

                        // 2. 変更前シェーダーと一致した場合のみ、シェーダーを置き換える
                        if (validSourceShaders.Contains(originalMat.shader))
                        {
                            newMat.shader = targetShader;
                            replacedShaderCount++;
                        }

                        // 3. アセットとして保存
                        string uniqueMatPath = AssetDatabase.GenerateUniqueAssetPath($"{outputFolderPath}/{newMat.name}.mat");
                        AssetDatabase.CreateAsset(newMat, uniqueMatPath);

                        materialCache[originalMat] = newMat;
                        newMats[i] = newMat;
                        duplicatedMaterialCount++;
                    }
                }

                // 複製したマテリアル群をRendererにセット
                renderer.sharedMaterials = newMats;
            }

            // --- プレハブ自体の複製・保存処理 ---

            // 保存先パスの生成（元のプレハブと同じフォルダにサフィックス付きで保存）
            string directory = Path.GetDirectoryName(assetPath);
            string fileNameWithoutExt = Path.GetFileNameWithoutExtension(assetPath);
            string newPrefabPath = AssetDatabase.GenerateUniqueAssetPath($"{directory}/{fileNameWithoutExt}{suffix}.prefab");

            // 書き換えた状態を「新しいプレハブ」として保存（元のプレハブは変更されない）
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, newPrefabPath);

            // メモリ上のプレハブを破棄
            PrefabUtility.UnloadPrefabContents(prefabRoot);

            processedPrefabCount++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"処理完了:\n" +
                  $"- 複製したプレハブ数: {processedPrefabCount}\n" +
                  $"- 複製したマテリアル総数: {duplicatedMaterialCount}\n" +
                  $"- そのうちシェーダーを置換したマテリアル数: {replacedShaderCount}");
    }
}