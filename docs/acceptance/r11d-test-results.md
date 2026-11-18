# R11-D テスト結果

Run artifacts/feasibility/r11d/run-20261114。開始 HEAD f7e67aecf547069443aee77b738b6dac584b682b、.NET SDK 10.0.404、YMM4 Lite 4.57.0.1参照DLL、WARP、合成入力。baselineと最終runは別に保存。修正前 layout1-before.log は使用例外を喪失、修正後 layout1-after.log は両例外を保持。

| ID | 判定 | 範囲 |
|---|---|---|
| T01–T03 | PASS_WITH_NOTES | Git、コード、状態遷移調査。host契約未確認 |
| T04–T06 | PASS_WITH_NOTES | layout1の実Dispose後 hook、主例外保持と後続layout/format/factory。brush生成前でbrushはNOT_APPLICABLE。実Dispose失敗は未実測 |
| T07–T09 | PASS | 独立sourceの初期/描画後/失敗後Dispose |
| T10 | FAIL | source-output実Dispose後hookでOutputが解放済みwrapperを指す。実COM途中失敗ではない |
| T11–T12 | PASS_WITH_NOTES | 二重DisposeとDispose後Update現行動作。SDK host契約未確認 |
| T13–T14 | PASS_WITH_NOTES | 正常旧wrapper解放、Dispose前境界throw |
| T15 | FAIL | 旧実Dispose後hookで旧・新wrapper両方解放、Outputは解放済み旧wrapperを指す。次回Updateは成功 |
| T16 | UNVERIFIED | 実Dispose途中失敗は再現しない。境界hookを途中失敗と扱わない |
| T17 | PASS_WITH_NOTES | cleanup/Close/Target境界失敗時、旧Output維持。T15は例外 |
| T18 | NOT_RUN | 新Output公開後の失敗hookなし。実装は旧Dispose後に公開 |
| T19 | PASS_WITH_NOTES | wrapper NativePointer確認。host保持COMの寿命は未確認 |
| T20 | PASS_WITH_NOTES | layout/旧Output境界後に再描画。復元境界後はtest ownerがTargetを手動復元 |
| T21–T25 | PASS_WITH_NOTES | 公開getter/setterと独立Target正常復元、復元前hook、別domainの実EndDraw遅延エラー。復元setter自体の失敗はUNVERIFIED |
| T26–T29 | PASS_WITH_NOTES | layout1主・追加例外保持、後続layout等、借用context。実COM Dispose例外は未検証 |
| T30 | PASS | 計算器39件 |
| T31 | PASS | DirectWrite |
| T32 | PASS_WITH_NOTES | Direct2D10件/R4 byte一致。host描画ではない |
| T33 | PASS_WITH_NOTES | R5 9、R6 6、R7 6。host context未確認 |
| T34 | PASS | 7 project Release、warning 0、error 0 |
| T35–T36 | PASS | 最終diff checkと範囲確認 |
| T37 | PASS_WITH_NOTES | 本番起動・変更操作なし、全体監視なし |

R11-C baseline PASS。最終runにT10/T15の不具合を期待する再現アサーションが含まれ、プロセスexit 0は不具合解決を意味しない。EndDraw/Close HRESULTは実Direct2D、各Dispose後失敗はhook。RenderHarnessはR11-C後の回帰。ユーザーの機密パスはログ中置換。
