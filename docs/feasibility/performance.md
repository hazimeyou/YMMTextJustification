# 性能
Release、同一プロセス、10回 warm-up 後に100回反復、Stopwatch の平均と GC.GetAllocatedBytesForCurrentThread 差。測定済み cluster 入力作成は計測外、計算には検証・結果生成を含む。再計算も同じ操作。環境と個々の結果は ../../artifacts/feasibility/tests-benchmark.log。例: 10/100/1000/10000文字 0.0024/0.0159/0.1295/0.8473 ms、1428/8010/73274/679257 bytes/回。描画費用未測定。YMM4 全体の性能へ外挿しない。
