# 性能・安定性

独立 R4 harness の 1000 文字、100回の作成・cluster 取得は warm-up 後平均 0.042 ms、スレッド managed allocation 約8130 bytes/回、process private bytes 差 +659456。既存 layout の metrics 取得は平均 0.015 ms。後者は Shape cache ではない。private bytes は process 全体の snapshot 差で GC/native allocation が影響し、リークの証明ではない。中央値・最大、描画の反復分布、resource create/dispose 個数、cache hit/miss は NOT_RUN。

parameter 文字列・mode・font size 変更を1000回、別 instance を100回変更する独立 state test は PASS。描画再計算ではない。同一入力100回の DirectWrite 再計測は実施、1000回の実描画と long-term resource stability は NOT_RUN。測定結果は YMM4 frame 性能へ外挿不可。
