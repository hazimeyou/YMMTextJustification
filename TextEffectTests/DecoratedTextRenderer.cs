using System.Numerics;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using SharpGen.Runtime;

internal enum DecorationKind { Round, RoundThin, Square, SquareThin, Shadow, ShadowThin }

// Independent DirectWrite outline renderer for isolated inputs/references. It never calls the effect.
internal sealed class DecoratedTextRenderer(ID2D1DeviceContext6 dc, ID2D1Factory factory,
    ID2D1Brush foreground, ID2D1Brush decoration, DecorationKind kind, bool drawBackground, bool drawForeground)
    : TextRendererBase
{
    public override void DrawGlyphRun(IntPtr clientContext, float x, float y, Vortice.DCommon.MeasuringMode mode,
        GlyphRun glyphs, GlyphRunDescription description, IUnknown effect)
    {
        try {
            if (glyphs.Indices is not { Length: > 0 }) return;
            if (drawBackground) {
                using var path = factory.CreatePathGeometry();
                using (var sink = path.Open()) {
                    glyphs.FontFace!.GetGlyphRunOutline(glyphs.FontEmSize, glyphs.Indices, glyphs.Advances, glyphs.Offsets, false, false, sink);
                    sink.Close();
                }
                bool shadow = kind is DecorationKind.Shadow or DecorationKind.ShadowThin;
                bool thin = kind is DecorationKind.RoundThin or DecorationKind.SquareThin or DecorationKind.ShadowThin;
                using var translated = factory.CreateTransformedGeometry(path, Matrix3x2.CreateTranslation(x + (shadow ? 4 : 0), y + (shadow ? 4 : 0)));
                if (shadow) {
                    var original = dc.Transform;
                    try { dc.Transform = Matrix3x2.CreateTranslation(x + 4, y + 4) * original; dc.FillGeometry(path, decoration); }
                    finally { dc.Transform = original; }
                }
                else {
                    using var style = factory.CreateStrokeStyle(new StrokeStyleProperties { LineJoin = kind is DecorationKind.Round or DecorationKind.RoundThin ? LineJoin.Round : LineJoin.Miter, MiterLimit = 2 });
                    dc.DrawGeometry(translated, decoration, thin ? 1.5f : 4, style);
                }
            }
            if (drawForeground) dc.DrawGlyphRun(new Vector2(x, y), glyphs, foreground, mode);
        }
        finally { glyphs.Dispose(); }
    }
}
