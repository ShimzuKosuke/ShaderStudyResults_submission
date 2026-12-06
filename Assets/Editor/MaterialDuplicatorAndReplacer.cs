using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class MaterialDuplicatorAndReplacer
{
    // 置換先のシェーダー名
    private const string TargetShaderName = "Universal Render Pipeline/Lit";

    // 複製したマテリアルを保存するフォルダ（プロジェクトルートからの相対パス）
    private const string OutputFolderPath = "Assets/DuplicatedMaterials";

    [MenuItem("Tools/Duplicate Materials and Replace Shader")]
    public static void ProcessSelectedPrefabs()
    {
        // ターゲットシェーダーの取得
        Shader targetShader = Shader.Find(TargetShaderName);
        if (targetShader == null)
        {
            Debug.LogError($"シェーダー '{TargetShaderName}' が見つかりませんでした。");
            return;
        }

        // 保存先フォルダがなければ作成
        if (!AssetDatabase.IsValidFolder(OutputFolderPath))
        {
            string parentFolder = Path.GetDirectoryName(OutputFolderPath);
            string folderName = Path.GetFileName(OutputFolderPath);
            AssetDatabase.CreateFolder(parentFolder, folderName);
        }

        // 選択されているGameObject（モデルまたはプレハブ）を取得
        GameObject[] selectedObjects = Selection.gameObjects;
        if (selectedObjects.Length == 0)
        {
            Debug.LogWarning("プロジェクトウィンドウでモデルまたはプレハブを選択してください。");
            return;
        }

        int processedCount = 0;

        foreach (GameObject obj in selectedObjects)
        {
            // アセットパスの取得（アセットとして存在しているモデル/プレハブか確認）
            string assetPath = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(assetPath))
            {
                Debug.LogWarning($"{obj.name} はプロジェクト内のアセットではありません。スキップします。");
                continue;
            }

            // 元のアセット処理とUndo記録のためにオブジェクトを読み込む
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(assetPath);
            Renderer[] renderers = prefabRoot.GetComponentsInChildren<Renderer>(true);

            // 同じマテリアルを複数回複製しないためのキャッシュ（元マテリアル -> 複製後マテリアル）
            Dictionary<Material, Material> materialCache = new Dictionary<Material, Material>();

            bool isModified = false;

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

                    // すでに処理・複製済みのマテリアルがあれば再利用
                    if (materialCache.TryGetValue(originalMat, out Material cachedMat))
                    {
                        newMats[i] = cachedMat;
                        continue;
                    }

                    // 1. マテリアルアセットの複製・生成
                    Material newMat = new Material(originalMat);
                    newMat.name = $"{originalMat.name}_Custom";

                    // 2. シェーダーの変更
                    newMat.shader = targetShader;

                    // 3. アセットとして保存
                    string uniquePath = AssetDatabase.GenerateUniqueAssetPath($"{OutputFolderPath}/{newMat.name}.mat");
                    AssetDatabase.CreateAsset(newMat, uniquePath);

                    materialCache[originalMat] = newMat;
                    newMats[i] = newMat;
                    isModified = true;
                }

                // 4. Rendererのマテリアル配列を置き換え
                renderer.sharedMaterials = newMats;
            }

            // 変更があった場合はプレハブアセットを保存
            if (isModified)
            {
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, assetPath);
                processedCount++;
            }

            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"処理完了: {processedCount} 個のアセットを更新し、複製マテリアルを '{OutputFolderPath}' に保存しました。");
    }
}