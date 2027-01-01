# DeepL10M

Windows 10 Mobile (1709 / Lumia 950) 向けの軽量 Metro 風 DeepL API 翻訳 UWP アプリです。

![DeepL10M メイン画面](docs/main.jpg)

![DeepL10M 設定画面](docs/settings.jpg)

## 主な機能

- **DeepL API Free / Pro 対応**（`/v2/translate`、末尾 `:fx` で Free プラン自動判定、`/v2/usage` で使用量確認）
- **キーなしモード（MyMemory 公開 API）**（設定画面から切替可能、500 文字まで）
- **Metro × DeepL 風の軽量ネイティブ UI**（パッケージサイズ約 665 KB）
  - 言語選択・自動検出・入替（`⇄`）
  - 貼り付け / コピー / クリア
  - 語調設定（`default` / `more` / `less`）
  - 翻訳履歴（端末内 `history.json`、最大 100 件）
  - ネイティブ UWP `CommandBar`（`翻訳` / `入替` / `コピー` / `設定`、`翻訳履歴` / `入力を消去`）

## 動作環境

- Windows 10 Mobile 1703 / 1709（`10.0.15063.0` 以降、ARM）
- 依存フレームワーク:
  - `Microsoft.NET.Native.Framework.1.7`
  - `Microsoft.NET.Native.Runtime.1.7`
  - `Microsoft.VCLibs.140.00`

## 注意

このリポジトリは **Private** 運用前提です。API キーを含むビルドや設定は公開リポジトリへアップロードしないでください。
