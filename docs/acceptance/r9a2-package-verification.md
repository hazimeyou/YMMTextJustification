# R8 package / R8.1 backup

R9-A2 で ZIP 全体の SHA256、CRC、path・重複、manifest ファイル hash/size と SHA256SUMS を読み取り専用で検証した。R8 Test ZIP b6fe6b3ef2f67c41b9891be50a892ead5ff4ff3809b9ac1d5b8a9fdaa9259d30、9 entries、ShapePrototype.dll を含む。R8.1 private recovery e75a5b1aec0fb25a04e6e68194ed3d61cc4b8848b13479fed4b809476418b6b6、11 entries。既存ファイルを変更せず。ログ ../../artifacts/acceptance/r9a2/package-integrity.log。

互換候補 YMM4 assembly 4.57.0.1、Plugin assembly 1.0.0.0、.NET 10。依存と導入・削除は ZIP の documents / manifest 参照。対象 host での dependency closure、plugin load、実描画、serialization は NOT_RUN。
