# R10 検証

| 項目 | 状態・範囲 |
|---|---|
| T01 layout / T04 Unicode / T05 paragraphs / T06–T09 | PASS: 既存27と追加12、合計39件、0 FAIL |
| T02 DirectWrite | PASS: 実フォント probe、利用環境限定 |
| T03 Direct2D | PASS_WITH_NOTES: 10ケースの非空 ink / 外周検査と R4 PNG byte一致。ShapeSource 実行ではない |
| T10 長文 | PASS: 計算器10000要素、独立描画100日本語文字 |
| T11 極端幅 / T12 不正値 | PASS: 固定幅超過・上限・NaN・無限値・有限advance合計のoverflow |
| T13 Animation / T14 SharedDataStore | PASS_WITH_NOTES: R5 9、R6 6、R7 6、host context 自動接続と serialization 未確認 |
| T15 Shape API | PASS_WITH_NOTES: public SDK 参照で build と state tests、実 host load 未実施 |
| T16 Release build | PASS: 5 projects 0 warning / 0 error |
| T17 diff check / T18 scope | 作業完了時に確認、記録は最終報告 |

overflow の修正前 test は 36 PASS / 1 FAIL（before-fix.log）、修正後は39 PASS / 0 FAIL。logs は ../../artifacts/feasibility/r10/。生成 PNG は repository に追加しない。
