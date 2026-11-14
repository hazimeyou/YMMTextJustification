# R11-B 失敗時状態

| 位置 | 確認したこと | 限界 |
|---|---|---|
| 実Closeの2回目 | HRESULT 0x88990001を例外化、旧Output維持、次回更新成功 | 2回Closeはテストだけが発生させる |
| 復元直前の模擬throw | 旧Output維持、新wrapper解放、例外伝播 | 実setterは未実行。Targetが旧値ではない。所有者が明示的にTargetを戻した後のみ次回成功 |
| Close直前の模擬throw | 旧Output維持、新wrapper解放、次回更新成功 | 実Closeの失敗とは別 |
| 新wrapper Dispose直後の模擬throw | 描画・復元・Closeの例外と共存、wrapper pointer=0 | 実Dispose例外ではない |
| 旧Output Dispose直前の模擬throw | 旧Output維持、新wrapper解放 | 実Disposeは未実行。Dispose途中の旧wrapperの状態は不明 |
| 描画 + 実EndDraw失敗 + 復元直前throw | 3つの例外を発生順で保持 | 復元後のcontext正常性は証明しない |

初回 Close境界失敗は Output getter が例外。旧Outputを取得済みの状態でも失敗新Outputは公開しない。テストは COM wrapper の native pointer を調べており、外部が保持する COM参照の残存寿命は証明しない。
