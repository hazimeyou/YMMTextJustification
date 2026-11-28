# YMMTextJustification

YMM4向けの文字均等配置プラグインです。文字を横に引き伸ばさず、文字間隔を調整します。既存の図形方式に加え、標準テキスト向けの映像エフェクトを開発しています。

**現在は0.2.0-preview.1の受入確認用候補です。** 標準テキスト用エフェクトはDirectWrite／Direct2Dの独立テスト済みですが、実YMM4での入力形式・保存再読込・動画出力は確認待ちです。正式公開版ではありません。

## 機能

- 通常配置／最長行に合わせる／指定幅に合わせる／先頭行に合わせる
- 追加する文字間隔の上限、最終行の扱い
- 句読点の前後を広げないオプション
- 図形方式ではテキスト・フォント・サイズ・色を設定
- 映像エフェクト方式では入力テキストの字形・フォント・サイズ・ブラシを利用

文字グループの設定項目は画面から非表示にしました。内部エディターと既存の保存データ・描画処理は残っています。

## 使い方・配布候補

導入、設定、取り外し、未対応入力は[候補版の説明](docs/release/r21-candidate-readme.md)を参照してください。映像エフェクト「文字の均等配置（試作）」の状態表示が「未適用」の場合、元画像を維持しており均等配置は行われていません。

開発参照はYMM4 Lite **4.57.0.1**、.NET SDK **10.0.404**、Windowsです。参照バージョンと実機での動作確認は区別しています。YMM4本体のDLLやVortice／SharpGenなどのSDK参照DLLは同梱しません。

## 開発

```powershell
./scripts/prepare-sdk.ps1
./scripts/validate.ps1 -ResultsDirectory .ci/results-new
```

ReleaseとReleaseTestを分離しています。Releaseにはfault hookとfriend assembly宣言を含めません。全回帰・製品DLL検査に成功した後、4ファイルのみのYMMeとSHA-256を生成します。

[CI/CD](docs/release/r17-cicd.md)と[今回のリリース準備](docs/release/r21-release-readiness.md)を参照してください。タグをpushした場合も自動生成するのは**Draft / Prerelease**です。正式公開には実機受入と公開判断が必要です。

## ライセンス

MIT License — Copyright (c) 2026 hazimeyou。[LICENSE](LICENSE)および[第三者表示](THIRD_PARTY_NOTICES.md)を参照してください。

## 更新履歴

- 0.2.0-preview.1候補：標準テキスト向けエフェクト、句読点オプション、設定名短縮、文字グループの画面非表示。
- 直前の修正：未設定フォント・不正サイズの非破壊的な描画時フォールバック。
- 過去のグループ機能と保存契約：[R15/R16](docs/release/r15-advanced-layout.md)。
