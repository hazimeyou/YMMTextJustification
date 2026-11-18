# R9-B 計画

共通前提: r9a-preflight H01–H20 verified、隔離と rollback の実証、合成 project、監査可能な evidence。共通失敗: 予期しない共有書込、exception、結果不一致、rollback 不確定なら停止。共通 evidence: バージョン、合成入力、検証時刻、redacted log / screen。共通 rollback: test 資源のみ r9a-rollback に従い承認を得て処理。

| 項目 | 操作・期待 |
|---|---|
| J01–J05 | test YMM 起動、plugin 発見・load、shape 登録と追加 |
| J06–J09 | 複数行入力、最長行・固定幅・段落末尾除外の描画を比較 |
| J10–J12 | font、size、各 property を変更し再描画確認 |
| J13–J16 | Shape 切替、3 animation の multi-keyframe 編集と評価 context 再接続を比較 |
| J17–J20 | timeline preview、新規 project 保存・再読込、復元値と画面を比較 |
| J21 | synthetic project を video 出力、結果を確認 |
| J22–J23 | test plugin のみ除去、明示承認と境界確認後に rollback |

個々の操作・期待値・証拠と停止条件は R8 test ZIP の docs/ACCEPTANCE.md K01–K23 と合わせて用いる。全項目 NOT_RUN。
