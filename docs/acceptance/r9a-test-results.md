# 独立試験

R9-A に実行: Shape Release build 成功、警告0・エラー0。R1 27 PASS、R5 9 PASS、R6 6 PASS、R7 6 PASS、DirectWrite probe PASS、Direct2D 独立描画10 cases PASS。実機試験ではない。

R8 test ZIP と R8.1 private ZIP は archive SHA256、CRC、相対 path・重複、manifest 各 hash/size、SHA256SUMS を読み取り検証し PASS。private backup を変更・展開・外部送信していない。ログは ../../artifacts/acceptance/r9a/。
