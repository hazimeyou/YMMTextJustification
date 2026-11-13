# R5 コード監査

| 項目 | 判定 | 根拠 |
|---|---|---|
| A01 layout 計算の責務 | VERIFIED | R1 計算器は計測済 cluster と行境界を入力 |
| A02 計測 | VERIFIED | ShapeSource と独立 probe は DirectWrite cluster 幅を取得 |
| A03 Shape 描画 | VERIFIED | Source が layout 作成、間隔、command list 描画を担当 |
| A04/A05 状態と通知 | PARTIAL | 個別 parameter と public setter の通知を独立試験、host 更新契約未確認 |
| A06/A07 cache | VERIFIED（コード監査） | output のみ保持し Update ごと全再生成、計算 cache/key はない |
| A08/A09 所有・Dispose | PARTIAL | layout/format/factory は using/finally、output は Source、例外経路・device lost 実行未検証 |
| A10 例外 | NEEDS_FIX | update は throw を伝播、利用者向け分類や回復契約なし。EndDraw の失敗・中断時 cleanup 実機未検証 |
| A11 保存 | UNVERIFIED | 公開プロパティと既定値を確認、YMM4 serializer と project 互換は未確認 |
| A12 共有状態 | PARTIAL | 空実装を修正し first value と文字列等を独立試験。多点 animation と YMM4 切替未確認 |
| A13 thread | UNVERIFIED | 並行 update / dispose 契約不明、同期なし |
| A14 再計算 | VERIFIED（コード監査） | 同一設定でも毎 Update 再計算。性能根拠なしに cache は追加しない |
| A15 診断 | NEEDS_FIX | R1 の診断は結果にあるが Shape UI には出ず、例外分類なし |
