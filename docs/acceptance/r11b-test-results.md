# R11-B テスト結果

証跡 `artifacts/feasibility/r11b/run-20261114`。baseline R11-A PASS。修正前の再現: close-before.log、order-before.log、commit-before.log。修正後: run-ShapeLifecycleTests.log。ログの個人パスは置換。

| ID | 状態 | 証拠・範囲 |
|---|---|---|
| T01–T04 | PASS_WITH_NOTES | Git状態、Source実行、通常Target復元。host契約未確認 |
| T05–T06 | PASS | 注入描画例外、実二重BeginDrawのEndDraw HRESULT |
| T07 | PASS_WITH_NOTES | 復元直前throwの模擬。実setter失敗ではない |
| T08 | PASS | 実二重CloseでHRESULT失敗、旧Output保持 |
| T09 | PASS_WITH_NOTES | 新wrapper Dispose直後のthrow、実Dispose失敗ではない |
| T10–T11 | PASS_WITH_NOTES | 描画または実EndDraw失敗+復元直前throw |
| T12 | NOT_APPLICABLE | 復元失敗時Closeを呼ばない順序 |
| T13–T14 | PASS_WITH_NOTES | 描画+Dispose直後throw、三重失敗の順序保持 |
| T15–T19 | PASS_WITH_NOTES | 初回・旧Outputあり失敗、更新と新wrapper破棄。実旧wrapper Dispose失敗は未確認 |
| T20–T23 | PASS_WITH_NOTES | 借用context維持、失敗後再描画、二重Dispose、Dispose後Updateの現行挙動。復元模擬失敗後はテスト所有者による手動修復が必要 |
| T24 | PARTIAL | 所有権を整理。layout/usingのDispose例外、実COM寿命とhost契約は未検証 |
| T25–T28 | PASS_WITH_NOTES | 計算器39、DirectWrite、独立描画10件とR4バイト一致、R5 9/R6 6/R7 6。host検証ではない |
| T29 | PASS | 7 project Release、警告0 エラー0 |
| T30–T31 | PASS | diff --check、変更範囲確認 |
| T32 | PASS_WITH_NOTES | 本番起動・変更なし、全面監視なし |

F01、F02、F05、F07、F08、F09、F10を実行。F03/F04/F06は該当なし（失敗前段階でCloseを実行しない）。Dispose failure は実COMの失敗ではなく解放後注入。Source 100回更新の一例は平均0.029ms、private bytes 15,364,096→15,372,288、handles 312→312。短期間でリークなしとは断定しない。
