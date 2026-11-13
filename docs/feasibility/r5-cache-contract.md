# キャッシュとリソース

現在は計算 cache・key・hit/miss は存在しない。Update は各呼び出しで text / font / animation 値 / mode / width / max / last-line を再取得し計測・計算・描画を全再実施し、成功時に旧 command list を破棄して置換する。C01–C07 の値はソース上毎回参照、host が変更後 Update を呼ぶことは UNVERIFIED。C08 paragraph policy / C09 alignment は固定で NOT_APPLICABLE。C10 instance ごと Source、C11/C12 device context と device recreation の実行検証は UNVERIFIED。

Factory、format、各 layout、temporary brush は update が所有し using/finally で解放する。output は source が所有し次回成功時か Dispose で解放。例外時の Direct2D BeginDraw/EndDraw 整合、device lost、並行 Dispose と resource creation/disposal の実測は NOT_RUN。キャッシュ導入は未実施。
