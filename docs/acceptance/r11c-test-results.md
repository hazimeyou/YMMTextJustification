# R11-C 実行結果

Run `artifacts/feasibility/r11c/run-20261114`。開始 HEAD 098cc6ba8205ca44473c103f740679aa6c403f2b、専用worktree、.NET SDK 10.0.404、YMM4 Lite 4.57.0.1 SDK参照、WARP。R11-B baseline 成功。

| ID | 判定 | 範囲 |
|---|---|---|
| T01–T04 | PASS_WITH_NOTES | git/ baseline /公開契約、別resource-domain SetTarget の実遅延エラー 0x88990012。元Target復元の実失敗ではない |
| T05 | PASS_WITH_NOTES | 復元前hook。実setter自体の失敗でない |
| T06–T09 | PASS_WITH_NOTES | layout/format/brush/new command list の Dispose後 hook、実COM Dispose途中失敗でない |
| T10–T13 | PASS_WITH_NOTES | 3 layoutの先頭・中間の複数hook失敗と後続、factoryの最後のhook失敗。実Dispose成功後の模擬例外 |
| T14–T20 | PASS_WITH_NOTES | 描画・EndDraw実失敗・Close/Target境界模擬＋layout hook、主例外と追加例外を順に保持。factoryまで後続解放試行 |
| T21–T24 | PASS_WITH_NOTES | 旧Output正常解放、Dispose前模擬失敗、layout hook失敗時旧Output保持。実旧Output Dispose途中失敗は未検証 |
| T25–T28 | PASS_WITH_NOTES | 借用context維持、例外後再描画、二重Dispose、Dispose後Updateの従来挙動。復元境界失敗後は手動修復 |
| T29 | PASS | 計算器39件 |
| T30 | PASS | DirectWrite probe |
| T31 | PASS_WITH_NOTES | 独立Direct2D 10ケース、R4とbyte一致、host描画ではない |
| T32 | PASS_WITH_NOTES | R5 9、R6 6、R7 6、host context未確認 |
| T33 | PASS | 7 project Release、0 warnings / 0 errors |
| T34–T35 | PASS | 最終diff checkと変更範囲 |
| T36 | PASS_WITH_NOTES | 本番起動・変更操作なし、環境全体の監視ではない |

修正前: cleanup-before.log、layout後hookの1回目で主例外喪失・残りlayout未試行。extended.logは修正途中、layout後hook例外発生時に新Outputが既に公開された観測。最終 final-lifecycle.log では旧Output保持。テスト用hookは実COM処理後に発生し、実Dispose失敗の観測ではない。cleanup途中の仮定なしに実COM解放成功を断定しない。
