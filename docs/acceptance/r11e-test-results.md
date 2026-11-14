# R11-E テスト結果

Run artifacts/feasibility/r11e/run-20261114。開始HEAD 1f62332b2f5fbfabd7865e56e15d6f773d4c4a2f、SDK 10.0.404、YMM4 Lite 4.57.0.1 SDK参照、WARP。before.logのR11-D再現は終了コード0でも問題を観測した記録。run-ShapeLifecycleTests.logは修正後の明示assert。

| ID | 状態と範囲 |
|---|---|
| T01–T02 | PASS | GitとR11-D再現。before.logは旧/新解放済み、Source Output解放済みを観測 |
| T03–T10 | PASS_WITH_NOTES | 初回/連続更新、描画・実EndDraw・実Close・Target前hook・一時cleanup後hookの失敗。実Target復元setterは未確認 |
| T11 | PASS | 公開前hook失敗時は旧Output保持・pending破棄。公開後かつ旧Dispose前hook失敗時は新Output保持、旧wrapperはfixtureが解放 |
| T12 | PASS_WITH_NOTES | 旧wrapper Dispose後hookの例外時、新Output公開済みで有効、再描画可能 |
| T13 | UNVERIFIED | 実COM Dispose途中失敗。前後hookと混同しない |
| T14–T16 | PASS_WITH_NOTES | 後hook実測で解放済みOutputなし、Source再Disposeは切離しwrapperに再試行しない。実COM途中は未確認 |
| T17–T22 | PASS_WITH_NOTES | 初期/描画後Dispose、前hook失敗、後hook失敗、Output未設定、二重Dispose、Dispose後Update現行動作。host契約未確認 |
| T23–T25 | PASS_WITH_NOTES | 後hook例外後再描画、borrowed context、既存複合例外。復元前hook失敗時はtest owner手動復元後 |
| T26 | PASS | 計算器39/39 |
| T27 | PASS | DirectWrite probe |
| T28 | PASS_WITH_NOTES | 独立Direct2D 10/10、R4 PNG byte一致。host描画でない |
| T29 | PASS_WITH_NOTES | R5 9/R6 6/R7 6、host context未確認 |
| T30 | PASS | 7 project Release 0 warning / 0 error |
| T31–T32 | PASS | 最終diff checkと範囲確認 |
| T33 | PASS_WITH_NOTES | 本番起動・変更操作なし、環境全体の監視なし |

旧Output後hookは実Dispose完了後の模擬例外、Source後hookも同様。実APIエラーは既存の二重BeginDraw/Closeとcross-domain SetTarget後EndDrawであり、hookと区別する。layout1の既存複合例外試験も実行。テストプロセスの成功をhost受入成功としない。
