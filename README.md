# ShaderStudyResults

ShaderLab(HLSL)を使用したカスタムシェーダーの学習成果をまとめたプロジェクトです。  
キャラクター用のシェーダーをはじめ、ポストプロセスやUI用のシェーダーなど、複数のシェーダーを実装しています。

---

## 目次
1. [開発環境・制作概要](#1-開発環境制作概要)
2. [技術的アピールポイント・主要コード](#2-技術的アピールポイント主要コード)
3. [起動方法・注意事項](#3-起動方法注意事項)
4. [操作方法](#4-操作方法)
5. [使用アセット・ライセンス情報](#5-使用アセットライセンス情報)

---

## 1. 開発環境・制作概要
* **制作体制**：個人制作
* **制作期間**：2026年8月～開発中
* **Unity バージョン**：Unity 6000.3.21f1(URP)
* **IDE**：Visual Studio Code / Visual Studio 2026
* **使用言語**：C# / ShaderLab(HLSL)
* **対応デバイス**：キーボード＆マウス

### 開発支援ツールの利用について
C#側の実装補助・シェーダー学習の教師役として、GitHub Copilot, Gemini, Claudeを使用しています。
設計の検討やシェーダーのフィードバックと改善に活用し、最終的なシェーダー実装は作者自身が行っています。

---

## 2. 技術的アピールポイント・主要コード
* **カスタムシェーダーの実装(URP)**：`Assets/WorkSpace/Shader/` に作成したシェーダーを保存しています。
* **技法の幅広さ** : トゥーン・ディゾルブ・水面・画面エフェクトなど、異なる種類のシェーダーを幅広く実装しています。
* **処理の共通化** : 学んだ技法を外部ファイルに切り出すことで、各シェーダーで同じ考え方を追いやすく、変更時の見通しをよくしています。
* **データ駆動型のシェーダー管理** : シェーダー名、カテゴリ、説明、サンプルPrefab、パラメーターをまとめることで、拡張性を高め、シェーダーの追加や変更を容易にしています。

### 主要スクリプト・シェーダーのディレクトリ構成
```text
Assets/WorkSpace/
├── Script/
│   ├── Action/             # 実際にゲームに組み込むことを想定したスクリプト群(未使用)
|   ├── DatabaseDef/        # デモ用のデータ定義
|   ├── DemoManagement/     # デモ用のシーン管理・カメラ制御
|   ├── Others/             # ScriptableRendererFeatureやその他の補助スクリプト
|   ├── Memo/               # 学習メモ
|   ├── UI/                 # UIウィジェット定義・UI制御・UI用ヘルパー
| 
└── Shader/                 # URP向けカスタムシェーダー(HLSL / ShaderLab)
    ├── Common/             # 共通化したシェーダー関数群
    └── Template/           # シェーダーのテンプレート
```

---

## 3. 起動方法・注意事項

### ビルド済み実行ファイルでプレイする場合（推奨）
1. 本リポジトリ右側の **[Releases]** ページから最新の ZIP ファイルをダウンロードし、任意のフォルダに解凍します。
2. 解凍したフォルダ内の `ASCEND.exe` をダブルクリックして起動します。
3. アンインストールする場合は、解凍したフォルダごと削除してください。

### Unity エディタでプロジェクトを開く場合
1. 本リポジトリをクローン(またはZIPダウンロード)し、Unity Hub からプロジェクトを追加します。
2. `.gitignore` により `Library/` 等のキャッシュフォルダを除外しているため、**初回起動時はアセットの再インポートに 5〜10分程度**かかる場合があります。

---

## 4. 操作方法

### キーボード＆マウス
| アクション | 操作 |
| :--- | :--- |
| カメラ回転 | `右クリック` + `マウス移動` |
| 焦点移動 | `左クリック`(モデル上の任意の位置) |
| 焦点の平行移動 | `左Shift`/`マウス中ボタン` + `マウス移動` |
| 拡大/縮小 | `マウスホイール` |
| 終了 | `Esc長押し` |

---

## 5. 使用アセット・ライセンス情報
本プロジェクトでは、以下の外部アセットを使用しています。  
※ 権利保護のため、有料アセットおよび再配布が禁止されているアセット本体は本リポジトリから除外している場合があります。  
※ 除外したアセットは、プリミティブや自作の代替UIに置き換えています。


| アセット名 | 提供元 | ライセンス | リポジトリへの同梱 | 備考 |
| :--- | :--- | :--- | :--- | :--- |
| [Flexible Color Picker](https://assetstore.unity.com/packages/tools/gui/flexible-color-picker-150497) | Ward Dehairs | Standard Unity Asset Store EULA | なし | 当リポジトリでは自作クラスで代用しています。 |
| [HQ Lion statue](https://assetstore.unity.com/packages/3d/props/exterior/hq-lion-statue-50736) | NOT_Lonely | Standard Unity Asset Store EULA | なし |
| [Skybox Series Free](https://assetstore.unity.com/packages/2d/textures-materials/sky/skybox-series-free-103633) | Avionx | Standard Unity Asset Store EULA | なし |
| [Yughues Free Sand Materials](https://assetstore.unity.com/packages/2d/textures-materials/nature/yughues-free-sand-materials-12964) | Nobiax / Yughues | Standard Unity Asset Store EULA | なし |
| [lilToon](https://booth.pm/ja/items/3087170) | lilLab (lilxyzw) | MIT License | あり | 実行ファイルにもライセンスを同梱しています。 |
| [ユニティちゃん](https://unity3d.jp/unity-chan/) | Unity Technologies Japan | [ユニティちゃんライセンス条項 3.0](https://unity3d.jp) (`© Unity Technologies Japan/UCL`) | あり | 実行ファイルにもライセンスを同梱しています。 |
