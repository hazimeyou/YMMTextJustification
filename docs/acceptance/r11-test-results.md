# R11 実行結果

Run: artifacts/feasibility/r11/run-20261114、Windows、.NET SDK 10.0.404、YMM4 Lite 4.57.0.1 の参照 DLL。開始 HEAD 95f3a2be02507f3fd7eb8da44bdfdae4b86150e2。YMM4 本体を起動しない。

| ID | 結果 | 範囲 |
|---|---|---|
| T01–T05 | PASS_WITH_NOTES | git、経路・所有権をコード上で調査、host契約未確認 |
| T06–T08 | PASS_WITH_NOTES | 独立描画10ケース、負幅・NaN拒否。未知フォントの使用face未確認 |
| T09–T10 | NOT_RUN | bitmap異常、DirectWrite初期化失敗注入 |
| T11 | PASS_WITH_NOTES | WIC target の二重 BeginDraw と EndDraw HRESULT、ShapeSourceへの注入ではない |
| T12–T14 | UNVERIFIED | ShapeSource 例外時解放、二重Dispose、Dispose後使用の実行試験なし |
| T15 | PASS_WITH_NOTES | 透明 clear の全ピクセル0。透明文字は未検証 |
| T16–T18 | NOT_RUN | DPI 120/144、baseline、glyph個別欠落 |
| T19 | PASS_WITH_NOTES | 既存10画像の外周接触検査 |
| T20 | PASS_WITH_NOTES | 独立 WIC 500回; 平均0.1052ms/回、warm-up 50回、明示GC前後。private bytes 12,476,416→21,401,600→21,409,792、handles 306→306→306。増加は観察値でありリーク有無は未確定 |
| T21 | NOT_RUN | Source の例外後再描画 |
| T22–T23 | PASS_WITH_NOTES | R5 9、R6 6、R7 6; host context は未確認 |
| T24 | PASS | 39/39 |
| T25 | PASS | DirectWrite probe |
| T26 | PASS_WITH_NOTES | 10/10、R4 PNG byte一致; hostではない |
| T27 | PASS | 既存5 project と RenderingTests Release; 各0 warning / 0 error |
| T28–T29 | PASS | git diff --check と変更範囲 |
| T30 | PASS_WITH_NOTES | 作業手順に本番起動・変更なし。独立した本番全体の変更監視は実施せず |

R10以前の例外ケースは今回再実行したものに限定する。R11 の EndDraw 修正後に Shape/StateTests/RenderingTests を再build、state と lifecycle を再実行した。計算器・DirectWrite・独立10画像は修正前に実行し修正箇所と依存経路が別。
