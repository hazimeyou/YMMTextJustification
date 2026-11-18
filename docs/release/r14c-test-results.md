# R14-C 内部パッケージ・検証結果

基点 def5727ea8aabc6cc4745c362ba5a8bfdbc71196、run 20261117、.NET SDK 10.0.404。ユーザーが実ホスト未受入の状態でパッケージ作成とデスクトップ配置を指示。実YMM4起動・インストールは行わない。

| 項目 | 判定・証拠 |
|---|---|
| R14-A ZIP / DLL | PASS: SHA256を実測し期待値と一致。既存ZIP不変 |
| ReleaseInspection | PASS_WITH_NOTES: 取り出したDLLを実行、known hook IL 0、friend属性なし。未知のdebug入口全体の不在は未証明 |
| LICENSE | PASS: 基点LICENSEとbyte一致、MIT copyright 2026 hazimeyou |
| ymme CRC / 構造 / hash | PASS: 4ファイルのallowlist・重複・path traversal・内容・CRC・hash。公式手順に沿うが実インストーラー未検証 |
| 再生成 | PASS: 別出力で同一SHA256 |
| 個人path scan | PASS_WITH_NOTES: C:\Users\ と /Users/<user>/ のUTF8/UTF16のみ。完全な機密検査ではない |
| Desktop | PASS: .NET DesktopDirectoryから取得、同名上書き禁止、コピーhash一致 |
| R14-A以前の回帰 | NOT_RUN: 再利用した過去の結果であり今回実行ではない |
| 実YMM4 recognition / UI / persistence / output | NOT_RUN: 指示により起動・導入せず |
| git diff --check | PASS |

アーカイブ: YMM4-TextJustification-R14C-20261117.ymme。SHA256 d1901d6ac97ed7025fe624683478347432cf3731c437485af6e1c9d7a44922ae。生成元とDesktopコピーのSHAは一致。生成スクリプト tools/release/r14c-package.py と source ZIP、run内manifestで再生成できる。LICENSEと通知は同梱したが third party / SDKの配布義務は確認継続。公開の承認ではない。
