# R11-A Output 所有権

テストでは作成した Source が command list wrapper を保持。初回成功後に2回目成功させると、初回 wrapper の NativePointer がゼロで、新 Output は異なる。2回目以降の BeginDraw直後例外、EndDraw failure、両方の同時失敗、描画前 RTL 拒否では旧 Output の NativePointer が変わらない。

Dispose 後 Output は例外。二重 Dispose、更新失敗後 Dispose、初回更新前 Dispose は独立プロセスで完了し借用 context は再利用できた。外部 COM 参照を保持したホストが旧 command list をいつ解放するか、Output getter を呼ぶタイミング、失敗後旧画像を最新と誤認しない契約は未確認。Close 失敗や target 復元失敗は注入未実施。
