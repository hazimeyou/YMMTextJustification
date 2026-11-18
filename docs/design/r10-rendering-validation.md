# 独立描画検証

DirectWrite は cluster advance と WidthIncludingTrailingWhitespace、Shape は line layouts に character spacing を付与する。R10 RenderHarness は WIC PBGRA bitmap 4096×300、96 DPI、Yu Gothic / Arial 32 DIP、背景不透明。10ケースを再描画し、R4 PNG と byte-for-byte 一致（同一環境のみ）。非空白行で ink が存在することと bitmap 外周に ink が触れないことを新規 assert。width は計算の final width と DirectWrite metrics の差 <=0.05 を確認。

advance、pixel ink bounds、行の target、bitmap dimensions は別。例: 末尾空白を含む行と含まない行は ink 幅が等しくとも advance は異なる。外周の検証は行内の glyph 欠落・重なり・baseline・line-height の妥当性を保証しない。画像の完全一致は同じ rasterizer での検査で、異環境の anti-aliasing 許容比較ではない。透明背景、DPI / scale の変更、clipping、fallback face と ShapeSource の host 描画は未検証。生成 PNG は ignored、ログと比較 script を保存。
