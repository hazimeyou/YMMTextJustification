# R11-E 状態遷移

未公開旧Output → 描画・終了・一時資源解放 → Ready → 事前hook → 新Output公開（commit）→ 旧Output解放開始 → 完了 / 例外。commit前失敗は旧Outputを維持、commit後失敗は新Outputを維持。Source.DisposeはOutput切離し → 旧wrapper解放開始 → 完了 / 例外。解放失敗後のCOM実リソースの寿命は不明。

Target復元setterはvoidでエラーが遅延する場合がある。host側の描画セッションは開始せず、R11-Cの別resource-domain WARP実エラーを既存回帰で再実行。復元setterそのものの失敗と実ホストは未確認。
