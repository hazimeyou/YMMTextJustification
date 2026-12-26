using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using SharpGen.Runtime;
using Vortice.Direct2D1;
using Vortice.DirectWrite;

namespace YMMTextJustification;

// Only replay a path when its complete outline matches a shaped foreground glyph run.
// Never infer characters from arbitrary geometry or split a shaped run into guessed glyphs.
internal sealed class GlyphDecorations(ID2D1Factory factory) : IDisposable
{
    private sealed record Request(string Key, Matrix3x2 Transform, bool Stroke, int Index);
    private sealed record Glyph(string Key, Matrix3x2 Transform, Vector2 Origin, float EmSize, float Shift, ID2D1PathGeometry Geometry);
    private readonly List<Request> requests = [];
    private readonly List<Glyph> glyphs = [];
    // A closed path is immutable. Keep our own reference until replay finishes so an address
    // cannot be recycled. Transforms and stroke/fill checks are still evaluated on each pass.
    private readonly Dictionary<IntPtr, (ID2D1PathGeometry Path, string Key)> paths = [];
    private Glyph[] resolved = [];
    internal bool HasCommands => requests.Count != 0;

    internal bool AddRequest(ID2D1Geometry geometry, Matrix3x2 transform, bool stroke)
    {
        if (requests.Count >= 10000 || !Read(geometry, out var key, out var inner)) return false;
        var combined = inner * transform;
        if (!float.IsFinite(combined.M31) || !float.IsFinite(combined.M32) ||
            combined.M12 != 0 || combined.M21 != 0) return false;
        requests.Add(new(key!, combined, stroke, requests.Count));
        return true;
    }

    internal bool TryAddGlyph(GlyphRun run, Vector2 origin, Matrix3x2 transform, GlyphRunPlan plan)
    {
        var face = run.FontFace!;
        using var original = factory.CreatePathGeometry();
        using (var sink = original.Open()) {
            face.GetGlyphRunOutline(run.FontEmSize, run.Indices, run.Advances, run.Offsets, run.IsSideways, false, sink);
            sink.Close();
        }
        var key = Fingerprint(original);
        if (key is null) return false;
        var adjusted = factory.CreatePathGeometry();
        try {
            using (var sink = adjusted.Open()) {
                face.GetGlyphRunOutline(run.FontEmSize, run.Indices, plan.GetAdvances(transform),
                    plan.GetOffsets(run.Offsets, transform), run.IsSideways, false, sink);
                sink.Close();
            }
            glyphs.Add(new(key, transform, Vector2.Transform(origin, transform), run.FontEmSize, plan.Shift, adjusted));
            return true;
        }
        catch (Exception primary) {
            try { adjusted.Dispose(); }
            catch (Exception cleanup) { throw new AggregateException(primary, cleanup); }
            throw;
        }
    }

    internal bool Resolve()
    {
        resolved = new Glyph[requests.Count];
        var byShape = glyphs.ToLookup(g => g.Key);
        foreach (var layer in requests.GroupBy(r => (Shape: r.Key, r.Stroke, r.Transform.M11, r.Transform.M22))) {
            var transform = layer.First().Transform;
            var candidates = byShape[layer.Key.Shape].Where(g => SameLinear(transform, g.Transform)).ToArray();
            bool ambiguous = false;
            foreach (var request in layer) {
                Glyph? match = null;
                foreach (var glyph in candidates) {
                    if (!Nearby(request, glyph)) continue;
                    if (match is not null) { ambiguous = true; break; }
                    match = glyph;
                }
                if (match is null) return false;
                if (ambiguous) break;
                resolved[request.Index] = match;
            }
            if (ambiguous && !MatchTranslatedLayer(layer, candidates)) return false;
        }
        return true;
    }

    private static bool Nearby(Request request, Glyph glyph) =>
        Math.Abs(request.Transform.M31 - glyph.Origin.X) <= glyph.EmSize * glyph.Transform.M11 * .5f &&
        Math.Abs(request.Transform.M32 - glyph.Origin.Y) <= glyph.EmSize * glyph.Transform.M22 * .5f;

