# フォントフォールバック

DirectWrite の公開 IDWriteFontFallback は文字範囲を font に map し、system fallback を factory から取得できる。実際の layout の glyph run は custom IDWriteTextRenderer.DrawGlyphRun が受け取る run 内の font face から調査可能と Microsoft が説明している: https://learn.microsoft.com/en-us/windows/win32/api/dwrite_2/nn-dwrite_2-idwritefontfallback および https://learn.microsoft.com/en-us/windows/win32/directwrite/glyphs-and-glyph-runs 。

R2/R4 の Arial 指定日本語と絵文字の計測・描画は再実行成功したが、custom renderer の font face 取得は今回未実装。選択 face、fallback 実発生、描画や計測に対する影響は UNVERIFIED。フォント名を推測して記録しない。色 emoji と混在 run の正確性も未検証。
