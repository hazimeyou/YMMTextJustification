# 独立描画

R3 harness を拡張し、WIC PBGRA bitmap の背景色と異なる pixel の行ごとの水平 bounding box を測定した。Yu Gothic / Arial 32 DIP、96 DPI、4096×300 canvas。判定は描画画像の threshold-free な背景差分で、アンチエイリアスや pixel rounding に依存し、文字の光学的な幅ではない。advance と ink は異なる。

F01/F02 PASS（限定）: trailing の Yu Gothic ABC と ABC + 3 spaces はいずれも ink 62 pixels、一方 advance は 64.328 と 91.703。最長行の advance を揃えても ink 境界が揃う保証はない。F03–F06 PASS（指定フォントによる独立描画・句読点・混在）。F07 PARTIAL: Arial 指定で日本語・emoji を描画したが使用された font face は取得していないため fallback 自体は未証明。F08 PASS: 100 日本語文字と80 ASCII文字、canvas 内の描画幅を確認。F09 PASS: 1000文字の DirectWrite 作成・再計測を100回。F10 PARTIAL: 同じ layout の metrics 再取得を比較したが shape cache ではない。F11 PARTIAL: managed thread allocation と process private bytes 差を計測、native の詳細やリークは未確定。F12 PASS: 負固定幅と NaN advance を拒否。例外の詳細な網羅や YMM4 自体の異常動作は未検証。

方法と結果は ../../artifacts/feasibility/r4/render.log、PNG は同 renders/。画像は YMM4 実画面ではなく ShapeSource 自体も実行していない。
