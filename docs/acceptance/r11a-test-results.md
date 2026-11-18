# R11-A 検証結果

Run `artifacts/feasibility/r11a/run-20261114`。テストは WARP と合成文字列、既存SDK参照のみ。作成APIテストと internal fault injection とも同一 ShapeSource 実装を使用する。

| ID | 判定と範囲 |
|---|---|
| T01–T03 | PASS: clean基点、公開 CreateShapeSource と internal 同一実装の直接実行 |
| T04 | PASS_WITH_NOTES: テストの context は借用、SDK host lifetime は未確認 |
| T05–T06 | PASS: 既存 target の native pointer が正常・注入例外後に一致 |
| T07 | PASS_WITH_NOTES: 例外後再描画から開始セッションの終結を観測。API呼出し回数を直接計測していない |
| T08–T09 | PASS: 開始直後 throw と二重 BeginDraw による EndDraw HRESULT 0x88990001、両方同時の例外保持 |
| T10 | NOT_RUN: command list Close failure |
| T11–T13 | PASS: 初回未生成、成功時更新、失敗時旧 Output 保持 |
| T14 | PASS_WITH_NOTES: Source 自身の旧 wrapper 解放を確認。ホストの参照契約は不明 |
| T15–T18 | PASS: 初期・成功・失敗後 Dispose、二重 Dispose |
| T19 | PASS_WITH_NOTES: Dispose後 Update は現状成功。正式契約は未確認 |
| T20–T21 | PASS: 注入例外・EndDraw失敗・複合失敗後の再描画、100回更新 |
| T22 | PASS_WITH_NOTES: wrapper Disposeと context 利用継続。全ネイティブ資源の解放数・長期 leak は未測定 |
| T23–T27 | PASS_WITH_NOTES: 計算器39、DirectWrite、独立10画像(R4 byte一致)、R5 9/R6 6/R7 6状態・Animation。ホスト実績ではない |
| T28 | PASS: 7 project Release build、警告0・エラー0 |
| T29 | PASS: 最終差分の git diff --check |
| T30 | PASS_WITH_NOTES: 本番起動・設定変更なし。全体監視ではない |

Memory: 20 warm-up、強制 GC、実 Source Update 100回、Private Bytes 15,319,040 → 15,327,232、handles 312→312、平均0.019ms。短時間の一例で、描画後画像のピクセル検証や長期安定性を証明しない。例外カウントは試験条件で管理、COM生成・解放回数は未取得。

失敗履歴: harness の FrameTime 型曖昧・FeatureLevel 型曖昧を修正、空配列を渡すと SDK wrapper が IndexOutOfRange のため明示 Level_11_0 に変更。修正前の2つの実測ログは target-before.log と recovery-before.log。既存回帰は実修正後に実行。
