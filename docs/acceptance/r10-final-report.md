# R10 — PASS_WITH_NOTES / R11 GO_WITH_NOTES

有限な cluster advance の合計が overflow して無限大になる問題をテストで再現し、計算器の入力拒否を追加。文字・改行・段落・極端幅等の独立 tests、DirectWrite、Direct2D の10 cases、R4画像との byte 比較と state/animation 回帰を実行。設定仕様と現状／候補を分けて記録。

R11 は独立開発の継続として GO_WITH_NOTES。これは YMM4 host 受入の許可ではない。実 host・保存・描画、字幕装飾、DPI/透明度、実トークンの ACL 問題と有料配布の条件は未確認。R9-B は NOT_READY。既知 ACL 調査や YMM4 起動を行わない。
