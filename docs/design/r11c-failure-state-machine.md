# R11-C 失敗状態

通常: 描画→EndDraw→Target復元→Close→一時資源解放→旧Output Dispose→新Output公開。描画失敗と各終了処理失敗を保持し、対象の残りの解放を試行。layout等の解放失敗では新 command list を破棄して旧 Output を保持。COM wrapper解放の成否と hook の模擬エラーは区別する。AggregateException は実測の主例外、後続 cleanup 順に保持。

Target復元前 throw 時の context は未復元であり、再描画試験は所有者が手動復元後に行う。取得target wrapperとcontextは別々の所有物であり、借用contextはDisposeしない。
