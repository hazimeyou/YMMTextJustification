# R11-C Output 状態

new command list は EndDraw、Target復元、Close、previousTarget/brush/layout/format/factory 解放成功後に commit。失敗時の pending wrapper を解放し旧 output を維持する。ただし old output Dispose が途中で例外となれば wrapper の有効性は不明。R11-B の旧Output Dispose前 hook はその実例ではない。host が保持する COM参照の寿命も未検証。Dispose後 Update の従来動作は変更していない。