    // A shadow can be closer to its neighbor than its own narrow glyph. A complete
    // translated layer has a known offset (difference of centroids), independent
    // of command order. Require a unique bijection before applying any shifts.
    private bool MatchTranslatedLayer(IEnumerable<Request> layer, Glyph[] candidates)
    {
        // An undecorated glyph elsewhere on the page is not part of this layer.
        int count = layer.Count();
        if (candidates.Length > count)
            candidates = candidates.Where(g => layer.Any(r => Nearby(r, g))).ToArray();
        if (count != candidates.Length) return false;
        double dx = layer.Average(r => (double)r.Transform.M31) - candidates.Average(g => (double)g.Origin.X);
        double dy = layer.Average(r => (double)r.Transform.M32) - candidates.Average(g => (double)g.Origin.Y);
        var matched = new bool[candidates.Length];
        foreach (var request in layer) {
            int index = -1;
            for (int i = 0; i < candidates.Length; i++) {
                var glyph = candidates[i];
                if (!Nearby(request, glyph) ||
                    Math.Abs(request.Transform.M31 - dx - glyph.Origin.X) > .01 ||
                    Math.Abs(request.Transform.M32 - dy - glyph.Origin.Y) > .01) continue;
                if (index != -1 || matched[i]) return false;
                index = i;
            }
            if (index < 0) return false;
            matched[index] = true;
            resolved[request.Index] = candidates[index];
        }
        return true;
    }

    internal void Draw(int index, ID2D1DeviceContext6 dc, ID2D1Geometry original, ID2D1Brush brush, float? width, ID2D1StrokeStyle? style, Matrix3x2 transform)
    {
        if (index >= resolved.Length || width.HasValue != requests[index].Stroke ||
            !Read(original, out var key, out var inner) || key != requests[index].Key) throw new InvalidOperationException("Decoration replay differs from analysis.");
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

    private bool Read(ID2D1Geometry geometry, out string? key, out Matrix3x2 inner, int depth = 0)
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
        var path = geometry.QueryInterfaceOrNull<ID2D1PathGeometry>();
        if (path is null) return false;
        try
        {
            if (paths.TryGetValue(path.NativePointer, out var cached))
            {
                key = cached.Key;
                return true;
            }
            key = Fingerprint(path);
            if (key is null) return false;
            if (paths.Count < 512)
            {
                paths.Add(path.NativePointer, (path, key));
                path = null;
            }
            return true;
        }
        finally { path?.Dispose(); }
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
        foreach (var entry in paths.Values) {
            try { entry.Path.Dispose(); }
            catch (Exception ex) { failure = failure is null ? ex : new AggregateException(failure, ex); }
        }
        paths.Clear(); glyphs.Clear(); requests.Clear(); resolved = [];
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private sealed class OutlineSignature(IncrementalHash hash) : CallbackBase, ID2D1SimplifiedGeometrySink
    {
        // Preserve the original native-endian Int32 sequence, including the final partial block.
        // Batch the calls into the hash provider instead of crossing that boundary per coordinate.
        private const int BlockLength = 64;
        [InlineArray(BlockLength)]
        private struct Block { private int first; }
        private Block block;
        private int used;
        private int count; private bool invalid;
        private void Value(int value)
        {
            if (++count > 200000) { invalid = true; return; }
            block[used++] = value;
            if (used == BlockLength) Flush();
        }
        private void Flush()
        {
            if (used == 0) return;
            hash.AppendData(MemoryMarshal.AsBytes(block[..used]));
            used = 0;
        }
        private void Point(Vector2 point) { if (!float.IsFinite(point.X) || !float.IsFinite(point.Y)) invalid = true; Value(BitConverter.SingleToInt32Bits(point.X)); Value(BitConverter.SingleToInt32Bits(point.Y)); }
        public void SetFillMode(FillMode mode) { Value(1); Value((int)mode); }
        public void SetSegmentFlags(PathSegment flags) { Value(2); Value((int)flags); }
        public void BeginFigure(Vector2 start, FigureBegin begin) { Value(3); Point(start); Value((int)begin); }
        public void AddLines(Vector2[] points) { foreach (var point in points) { Value(4); Point(point); } }
        public void AddBeziers(BezierSegment[] curves) { foreach (var curve in curves) { Value(5); Point(curve.Point1); Point(curve.Point2); Point(curve.Point3); } }
        public void EndFigure(FigureEnd end) { Value(6); Value((int)end); }
        public void Close() { }
        internal string? Finish()
        {
            if (invalid) return null;
            Flush();
            return Convert.ToHexString(hash.GetHashAndReset());
        }
    }
}
