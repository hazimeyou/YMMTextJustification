# R11-A 例外回復

変更は ShapeSource の command list 作成以降に局所化。開始した BeginDraw は、描画中の例外時にも EndDraw を一度呼ぶ。通常 EndDraw の失敗結果は CheckError で伝播し、二重 EndDraw は行わない。元 target は EndDraw の後に戻す。失敗時は新 command list を破棄し、旧 output を保持する。描画中例外と cleanup 例外は AggregateException で両方保持し、単一例外は ExceptionDispatchInfo で伝播する。

internal constructor の afterBegin callback は通常 null で、friend test assembly のみ直接注入する。公開設定、環境変数、host DI から有効化しない。テスト注入は BeginDraw直後の throw、二重 BeginDraw による EndDraw HRESULT、両方を同時に発生させる。Target setter の復元失敗、Close failure、Dispose 自体の失敗は注入できず未検証。Target getter wrapper の Dispose や layouts finally の Dispose が例外を投げた場合の例外保存は別途未検証。
