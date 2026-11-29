using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Numerics;
using YMMTextJustification.Layout;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Shape;
using YukkuriMovieMaker.Project;
using static Vortice.DirectWrite.DWrite;

namespace YMMTextJustification;

public sealed class TextJustificationShapePlugin : IShapePlugin
{
    public string Name => "YMMTextJustification（図形）";
    public bool IsExoShapeSupported => false;
    public bool IsExoMaskSupported => false;
    public IShapeParameter CreateShapeParameter(SharedDataStore? sharedData) => new TextJustificationShapeParameter(sharedData);
}

public sealed class TextJustificationShapeParameter : ShapeParameterBase
{
    private string text = "日本語の文章\n短い行";
    private string font = "Yu Gothic";
    private Mode mode = Mode.LongestLine;
    private bool justifyLast;
    private bool keepPunctuation;
    private string segmentData = "";
    private System.Windows.Media.Color textColor = System.Windows.Media.Colors.White;

    // Kept for saved projects and internal editing, intentionally absent from the settings UI.
    public string SegmentData { get => segmentData; set => Set(ref segmentData, value ?? ""); }

    [Display(Name="全体の文字色")]
    [ColorPicker]
    public System.Windows.Media.Color TextColor { get => textColor; set => Set(ref textColor, value); }
    public TextJustificationShapeParameter() : this(null) { }
    public TextJustificationShapeParameter(SharedDataStore? sharedData) : base(sharedData) { }
    [Display(Name="テキスト")][TextEditor(AcceptsReturn=true)]
    public string Text { get => text; set => Set(ref text, value); }
    [Display(Name="フォント")][FontComboBox]
    public string Font { get => font; set => Set(ref font, value); }
    [Display(Name="サイズ")][AnimationSlider("F1", "px", 1, 200)]
    public Animation FontSize { get; } = new(48, 1, 1000);
    [Display(Name="配置基準")][EnumComboBox]
    public Mode Mode { get => mode; set => Set(ref mode, value); }
    [Display(Name="指定幅", Description="「指定幅に合わせる」で使う幅です。幅が足りないときは文字を縮めません。")][AnimationSlider("F1", "px", 0, 2000)]
    public Animation Width { get; } = new(400, 0, 10000);
    [Display(Name="最大間隔", Description="均等配置によって文字間に追加する間隔の上限です。")][AnimationSlider("F1", "px", 0, 100)]
    public Animation MaxSpacing { get; } = new(100, 0, 1000);
    [Display(Name="最終行も揃える", Description="空行で区切られた各段落の最終行も均等配置します。")][ToggleSlider]
    public bool JustifyLast { get => justifyLast; set => Set(ref justifyLast, value); }
    [Display(Name="句読点を離さない", Description="、。！？などの前後には追加の文字間隔を入れません。元のフォントの余白は残します。")][ToggleSlider]
    public bool KeepPunctuation { get => keepPunctuation; set => Set(ref keepPunctuation, value); }
    public override IShapeSource CreateShapeSource(IGraphicsDevicesAndContext devices) => new TextJustificationShapeSource(devices, this);
    public override IEnumerable<string> CreateShapeItemExoFilter(int index, ExoOutputDescription desc) => [];
    public override IEnumerable<string> CreateMaskExoFilter(int index, ExoOutputDescription desc, ShapeMaskExoOutputDescription mask) => [];
    protected override IEnumerable<IAnimatable> GetAnimatables() => [FontSize, Width, MaxSpacing];
    protected override void LoadSharedData(SharedDataStore store) => store.Load<SharedData>()?.ApplyTo(this);
    protected override void SaveSharedData(SharedDataStore store) => store.Save(new SharedData(this));

