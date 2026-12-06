using System.Numerics;
using System.Security.Cryptography;
using SharpGen.Runtime;
using Vortice.Direct2D1;
using Vortice.DirectWrite;

namespace YMMTextJustification;

// Only replay a path when its complete outline matches a shaped foreground glyph run.
// Never infer characters from arbitrary geometry or split a shaped run into guessed glyphs.
internal sealed class GlyphDecorations(ID2D1Factory factory) : IDisposable
{
    private sealed record Request(string Key, Matrix3x2 Transform);
    private sealed record Glyph(string Key, Matrix3x2 Transform, Vector2 Origin, float EmSize, float Shift, ID2D1PathGeometry Geometry);
    private readonly List<Request> requests = [];
    private readonly List<Glyph> glyphs = [];
    private readonly List<Glyph> resolved = [];
    internal bool HasCommands => requests.Count != 0;

    internal bool AddRequest(ID2D1Geometry geometry, Matrix3x2 transform)
    {
        if (requests.Count >= 10000 || !Read(geometry, out var key, out var inner)) return false;
        requests.Add(new(key!, inner * transform));
        return true;
    }

    internal void AddGlyph(GlyphRun run, Vector2 origin, Matrix3x2 transform, GlyphRunPlan plan)
    {
        var face = run.FontFace ?? throw new NotSupportedException("フォント情報のない装飾");
        using var original = factory.CreatePathGeometry();
        using (var sink = original.Open()) {
            face.GetGlyphRunOutline(run.FontEmSize, run.Indices, run.Advances, run.Offsets, run.IsSideways, false, sink);
            sink.Close();
        }
        var key = Fingerprint(original);
        if (key is null) throw new NotSupportedException("文字輪郭の上限");
        var adjusted = factory.CreatePathGeometry();
        try {
            using (var sink = adjusted.Open()) {
                face.GetGlyphRunOutline(run.FontEmSize, run.Indices, plan.Advances.Select(a => a / transform.M11).ToArray(),
                    plan.GetOffsets(run.Offsets, transform), run.IsSideways, false, sink);
                sink.Close();
            }
            glyphs.Add(new(key, transform, Vector2.Transform(origin, transform), run.FontEmSize, plan.Shift, adjusted));
        }
        catch (Exception primary) {
            try { adjusted.Dispose(); }
            catch (Exception cleanup) { throw new AggregateException(primary, cleanup); }
            throw;
        }
    }

    internal bool Resolve()
    {
        foreach (var request in requests) {
            Glyph? nearest = null; float best = float.PositiveInfinity; bool ambiguous = false;
            foreach (var glyph in glyphs) {
                if (request.Key != glyph.Key || !SameLinear(request.Transform, glyph.Transform)) continue;
                var delta = new Vector2(request.Transform.M31, request.Transform.M32) - glyph.Origin;
                // Permit the local shadow offset, but never associate a path with a distant row.
                if (Math.Abs(delta.X) > glyph.EmSize * glyph.Transform.M11 * .5f ||
                    Math.Abs(delta.Y) > glyph.EmSize * glyph.Transform.M22 * .5f) continue;
                float distance = delta.LengthSquared();
                if (distance < best - .001f) { nearest = glyph; best = distance; ambiguous = false; }
                else if (Math.Abs(distance - best) <= .001f) ambiguous = true;
            }
            if (nearest is null || ambiguous) return false;
            resolved.Add(nearest);
        }
        return true;
    }

    internal void Draw(int index, ID2D1DeviceContext6 dc, ID2D1Geometry original, ID2D1Brush brush, float? width, ID2D1StrokeStyle? style, Matrix3x2 transform)
    {
        if (index >= resolved.Count || !Read(original, out var key, out var inner) || key != requests[index].Key) throw new InvalidOperationException("Decoration replay differs from analysis.");
        var glyph = resolved[index];
        using var geometry = factory.CreateTransformedGeometry(glyph.Geometry, inner);
        try {
            dc.Transform = transform * Matrix3x2.CreateTranslation(glyph.Shift, 0);
            if (width is float stroke) dc.DrawGeometry(geometry, brush, stroke, style);
            else dc.FillGeometry(geometry, brush);
        }
        finally { dc.Transform = transform; }
    }

    private static bool SameLinear(Matrix3x2 a, Matrix3x2 b) =>
        a.M11 > 0 && a.M22 > 0 && Math.Abs(a.M11-b.M11) < .0001f && Math.Abs(a.M22-b.M22) < .0001f &&
        a.M12 == 0 && a.M21 == 0 && b.M12 == 0 && b.M21 == 0;

    private static bool Read(ID2D1Geometry geometry, out string? key, out Matrix3x2 inner, int depth = 0)
    {
        key = null; inner = Matrix3x2.Identity;
        if (depth >= 8) return false;
        using var transformed = geometry.QueryInterfaceOrNull<ID2D1TransformedGeometry>();
        if (transformed is not null) {
            using var source = transformed.SourceGeometry;
            if (!Read(source, out key, out var sourceTransform, depth + 1)) return false;
            inner = sourceTransform * transformed.Transform;
            return true;
        }
        using var path = geometry.QueryInterfaceOrNull<ID2D1PathGeometry>();
        if (path is null) return false;
        key = Fingerprint(path);
        return key is not null;
    }

    private static string? Fingerprint(ID2D1PathGeometry geometry)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var sink = new OutlineSignature(hash);
        geometry.Simplify(GeometrySimplificationOption.CubicsAndLines, sink);
        return sink.Finish();
    }

    public void Dispose()
    {
        Exception? failure = null;
        foreach (var glyph in glyphs) {
            try { glyph.Geometry.Dispose(); }
            catch (Exception ex) { failure = failure is null ? ex : new AggregateException(failure, ex); }
        }
        glyphs.Clear(); requests.Clear(); resolved.Clear();
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private sealed class OutlineSignature(IncrementalHash hash) : CallbackBase, ID2D1SimplifiedGeometrySink
    {
        private int count; private bool invalid;
        private void Value(int value) { if (++count > 200000) { invalid = true; return; } hash.AppendData(BitConverter.GetBytes(value)); }
        private void Point(Vector2 point) { if (!float.IsFinite(point.X) || !float.IsFinite(point.Y)) invalid = true; Value(BitConverter.SingleToInt32Bits(point.X)); Value(BitConverter.SingleToInt32Bits(point.Y)); }
        public void SetFillMode(FillMode mode) { Value(1); Value((int)mode); }
        public void SetSegmentFlags(PathSegment flags) { Value(2); Value((int)flags); }
        public void BeginFigure(Vector2 start, FigureBegin begin) { Value(3); Point(start); Value((int)begin); }
        public void AddLines(Vector2[] points) { foreach (var point in points) { Value(4); Point(point); } }
        public void AddBeziers(BezierSegment[] curves) { foreach (var curve in curves) { Value(5); Point(curve.Point1); Point(curve.Point2); Point(curve.Point3); } }
        public void EndFigure(FigureEnd end) { Value(6); Value((int)end); }
        public void Close() { }
        internal string? Finish() => invalid ? null : Convert.ToHexString(hash.GetHashAndReset());
    }
}
