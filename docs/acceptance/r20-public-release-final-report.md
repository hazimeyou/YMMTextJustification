# R20 v0.1.0 公開準備 — 判定資料

Instruction ID: YMMTJ-R20-PUBLIC-RELEASE-PREPARATION-20261129。日付2026-11-29。

## 総合判定

独立開発・監査・配布準備は完了候補、一般公開は受入・承認待ち。コード/配布検証と公開許可を区別する。最終clean HEADの回帰・CI・完全hashは、PR checksとGit対象外run証跡のfinal-state.jsonで確定する。この文書自身のコミットを自己参照するhashは埋め込まない。

|項目|結果・次の条件|
|---|---|
|Repository/branch|hazimeyou/YMMTextJustification / codex/ymm-text-justification-r20-public-release-preparation|
|基準main|e6d2e5f37114d110600ab87e1de69c5f65c35a19|
|含むPR #4|84820b7b5ffe9a57744c3b5ccbc29c117b232949。未マージの成果をすべて保全し、その上にR20を追加。元PR単体はHigh 2の修正が必要|
|レビュー|別Codexエージェントが2つのHighを再現、R20で修正。外部第三者の承認ではない|
|削除/維持|不要と確定したtracked fileなし、削除0。製品/テスト/CI/歴史証跡/fixture/非表示グループ編集を維持|
|履歴・セキュリティ|開始時59 commits/748 blobs、PR関連履歴、現存artifact 10件を監査。認証情報の実検出0。Gitleaks raw 1件はSDK PublicKeyToken欄の誤検知として根拠付きtriage|
|公開露出|Medium HM-01: 過去のownerパス、検証アカウント/ACL/Recovery情報の露出判断が必要。履歴改変なし|
|ライセンス|MITを維持。SDK非同梱、固定revisionの第三者MIT確認。Community参考範囲の由来確認は残件。重大違反の確認0、法的clearance未確定|
|版|初回公開0.1.0。Assembly1.0.0.0は型識別互換性のため維持、File0.1.0.0、Info0.1.0+sourceSHA。過去0.2.0-preview.2の記録は改変しない|
|README/説明|通常プラグインとして導入・更新・両方式・制限・Issues・MITを整理。旧候補のプレビュー報告と現候補の未検証を明示|
|YMMe|YMMTextJustification-v0.1.0.ymme、plugin DLL+README+LICENSE+NOTICEのみ。manifestとSHA256SUMSにソース/4files/hashを固定|
|回帰|エフェクト56、計算器39、描画10case、lifecycle/state/Animation/SDK JSON/editor/ReleaseInspection。詳細はtest-resultsを参照|
|GitHub|作業branchのみ通常Push・main向けPRを作成する。PR #4との依存を記載。main/PR #4はマージしない|
|実機|v0.1.0候補ではNOT_RUN。YMMTestLabManager経由の承認・隔離・leaseとS01〜S09が必要。R9-B NOT_READY|
|動画・X|約4分の構成、タイトル/説明/任意親作品登録/事前告知/公開告知/公式条件リンクを作成。投稿なし|
|1か月計画|公開日D0から運用。不具合は0.1.1等、必要な追加は別判断。v1.0.0は実機受入/重大不具合0/ユーザー承認が条件|
|安全|本番YMM4/VM/NIC/Checkpoint/Queue/lease/ACL/既存process/Recoveryを操作しない。Public化/タグ/Release/SNS投稿なし|

## 残件・優先順位

1. v0.1.0固定候補の最終CIとhashを確認する。R20修正込みPRをレビューし、マージ判断はユーザーが行う。
2. 履歴中のHM-01露出を許容するか、Community参照範囲の由来/権利を確認する。秘密情報や実質的な第三者コード取り込みが新たに確認された場合は公開を停止する。
3. YMMTestLabManagerの承認済み隔離でS01〜S09を実行する。保存/再読込・Animation・短い動画出力・更新/rollback・正常終了を記録する。
4. Public化とv0.1.0 Release公開を別々に承認する。タグ/Draft/公開は本工程では実施しない。

## 公開可否

- v0.1.0の独立した準備資料と内部候補: 作成対象。最終検証結果はrun証跡/PRへ固定。
- Public化: 現時点で無条件承認できない。履歴露出・由来の確認とユーザー判断待ち。
- Release公開: NOT_READY。実機受入が未完了。v0.1.0は初期公開版だが未検証成功とは扱わない。
- v1.0.0: 公開後約1か月を目安に判断し、経過だけでは公開しない。

## 関連資料

- [公開前監査](../release/r20-public-audit.md)
- [テスト結果](r20-public-release-test-results.md)
- [実機受入](r20-v0.1.0-host-acceptance.md)
- [リリース説明](../release/v0.1.0-release-notes.md)
- [動画・告知](../promotion/v0.1.0-video-and-social.md)
- [公開後計画](../planning/v0.1.0-first-month.md)