    private sealed class SharedData
    {
        public string SegmentData { get; set; } = "";
        public System.Windows.Media.Color TextColor { get; set; } = System.Windows.Media.Colors.White;
        public string Text { get; set; } = "";
        public string Font { get; set; } = "Yu Gothic";
        public Mode Mode { get; set; }
        public bool JustifyLast { get; set; }
        public bool KeepPunctuation { get; set; }
        public Animation FontSize { get; } = new(48, 1, 1000);
        public Animation Width { get; } = new(400, 0, 10000);
        public Animation MaxSpacing { get; } = new(100, 0, 1000);

        public SharedData() { }
        public SharedData(TextJustificationShapeParameter parameter)
        {
            Text = parameter.Text;
            SegmentData = parameter.SegmentData;
            TextColor = parameter.TextColor;
            Font = parameter.Font;
            Mode = parameter.Mode;
            JustifyLast = parameter.JustifyLast;
            KeepPunctuation = parameter.KeepPunctuation;
            FontSize.CopyFrom(parameter.FontSize);
            Width.CopyFrom(parameter.Width);
            MaxSpacing.CopyFrom(parameter.MaxSpacing);
        }

        public void ApplyTo(TextJustificationShapeParameter parameter)
        {
            parameter.Text = Text;
            parameter.SegmentData = SegmentData;
            parameter.TextColor = TextColor;
            parameter.Font = Font;
            parameter.Mode = Mode;
            parameter.JustifyLast = JustifyLast;
            parameter.KeepPunctuation = KeepPunctuation;
            parameter.FontSize.CopyFrom(FontSize);
            parameter.Width.CopyFrom(Width);
            parameter.MaxSpacing.CopyFrom(MaxSpacing);
        }
    }
}

