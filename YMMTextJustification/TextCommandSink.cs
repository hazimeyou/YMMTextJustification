using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using SharpGen.Runtime;
using Vortice;
using Vortice.DCommon;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;

namespace YMMTextJustification;

// Deliberately narrow: only ordinary horizontal glyph commands. Unsupported input is passed through intact.
// No callback brush, cluster-map pointer or GlyphRun is kept after Stream returns.
internal sealed class TextCommandSink(ID2D1DeviceContext6? context = null, IReadOnlyList<GlyphRunPlan>? plans = null,
    GlyphDecorations? decorations = null, bool collectOutlines = false, bool measureLineHeight = false, bool includeSymbols = false,
    string? marker = null, GlyphCharacterMapCache? cache = null)
    : CallbackBase, ID2D1CommandSink
{
    internal List<GlyphRunMetrics> Runs { get; } = [];
    internal string? Unsupported { get; private set; }
    internal bool UsedGlyphMap { get; private set; }
    internal bool HasNestedImages { get; private set; }
    private Matrix3x2 transform = Matrix3x2.Identity;
    private Matrix3x2 parentTransform = Matrix3x2.Identity;
    private bool hasDrawn;
    internal bool? NativeImageRectangleIsNull { get; set; }
    private int depth;
    private int imageVisits;
    private readonly HashSet<IntPtr> imagePath = [];
    private readonly Dictionary<IntPtr, GlyphCharacterMap> characterMaps = [];
    private int runIndex;
    private int decorationIndex;
    private int totalCharacters;
    private void Reject(string reason) => Unsupported ??= reason;
    public void BeginDraw() { } // Stream brackets callbacks; the processor owns the real drawing session.
    public void EndDraw() { }
    public void SetAntialiasMode(AntialiasMode mode) { if (context is not null) context.AntialiasMode = mode; }
    public void SetTags(ulong a, ulong b) => context?.SetTags(a, b);
    public void SetTextAntialiasMode(Vortice.Direct2D1.TextAntialiasMode mode) { if (context is not null) context.TextAntialiasMode = mode; }
    public void SetTextRenderingParams(IDWriteRenderingParams value) { if (context is not null) context.TextRenderingParams = value; }
    public void SetTransform(ref Matrix3x2 value)
    {
        transform = value * parentTransform;
        if (transform.M11 <= 0 || transform.M22 <= 0 || !float.IsFinite(transform.M11) || !float.IsFinite(transform.M22) ||
            transform.M12 != 0 || transform.M21 != 0 || !float.IsFinite(transform.M31) || !float.IsFinite(transform.M32)) Reject("回転・反転・不正な描画行列");
        if (context is not null) context.Transform = transform;
    }
    public void SetPrimitiveBlend(PrimitiveBlend value)
    {
        if (value != PrimitiveBlend.SourceOver) Reject("特殊ブレンド");
        if (context is not null) context.PrimitiveBlend = value;
    }
    public void SetUnitMode(UnitMode value) { if (value != UnitMode.Dips) Reject("ピクセル単位の描画"); if (context is not null) context.UnitMode = value; }
    public void Clear(Color4? color)
    {
        if (color is { A: > 0 }) Reject("背景を含む描画");
        if (hasDrawn) Reject("描画途中のクリア");
        // An initial transparent clear of a nested list must not erase preceding sibling lists.
    }

    public void DrawGlyphRun(Vector2 origin, GlyphRun glyphs, GlyphRunDescription description, ID2D1Brush brush, MeasuringMode mode)
    {
        // In the pinned Vortice SDK, GlyphRun.__MarshalFrom adds a font-face reference;
        // CommandSinkShadow does not release it. This callback owns that wrapper reference only.
        Exception? failure = null;
        try { ProcessGlyphRun(origin, glyphs, description, brush, mode); }
        catch (Exception ex) { failure = ex; }
        try { glyphs.Dispose(); }
        catch (Exception ex) { failure = failure is null ? ex : new AggregateException(failure, ex); }
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private void ProcessGlyphRun(Vector2 origin, GlyphRun glyphs, GlyphRunDescription description, ID2D1Brush brush, MeasuringMode mode)
    {
        if (glyphs.Indices is { Length: 0 }) return;
        hasDrawn = true;
        if (collectOutlines) {
            // Expected limits must not escape the native callback as a generic HRESULT.
            if (Unsupported is not null) return;
            if (glyphs.FontFace is null) { Reject("フォント情報のない装飾"); return; }
            if (!decorations!.TryAddGlyph(glyphs, origin, transform, plans![runIndex++]))
                Reject("文字輪郭の上限または不正な座標");
            return;
        }
        if (context is not null)
        {
            var plan = plans![runIndex++];
            // The wrapper here borrows FontFace. Do not Dispose this managed GlyphRun: doing so would release the borrowed face.
            var adjusted = new GlyphRun { FontFace = glyphs.FontFace, FontEmSize = glyphs.FontEmSize, Indices = glyphs.Indices,
                Advances = plan.GetAdvances(transform), Offsets = plan.GetOffsets(glyphs.Offsets, transform),
                BidiLevel = glyphs.BidiLevel, IsSideways = glyphs.IsSideways };
            context.DrawGlyphRun(origin + new Vector2(plan.Shift / transform.M11, 0), adjusted, description, brush, mode);
            return;
        }
        if (Runs.Count >= 10000) { Reject("描画命令数の上限"); return; }
        if (glyphs.IsSideways || glyphs.BidiLevel != 0) { Reject("縦書き・双方向文字"); return; }
        bool hasDescription = description is not null && !string.IsNullOrEmpty(description.Text) && description.ClusterMap != IntPtr.Zero;
        string? text = hasDescription ? description!.Text : null;
        if (!hasDescription)
        {
            if (glyphs.FontFace is null) { Reject("フォント情報なし"); return; }
            // Raw pointers are valid only for this stream, whose command list retains the faces.
            if (!characterMaps.TryGetValue(glyphs.FontFace.NativePointer, out var mapForFace))
            {
                mapForFace = cache?.Get(glyphs.FontFace, includeSymbols, marker)
                    ?? new GlyphCharacterMap(glyphs.FontFace, includeSymbols, marker);
                characterMaps.Add(glyphs.FontFace.NativePointer, mapForFace);
            }
            text = mapForFace.Read(glyphs);
            if (text is null) { Reject("文字情報のない未対応字形"); return; }
            UsedGlyphMap = true;
        }
        if (text is null) { Reject("文字クラスタ情報なし"); return; }
        if (text.Length > 100000 - totalCharacters) { Reject("文字数の上限"); return; }
        totalCharacters += text.Length;
        if (glyphs.Indices is null || glyphs.Indices.Length == 0 || glyphs.Advances is null ||
            glyphs.Advances.Length != glyphs.Indices.Length || (glyphs.Offsets is { } offsets && offsets.Length != glyphs.Indices.Length) ||
            glyphs.Advances.Any(x => !float.IsFinite(x) || x < 0) ||
            !float.IsFinite(origin.X) || !float.IsFinite(origin.Y)) { Reject("未対応の字形情報"); return; }
        var map = new short[text.Length];
        if (hasDescription) Marshal.Copy(description!.ClusterMap, map, 0, map.Length);
        else for (int i = 0; i < map.Length; i++) map[i] = unchecked((short)i);
        if (map[0] != 0 || map.Any(x => (ushort)x >= glyphs.Indices.Length)) { Reject("未対応のクラスタ対応"); return; }
        var boundaries = StringInfo.ParseCombiningCharacters(text);
        int next = 1; // start at the second text element
        var ends = new List<int>(2 * Math.Min(boundaries.Length, glyphs.Indices.Length));
        for (int i = 1; i < map.Length; i++)
        {
            if ((ushort)map[i] < (ushort)map[i - 1]) { Reject("逆順の字形情報"); return; }
            if (next == boundaries.Length || boundaries[next] != i) continue;
            next++;
            if (map[i] != map[i - 1]) { ends.Add(i); ends.Add((ushort)map[i]); }
        }
        ends.Add(text.Length); ends.Add(glyphs.Indices.Length);
        var advances = glyphs.Advances.Select(x => x * transform.M11).ToArray();
        if (advances.Any(x => !float.IsFinite(x))) { Reject("描画幅の上限"); return; }
        float lineHeight = measureLineHeight ? MeasureLineHeight(glyphs) * transform.M22 : 0;
        Runs.Add(new(Vector2.Transform(origin, transform), text, lineHeight, advances, ends.ToArray()));
    }

    private static float MeasureLineHeight(GlyphRun run)
    {
        if (run.FontFace is { } face && face.Metrics is { DesignUnitsPerEm: > 0 } metrics)
        {
            int units = metrics.Ascent + metrics.Descent + metrics.LineGap;
            if (units > 0)
                return run.FontEmSize * units / metrics.DesignUnitsPerEm;
        }
        return run.FontEmSize;
    }

    public void DrawLine(Vector2 a, Vector2 b, ID2D1Brush brush, float width, ID2D1StrokeStyle style) => Reject("線の装飾");
    public void DrawGeometry(ID2D1Geometry geometry, ID2D1Brush brush, float width, ID2D1StrokeStyle style) => Decoration(geometry, brush, width, style);
    public void DrawRectangle(RawRectF rect, ID2D1Brush brush, float width, ID2D1StrokeStyle style) => Reject("矩形の装飾");
    public void DrawBitmap(ID2D1Bitmap bitmap, RawRectF? destination, float opacity, InterpolationMode interpolation, RawRectF? source, Matrix4x4? perspective) => Reject("画像化された文字");
    public void DrawImage(ID2D1Image image, Vector2? offset, RawRectF? rectangle, InterpolationMode interpolation, CompositeMode composite)
    {
        // Native null and an explicit empty crop must remain different.
        bool hasRectangle = NativeImageRectangleIsNull is bool isNull ? !isNull : rectangle.HasValue;
        if (composite != CompositeMode.SourceOver) { Reject("特殊合成の入れ子画像"); return; }
        if (hasRectangle)
        {
            if (rectangle is { } crop && float.IsFinite(crop.Left) && float.IsFinite(crop.Top) &&
                float.IsFinite(crop.Right) && float.IsFinite(crop.Bottom) && crop.Left <= crop.Right &&
                crop.Top <= crop.Bottom && (crop.Left == crop.Right || crop.Top == crop.Bottom))
                return; // A genuinely empty source rectangle draws nothing; never inspect or reflow its hidden glyphs.
            Reject("切り抜きの入れ子画像"); return;
        }
        HasNestedImages = true;
        if (++imageVisits > 4096 || depth >= 8 || !imagePath.Add(image.NativePointer)) { Reject("入れ子画像の上限・循環"); return; }
        try
        {
            using var commands = image.QueryInterfaceOrNull<ID2D1CommandList>();
            if (commands is null) { Reject("画像化された文字・先行エフェクト"); return; }
            var oldParent = parentTransform;
            var oldTransform = transform;
            bool oldDrawn = hasDrawn;
            using var factory = context?.Factory;
            using var state = factory?.CreateDrawingStateBlock();
            var oldBlend = context?.PrimitiveBlend;
            var oldUnit = context?.UnitMode;
            if (state is not null) context!.SaveDrawingState(state);
            parentTransform = Matrix3x2.CreateTranslation(offset ?? Vector2.Zero) * oldTransform;
            transform = parentTransform;
            hasDrawn = false;
            depth++;
            Exception? failure = null;
            try
            {
                if (context is not null) context.Transform = transform;
                TextCommandStream.Stream(commands, this);
            }
            catch (Exception ex) { failure = ex; }
            finally
            {
                depth--;
                parentTransform = oldParent;
                transform = oldTransform;
                hasDrawn = oldDrawn || hasDrawn;
                void Restore(Action action) { try { action(); } catch (Exception ex) { failure = failure is null ? ex : new AggregateException(failure, ex); } }
                if (state is not null) Restore(() => context!.RestoreDrawingState(state));
                if (oldBlend is { } blend) Restore(() => context!.PrimitiveBlend = blend);
                if (oldUnit is { } unit) Restore(() => context!.UnitMode = unit);
            }
            if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();

        }
        finally { imagePath.Remove(image.NativePointer); }
    }
    public void DrawGdiMetafile(ID2D1GdiMetafile metafile, Vector2? offset) => Reject("メタファイル");
    public void FillMesh(ID2D1Mesh mesh, ID2D1Brush brush) => Reject("メッシュ");
    public void FillOpacityMask(ID2D1Bitmap mask, ID2D1Brush brush, RawRectF? destination, RawRectF? source) => Reject("画像マスク");
    public void FillGeometry(ID2D1Geometry geometry, ID2D1Brush brush, ID2D1Brush opacityBrush) {
        if (opacityBrush is not null && opacityBrush.NativePointer != IntPtr.Zero) { Reject("不透明度マスク付きの装飾"); return; }
        Decoration(geometry, brush, null, null);
    }
    private void Decoration(ID2D1Geometry geometry, ID2D1Brush brush, float? width, ID2D1StrokeStyle? style) {
        hasDrawn = true;
        if (decorations is null || (width is float w && (!float.IsFinite(w) || w < 0))) { Reject("未対応の装飾"); return; }
        if (collectOutlines) return;
        if (context is not null) decorations.Draw(decorationIndex++, context, geometry, brush, width, style, transform);
        else if (!decorations.AddRequest(geometry, transform, width.HasValue)) Reject("文字に対応しない輪郭の装飾");
    }
    public void FillRectangle(RawRectF rect, ID2D1Brush brush)
    {
        if (brush.Opacity == 0) { context?.FillRectangle(rect, brush); return; }
        using var solid = brush.QueryInterfaceOrNull<ID2D1SolidColorBrush>();
        if (solid is not null && solid.Color.A == 0) { context?.FillRectangle(rect, brush); return; }
        Reject("背景・下線の装飾");
    }
    public void PushAxisAlignedClip(RawRectF rect, AntialiasMode mode) => Reject("クリッピング");
    public void PushLayer(ref LayerParameters1 parameters, ID2D1Layer layer) => Reject("描画レイヤー");
    public void PopAxisAlignedClip() { }
    public void PopLayer() { }
}
