# 0.2.0-preview.1 リリース準備

## 参照と今回の変更

[YMMProjectManager release.yml](https://github.com/hazimeyou/YMMProjectManager/blob/bdf6dbd32c910bd2a9ea6432399ba40f8f1d72af/.github/workflows/release.yml)を参照した（確認日2026-11-28 JST）。タグのバージョンをビルドへ渡す、YMMeを生成する、Draft／Prereleaseを作る方針を反映した。

既存のSHA固定Actions、SDK固定とSHA-256照合、最小権限、全回帰成功を前提とするジョブ依存、4ファイルallowlist、既存Releaseの上書き拒否を維持。参照元にあるPDBやdeps.jsonの収集は、このDLLの既存監査・同梱条件に合わせて採用しない。SDK・Vortice・SharpGenのDLLは同梱しない。

`ci.yml`のworkflow_callにrelease_versionを追加し、release.ymlはタグ名を渡す。validate.ps1はvプレフィックスを除去して厳格に検証し、dotnetのプロパティ引数として渡す。タグをPowerShellのコードへ直接展開しない。既定候補バージョンは0.2.0-preview.1。保存型のAssemblyVersionは従来の1.0.0.0を維持し、InformationalVersionで候補とコミットを追跡する。

Draft作成ジョブのみcontents:write、10分timeout、タグ単位の同時実行制御を追加。自動公開は行わない。GitHubでの今回のworkflow実行はNOT_RUN。

## 成果物

- ShapePrototype.dll（Release、fault hook・friend assemblyなし）
- README.md（r21-candidate-readme.mdを同梱）
- LICENSE、THIRD_PARTY_NOTICES.md（既存の表示を維持）

生成コマンド：`./scripts/validate.ps1 -SdkDirectory .ci/sdk/extracted -ResultsDirectory .ci/NEW_RESULTS -Version v0.2.0-preview.1`。新しい結果ディレクトリを指定する。package/manifest.json、SHA256SUMS.txt、YMM4-TextJustification.ymmeを保存する。ZIPのCRC、allowlist、内容とハッシュ、既知の個人パス文字列の不在を生成スクリプトで検査する。検査はあらゆる個人情報の不存在を数学的に証明するものではないため、同梱ファイルも個別確認する。

## 公開前の最小実機チェック

1. 作業プロジェクトを保存し、更新前DLLとプロジェクトコピーで戻せることを確認する。インストーラーの導入先を本人が確認する。
2. 図形版で従来設定の描画、フォント・サイズ、短くした表示名、文字グループの非表示を確認する。
3. 標準テキストに装飾なし・左揃え・文字ごとの分割OFFでエフェクトを追加する。「適用済み」と実際の行幅を確認する。
4. 句読点設定をON/OFFし、海。や桜、夏の前後に追加間隔が入らないこと、フォント変更で元テキストの字形サイズを勝手に変えないことを確認する。
5. 非選択アイテム、保存・再読込、Animation、動画出力を同じ候補DLLで確認する。

「未適用：…」になる入力は未対応。特に装飾なしの標準テキストでも未適用なら、一般的な標準テキスト対応をうたって公開しない。標準テキスト版の公開は停止し、入力のcommand list／DrawImage／geometry等を確認する。図形版の公開可否とは分けて判断する。

既知の縁取り・影・下線・画像化・文字分割などの制限はREADMEに明記する。エフェクトの異常、保存データ破損、依存DLLロード失敗があれば公開を止める。フォントによる自然な字面の違いと、数値設定や変換行列が変わる不具合を区別する。

## 判定

独立実装・内部候補準備は完了を目指す。正式公開は**実機チェック待ち**。今回の準備指示をタグ作成・push・merge・Release公開の承認として扱わない。本番YMM4の操作、インストール、VM操作は行わない。