#if SHAPE_TEST_HOOKS
internal sealed class TextJustificationShapeSource(IGraphicsDevicesAndContext devices, TextJustificationShapeParameter parameter, Action<ID2D1DeviceContext6>? afterBegin = null, Action<string, ID2D1DeviceContext6, ID2D1CommandList>? testHook = null, Action<string>? cleanupHook = null) : IShapeSource
#else
internal sealed class TextJustificationShapeSource(IGraphicsDevicesAndContext devices, TextJustificationShapeParameter parameter) : IShapeSource
#endif
{
    private ID2D1CommandList? output;
    private string? cachedText;
    private string? cachedSegmentData;
    private SegmentLayout? cachedSegments;

    private SegmentLayout GetSegments()
    {
        string? text = parameter.Text;
        string data = parameter.SegmentData;
        if (cachedSegments is null || cachedText != text || cachedSegmentData != data)
        {
            cachedSegments = SegmentLayout.Read(data, text);
            cachedText = text;
            cachedSegmentData = data;
        }
        return cachedSegments;
    }
    public ID2D1Image Output => output ?? throw new InvalidOperationException("Update must run first.");
    public void Update(TimelineItemSourceDescription time)
    {
        float size = RenderFontSize(parameter.FontSize.GetValue(time.ItemPosition.Frame, time.ItemDuration.Frame, time.FPS));
        double width = parameter.Width.GetValue(time.ItemPosition.Frame, time.ItemDuration.Frame, time.FPS);
        double max = parameter.MaxSpacing.GetValue(time.ItemPosition.Frame, time.ItemDuration.Frame, time.FPS);
        IDWriteFactory? factory = null;
        IDWriteTextFormat? format = null;
        ID2D1SolidColorBrush? brush = null;
        ID2D1Image? previousTarget = null;
        var layouts = new List<IDWriteTextLayout>();
        var segmentBrushes = new Dictionary<uint, ID2D1SolidColorBrush>();
        Exception? updateFailure = null;
        ID2D1CommandList? pending = null;
        try
        {
            factory = DWriteCreateFactory<IDWriteFactory>();
            format = CreateRenderTextFormat(factory, parameter.Font, size);
            format.WordWrapping = WordWrapping.NoWrap;
            var segments = GetSegments();
            var (lines, runs) = PrepareSegments(factory, format, size, segments, layouts, parameter.KeepPunctuation);
            var result = TextJustificationCalculator.Calculate(lines, parameter.Mode, width, parameter.JustifyLast, max);
            for (int i = 0; i < runs.Count; i++)
            {
                var run = runs[i];
                double adjustment = result.Lines[run.Row].Adjustment;
                if (adjustment == 0 || run.Clusters.Length < 2) continue;
                var layout1 = layouts[i].QueryInterface<IDWriteTextLayout1>();
                Exception? spacingFailure = null;
                try
                {

#if SHAPE_TEST_HOOKS
cleanupHook?.Invoke("layout1-use");
#endif

                    int start = 0;
                    int clusterIndex = run.FirstCluster;
                    foreach (var cluster in run.Clusters.Take(run.Clusters.Length - 1))
                    {
                        if (lines[run.Row].Clusters[clusterIndex].EligibleAfter)
                            layout1.SetCharacterSpacing(0, (float)adjustment, 0, new TextRange(start, cluster.Text.Length));
                        start += cluster.Text.Length;
                        clusterIndex++;
                    }
                }
                catch (Exception e) { spacingFailure = e; }
                try { layout1.Dispose();
#if SHAPE_TEST_HOOKS
cleanupHook?.Invoke("layout1");
#endif
 }
                catch (Exception e) { spacingFailure = Combine(spacingFailure, e); }
                if (spacingFailure is not null)
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(spacingFailure).Throw();
            }
            var dc = devices.DeviceContext;
            var globalColor = parameter.TextColor;
            brush = dc.CreateSolidColorBrush(new Color(globalColor.R / 255f, globalColor.G / 255f,
                globalColor.B / 255f, globalColor.A / 255f));
            foreach (uint color in segments.Groups.Where(s => s.Color.HasValue).Select(s => s.Color!.Value).Distinct())
                segmentBrushes.Add(color, dc.CreateSolidColorBrush(new Color(
                    ((color >> 16) & 255) / 255f, ((color >> 8) & 255) / 255f,
                    (color & 255) / 255f, (color >> 24) / 255f)));
            previousTarget = dc.Target;
            var next = dc.CreateCommandList();
            Exception? failure = null;
            bool drawing = false;
            try
            {
                dc.Target = next;
                dc.BeginDraw();
                drawing = true;

#if SHAPE_TEST_HOOKS
afterBegin?.Invoke(dc);
#endif

                dc.Clear(null);
                var originalTransform = dc.Transform;
                try
                {
                    for (int i = 0; i < runs.Count; i++)
                    {
                        var run = runs[i];
                        var segment = run.Segment;
                        var origin = new Vector2((float)(result.Lines[run.Row].Positions[run.FirstCluster] + segment.X),
                            run.Row * size * 1.3f + (float)segment.Y);
                        var currentBrush = segment.Color is uint color ? segmentBrushes[color] : brush;
                        if (segment.Rotation == 0 && segment.ScaleX == 1 && segment.ScaleY == 1)
                        {
                            dc.Transform = originalTransform;
                            dc.DrawTextLayout(origin, layouts[i], currentBrush);
                        }
                        else
                        {
                            dc.Transform = Matrix3x2.CreateScale((float)segment.ScaleX, (float)segment.ScaleY) *
                                Matrix3x2.CreateRotation((float)(segment.Rotation * Math.PI / 180)) *
                                Matrix3x2.CreateTranslation(origin) * originalTransform;
                            dc.DrawTextLayout(Vector2.Zero, layouts[i], currentBrush);
                        }
                    }
                }
                finally { dc.Transform = originalTransform; }
                drawing = false;
                dc.EndDraw().CheckError();
            }
            catch (Exception e) { failure = e; }
            if (drawing)
            {
                try { dc.EndDraw().CheckError(); }
                catch (Exception e) { failure = Combine(failure, e); }
            }
            try {
#if SHAPE_TEST_HOOKS
testHook?.Invoke("before-target-restore", dc, next);
#endif
 dc.Target = previousTarget; }
            catch (Exception e) { failure = Combine(failure, e); }
            if (failure is null)
            {
                try {
#if SHAPE_TEST_HOOKS
testHook?.Invoke("before-close", dc, next);
#endif
 next.Close().CheckError(); }
                catch (Exception e) { failure = e; }
            }
            if (failure is not null)
            {
                try { next.Dispose();
#if SHAPE_TEST_HOOKS
testHook?.Invoke("after-next-dispose", dc, next);
#endif
 }
                catch (Exception e) { failure = Combine(failure, e); }
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
            }
            pending = next;
        }
        catch (Exception e) { updateFailure = e; }
        void Release(IDisposable? resource, string stage)
        {
            if (resource is null) return;
            try { resource.Dispose();
#if SHAPE_TEST_HOOKS
cleanupHook?.Invoke(stage);
#endif
 }
            catch (Exception e) { updateFailure = Combine(updateFailure, e); }
        }
        Release(previousTarget, "target");
        Release(brush, "brush");
        foreach (var colorBrush in segmentBrushes.Values) Release(colorBrush, "segment brush");
        foreach (var layout in layouts) Release(layout, "layout");
        Release(format, "format");
        Release(factory, "factory");
        if (updateFailure is not null)
        {
            if (pending is not null)
            {
                try { pending.Dispose();
#if SHAPE_TEST_HOOKS
testHook?.Invoke("after-next-dispose", devices.DeviceContext, pending);
#endif
 }
                catch (Exception e) { updateFailure = Combine(updateFailure, e); }
            }
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(updateFailure).Throw();
        }
        if (pending is null) throw new InvalidOperationException("Drawing produced no command list.");
        try {
#if SHAPE_TEST_HOOKS
testHook?.Invoke("before-output-commit", devices.DeviceContext, pending);
#endif
 }
        catch (Exception e)
        {
            Exception commitFailure = e;
            try { pending.Dispose();
#if SHAPE_TEST_HOOKS
testHook?.Invoke("after-next-dispose", devices.DeviceContext, pending);
#endif
 }
            catch (Exception cleanup) { commitFailure = Combine(commitFailure, cleanup); }
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(commitFailure).Throw();
        }
        var previousOutput = output;
        output = pending;
        if (previousOutput is not null)
        {

#if SHAPE_TEST_HOOKS
cleanupHook?.Invoke("before-old-output-dispose");
#endif

            previousOutput.Dispose();

#if SHAPE_TEST_HOOKS
cleanupHook?.Invoke("old-output");
#endif

        }
    }
    private sealed record SegmentRun(int Row, int FirstCluster, Cluster[] Clusters, TextSegment Segment);

    private static (List<Line> Lines, List<SegmentRun> Runs) PrepareSegments(
        IDWriteFactory factory, IDWriteTextFormat format, float size, SegmentLayout segments, List<IDWriteTextLayout> layouts, bool keepPunctuation = false)
    {
        var parts = TextJustificationCalculator.SplitLines(segments.Text);
        var lines = new List<Line>();
        var runs = new List<SegmentRun>();
        int lineStart = 0;
        int segmentIndex = 0;
        for (int row = 0; row < parts.Count; row++)
        {
            var part = parts[row];
            var clusters = new List<Cluster>();
            while (segmentIndex < segments.Groups.Length &&
                   segments.Groups[segmentIndex].Start < lineStart + part.Text.Length)
            {
                var segment = segments.Groups[segmentIndex++];
                string content = segments.Text.Substring(segment.Start, segment.Length);
                var layout = factory.CreateTextLayout(content, format, 100000, size * 2);
                layouts.Add(layout);
                var measured = MeasureClusters(content, layout);
                runs.Add(new(row, clusters.Count, measured, segment));
                clusters.AddRange(measured);
            }
            lines.Add(SpacingPolicy.Apply(new Line(part.Text, clusters, part.Break), keepPunctuation));
            lineStart += part.Text.Length + 1;
        }
        return (lines, runs);
    }

    internal sealed record SegmentGeometry(Vector2 Origin, double Width, double Height);
    internal static SegmentGeometry[] Preview(TextJustificationShapeParameter parameter, SegmentLayout segments, float size, double? width = null)
    {
        size = RenderFontSize(size);
        using var factory = DWriteCreateFactory<IDWriteFactory>();
        using var format = CreateRenderTextFormat(factory, parameter.Font, size);
        format.WordWrapping = WordWrapping.NoWrap;
        var layouts = new List<IDWriteTextLayout>();
        try
        {
            var (lines, runs) = PrepareSegments(factory, format, size, segments, layouts, parameter.KeepPunctuation);
            var result = TextJustificationCalculator.Calculate(lines, parameter.Mode, width ?? parameter.Width.GetFirstValue(),
                parameter.JustifyLast, parameter.MaxSpacing.GetFirstValue());
            return runs.Select(run => new SegmentGeometry(new Vector2((float)result.Lines[run.Row].Positions[run.FirstCluster], run.Row * size * 1.3f), run.Clusters.Sum(c => c.Advance) + result.Lines[run.Row].Adjustment * lines[run.Row].Clusters.Skip(run.FirstCluster).Take(Math.Max(0, run.Clusters.Length - 1)).Count(c => c.EligibleAfter), size * 1.3)).ToArray();
        }
        finally
        {
            foreach (var layout in layouts) layout.Dispose();
        }
    }

    // Editors and deserializers may expose incomplete values before the user can correct them.
    // Use rendering defaults without changing the saved settings or animation control values.
    private static float RenderFontSize(double value) =>
        double.IsFinite(value) && value > 0 && value <= float.MaxValue && (float)value > 0 ? (float)value : 48;

    private static IDWriteTextFormat CreateRenderTextFormat(IDWriteFactory factory, string? font, float size)
    {
        string family = string.IsNullOrWhiteSpace(font) || font.Contains('\0') ? "Yu Gothic" : font;
        try { return TextFontResolver.CreateTextFormat(factory, family, size); }
        catch (SharpGen.Runtime.SharpGenException e) when (e.HResult == unchecked((int)0x80070057))
        {
            throw new InvalidOperationException(
                "文字の描画用フォントを作成できませんでした。フォントとサイズを設定し直してください。", e);
        }
    }

    private static Cluster[] MeasureClusters(string text, IDWriteTextLayout layout)
    {
        var metrics = layout.ClusterMetrics;
        if (metrics.Any(m => m.IsRightToLeft)) throw new NotSupportedException("RTL text is not supported by this prototype.");
        var boundaries = StringInfo.ParseCombiningCharacters(text).Append(text.Length).ToHashSet();
        var clusters = new List<Cluster>();
        int offset = 0;
        foreach (var metric in metrics)
        {
            int end = offset + metric.Length;
            if (end > text.Length || !boundaries.Contains(end)) throw new NotSupportedException("Shaping cluster splits a grapheme.");
            clusters.Add(new Cluster(text.Substring(offset, metric.Length), metric.Width));
            offset = end;
        }
        if (offset != text.Length) throw new InvalidOperationException("Incomplete cluster coverage.");
        return clusters.ToArray();
    }

    private static Exception Combine(Exception? first, Exception next) => first switch
    {
        null => next,
        AggregateException aggregate => new AggregateException(aggregate.InnerExceptions.Append(next)),
        _ => new AggregateException(first, next)
    };
    public void Dispose()
    {

#if SHAPE_TEST_HOOKS
cleanupHook?.Invoke("source-before-dispose");
#endif

        var previousOutput = output;
        output = null;
        if (previousOutput is not null)
        {
            previousOutput.Dispose();

#if SHAPE_TEST_HOOKS
cleanupHook?.Invoke("source-output");
#endif

        }
    }
}
