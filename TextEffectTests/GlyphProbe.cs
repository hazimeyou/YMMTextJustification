using System.Numerics;
using SharpGen.Runtime;
using Vortice;
using Vortice.DCommon;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;

// Measure the actual foreground in the output command list, independently of the planner.
internal sealed class GlyphProbe : CallbackBase, ID2D1CommandSink
{
    internal record struct Glyph(ushort Id, float X, float Y, float Advance);
    private readonly List<Glyph> glyphs = [];
    private int nonemptyRuns;
    private Matrix3x2 transform = Matrix3x2.Identity;

    internal static Glyph[] Read(ID2D1Image image) => Read(image, out _);

    internal static Glyph[] Read(ID2D1Image image, out int runCount)
    {
        using var commands = image.QueryInterface<ID2D1CommandList>();
        using var sink = new GlyphProbe();
        commands.Stream(sink);
        runCount = sink.nonemptyRuns;
        return sink.glyphs.ToArray();
    }

    public void SetTransform(ref Matrix3x2 value) => transform = value;
    public void DrawGlyphRun(Vector2 origin, GlyphRun run, GlyphRunDescription description, ID2D1Brush brush, MeasuringMode mode)
    {
        try
        {
            if (run.Indices is { Length: > 0 }) nonemptyRuns++;
            double x = origin.X;
            for (int i = 0; i < run.Indices!.Length; i++)
            {
                var offset = run.Offsets?[i] ?? default;
                var point = Vector2.Transform(new((float)(x + offset.AdvanceOffset), origin.Y - offset.AscenderOffset), transform);
                glyphs.Add(new(run.Indices[i], point.X, point.Y, run.Advances![i] * transform.M11));
                x += run.Advances[i];
            }
        }
        finally { run.Dispose(); }
    }
    public void BeginDraw() { }
    public void EndDraw() { }
    public void SetAntialiasMode(AntialiasMode mode) { }
    public void SetTags(ulong a, ulong b) { }
    public void SetTextAntialiasMode(Vortice.Direct2D1.TextAntialiasMode mode) { }
    public void SetTextRenderingParams(IDWriteRenderingParams value) { }
    public void SetPrimitiveBlend(PrimitiveBlend value) { }
    public void SetUnitMode(UnitMode value) { }
    public void Clear(Color4? color) { }
    public void DrawLine(Vector2 a, Vector2 b, ID2D1Brush brush, float width, ID2D1StrokeStyle style) { }
    public void DrawGeometry(ID2D1Geometry geometry, ID2D1Brush brush, float width, ID2D1StrokeStyle style) { }
    public void DrawRectangle(RawRectF rect, ID2D1Brush brush, float width, ID2D1StrokeStyle style) { }
    public void DrawBitmap(ID2D1Bitmap bitmap, RawRectF? destination, float opacity, InterpolationMode interpolation, RawRectF? source, Matrix4x4? perspective) { }
    public void DrawImage(ID2D1Image image, Vector2? offset, RawRectF? rectangle, InterpolationMode interpolation, CompositeMode composite) => throw new NotSupportedException();
    public void DrawGdiMetafile(ID2D1GdiMetafile metafile, Vector2? offset) { }
    public void FillMesh(ID2D1Mesh mesh, ID2D1Brush brush) { }
    public void FillOpacityMask(ID2D1Bitmap mask, ID2D1Brush brush, RawRectF? destination, RawRectF? source) { }
    public void FillGeometry(ID2D1Geometry geometry, ID2D1Brush brush, ID2D1Brush opacityBrush) { }
    public void FillRectangle(RawRectF rect, ID2D1Brush brush) { }
    public void PushAxisAlignedClip(RawRectF rect, AntialiasMode mode) { }
    public void PushLayer(ref LayerParameters1 parameters, ID2D1Layer layer) { }
    public void PopAxisAlignedClip() { }
    public void PopLayer() { }
}
