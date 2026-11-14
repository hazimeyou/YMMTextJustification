# R11-B 終了処理契約

実行: R11-A の ShapeLifecycleTests、WARP のテスト専用 DeviceContext、合成テキスト、SDK読み取り。開始HEAD 3581b2fa07c206fa4e5492ec62d2bdd91cbe2318、.NET SDK 10.0.404、YMM4 Lite 4.57.0.1。YMM4 本体は起動しない。

作成 → Target 切替 → BeginDraw → Draw → EndDraw → Target 復元 → Close → 旧 Output Dispose → 新 Output 公開。前段階が失敗したとき Close と commit は実施しない。Target 復元は EndDraw 後、失敗新 command list は Dispose を試みる。Close と EndDraw を同時に呼ぶ分岐、Close失敗とTarget復元失敗を同時に呼ぶ分岐はない。Output は成功時にのみ交換を試みる。

Vortice public metadata は `SharpGen.Runtime.Result Close()`。修正前、hook が実 command list を先に閉じ、製品の2回目 Close が D2DERR_WRONG_STATE を返したにもかかわらず、そのHRESULTを無視して Output を公開した。修正後は CheckError により伝播し、旧 Output 保持・再描画を確認。実 Direct2D エラーはこの二重 Close と二重 BeginDraw による EndDraw であり、他の境界 fault は模擬。

正式 Direct2D 契約: https://learn.microsoft.com/en-us/windows/win32/api/d2d1_1/nf-d2d1_1-id2d1commandlist-close 。Close は HRESULT を返す。Target setter は void で、失敗が device context の error state として遅延する場合がある: https://learn.microsoft.com/en-us/windows/win32/api/d2d1_1/nf-d2d1_1-id2d1devicecontext-settarget 。実 setter が拒否するケースと成功判定は未検証。hook の throw は setter 自体の失敗ではない。
