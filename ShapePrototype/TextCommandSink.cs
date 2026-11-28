using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using SharpGen.Runtime;
using Vortice;
using Vortice.DCommon;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;

namespace JustificationShape;

// Deliberately narrow: only ordinary horizontal glyph commands. Unsupported input is passed through intact.
// No callback brush, cluster-map pointer or GlyphRun is kept after Stream returns.
internal sealed class TextCommandSink(ID2D1DeviceContext6? context = null, IReadOnlyList<GlyphRunPlan>? plans = null)
    : CallbackBase, ID2D1CommandSink
{
    internal List<GlyphRunMetrics> Runs { get; } = [];
    internal string? Unsupported { get; private set; }
    private Matrix3x2 transform = Matrix3x2.Identity;
    private int runIndex;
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
        transform = value;
        if (value.M11 != 1 || value.M22 != 1 || value.M12 != 0 || value.M21 != 0 || !float.IsFinite(value.M31) || !float.IsFinite(value.M32)) Reject("回転・拡大済みの描画命令");
        if (context is not null) context.Transform = value;
    }
    public void SetPrimitiveBlend(PrimitiveBlend value) { if (context is not null) context.PrimitiveBlend = value; }
    public void SetUnitMode(UnitMode value) { if (value != UnitMode.Dips) Reject("ピクセル単位の描画"); if (context is not null) context.UnitMode = value; }
    public void Clear(Color4? color) { if (color is { A: > 0 }) Reject("背景を含む描画"); context?.Clear(color); }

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
        if (glyphs.Indices is { Length: 0 } && description?.Text?.All(c => c is '\r' or '\n') == true) return;
        if (context is not null)
        {
            var plan = plans![runIndex++];
            // The wrapper here borrows FontFace. Do not Dispose this managed GlyphRun: doing so would release the borrowed face.
            var adjusted = new GlyphRun { FontFace = glyphs.FontFace, FontEmSize = glyphs.FontEmSize, Indices = glyphs.Indices,
                Advances = plan.Advances, Offsets = glyphs.Offsets, BidiLevel = glyphs.BidiLevel, IsSideways = glyphs.IsSideways };
            context.DrawGlyphRun(origin + new Vector2(plan.Shift, 0), adjusted, description, brush, mode);
            return;
        }
        if (Runs.Count >= 10000) { Reject("描画命令数の上限"); return; }
        if (glyphs.IsSideways || glyphs.BidiLevel != 0) { Reject("縦書き・双方向文字"); return; }
        if (description is null || string.IsNullOrEmpty(description.Text) || description.ClusterMap == IntPtr.Zero)
        { Reject("文字クラスタ情報なし"); return; }
        string text = description.Text;
        if (text.Length > 100000 - totalCharacters) { Reject("文字数の上限"); return; }
        totalCharacters += text.Length;
        if (glyphs.Indices is null || glyphs.Indices.Length == 0 || glyphs.Advances is null ||
            glyphs.Advances.Length != glyphs.Indices.Length || glyphs.Advances.Any(x => !float.IsFinite(x) || x < 0) ||
            !float.IsFinite(origin.X) || !float.IsFinite(origin.Y)) { Reject("未対応の字形情報"); return; }
        var map = new short[text.Length];
        Marshal.Copy(description.ClusterMap, map, 0, map.Length);
        if (map[0] != 0 || map.Any(x => (ushort)x >= glyphs.Indices.Length)) { Reject("未対応のクラスタ対応"); return; }
        var boundaries = StringInfo.ParseCombiningCharacters(text).ToHashSet();
        var ends = new List<int>();
        for (int i = 1; i < map.Length; i++)
        {
            if ((ushort)map[i] < (ushort)map[i - 1]) { Reject("逆順の字形情報"); return; }
            if (map[i] != map[i - 1] && boundaries.Contains(i)) { ends.Add(i); ends.Add((ushort)map[i]); }
        }
        ends.Add(text.Length); ends.Add(glyphs.Indices.Length);
        Runs.Add(new(Vector2.Transform(origin, transform), text, description.TextPosition, (float[])glyphs.Advances.Clone(), ends.ToArray()));
    }

    public void DrawLine(Vector2 a, Vector2 b, ID2D1Brush brush, float width, ID2D1StrokeStyle style) => Reject("線の装飾");
    public void DrawGeometry(ID2D1Geometry geometry, ID2D1Brush brush, float width, ID2D1StrokeStyle style) => Reject("輪郭の装飾");
    public void DrawRectangle(RawRectF rect, ID2D1Brush brush, float width, ID2D1StrokeStyle style) => Reject("矩形の装飾");
    public void DrawBitmap(ID2D1Bitmap bitmap, RawRectF? destination, float opacity, InterpolationMode interpolation, RawRectF? source, Matrix4x4? perspective) => Reject("画像化された文字");
    public void DrawImage(ID2D1Image image, Vector2? offset, RawRectF? rectangle, InterpolationMode interpolation, CompositeMode composite) => Reject("入れ子画像・先行エフェクト");
    public void DrawGdiMetafile(ID2D1GdiMetafile metafile, Vector2? offset) => Reject("メタファイル");
    public void FillMesh(ID2D1Mesh mesh, ID2D1Brush brush) => Reject("メッシュ");
    public void FillOpacityMask(ID2D1Bitmap mask, ID2D1Brush brush, RawRectF? destination, RawRectF? source) => Reject("画像マスク");
    public void FillGeometry(ID2D1Geometry geometry, ID2D1Brush brush, ID2D1Brush opacityBrush) => Reject("図形化された文字");
    public void FillRectangle(RawRectF rect, ID2D1Brush brush) => Reject("背景・下線の装飾");
    public void PushAxisAlignedClip(RawRectF rect, AntialiasMode mode) => Reject("クリッピング");
    public void PushLayer(ref LayerParameters1 parameters, ID2D1Layer layer) => Reject("描画レイヤー");
    public void PopAxisAlignedClip() { }
    public void PopLayer() { }
}
