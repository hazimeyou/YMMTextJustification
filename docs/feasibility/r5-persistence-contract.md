# 保存契約

保存候補は原文 Text、Font、FontSize animation、Mode、Width animation、MaxSpacing animation、JustifyLast。派生 cluster・レイアウト・描画結果は保存対象にしない。既定値は Text「日本語の文章\n短い行」、Font Yu Gothic、FontSize 48、Mode LongestLine、Width 400、MaxSpacing 100、JustifyLast false。paragraph policy と alignment は固定で個別設定なし。

公開プロパティ、default constructor、共有 state は確認。YMM4 の project serializer、schema、欠落や未知項目の処理、null と不明 enum の互換性は未確認。R1 計算器は未知 enum を拒否する。独立の System.Text.Json test-only record は日本語・特殊文字・複数段落・固定幅を round-trip したが、production 型の serializer ではない。D01 の public defaults は PASS、D04/D05/D06/D07/D08/D10 は surrogate record 限定 PASS。D02/D03/D09/D11/D12/D13/D14 の独立保存テストは NOT_RUN。YMM4 保存・再読込は全て NOT_RUN。空文字や未知項目の取り扱いを仕様確定しない。
