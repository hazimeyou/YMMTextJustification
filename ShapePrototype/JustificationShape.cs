using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Numerics;
using Prototype;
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

namespace JustificationShape;

public sealed class JustificationPlugin : IShapePlugin
{
    public string Name => "均等配置 (試作)";
    public bool IsExoShapeSupported => false;
    public bool IsExoMaskSupported => false;
    public IShapeParameter CreateShapeParameter(SharedDataStore? sharedData) => new JustificationParameter(sharedData);
}

public sealed class JustificationParameter : ShapeParameterBase
{
    private string text = "日本語の文章\n短い行";
    private string font = "Yu Gothic";
    private Mode mode = Mode.LongestLine;
    private bool justifyLast;
    public JustificationParameter() : this(null) { }
    public JustificationParameter(SharedDataStore? sharedData) : base(sharedData) { }
    [Display(Name="テキスト")][TextEditor(AcceptsReturn=true)]
    public string Text { get => text; set => Set(ref text, value); }
    [Display(Name="フォント")][FontComboBox]
    public string Font { get => font; set => Set(ref font, value); }
    [Display(Name="サイズ")][AnimationSlider("F1", "px", 1, 200)]
    public Animation FontSize { get; } = new(48, 1, 1000);
    [Display(Name="配置基準")][EnumComboBox]
    public Mode Mode { get => mode; set => Set(ref mode, value); }
    [Display(Name="指定幅")][AnimationSlider("F1", "px", 0, 1000)]
    public Animation Width { get; } = new(400, 0, 10000);
    [Display(Name="最大間隔")][AnimationSlider("F1", "px", 0, 100)]
    public Animation MaxSpacing { get; } = new(100, 0, 1000);
    [Display(Name="段落最終行も均等配置")][ToggleSlider]
    public bool JustifyLast { get => justifyLast; set => Set(ref justifyLast, value); }
    public override IShapeSource CreateShapeSource(IGraphicsDevicesAndContext devices) => new JustificationSource(devices, this);
    public override IEnumerable<string> CreateShapeItemExoFilter(int index, ExoOutputDescription desc) => [];
    public override IEnumerable<string> CreateMaskExoFilter(int index, ExoOutputDescription desc, ShapeMaskExoOutputDescription mask) => [];
    protected override IEnumerable<IAnimatable> GetAnimatables() => [FontSize, Width, MaxSpacing];
    protected override void LoadSharedData(SharedDataStore store) => store.Load<SharedData>()?.ApplyTo(this);
    protected override void SaveSharedData(SharedDataStore store) => store.Save(new SharedData(this));

    private sealed class SharedData
    {
        public string Text { get; set; } = "";
        public string Font { get; set; } = "Yu Gothic";
        public Mode Mode { get; set; }
        public bool JustifyLast { get; set; }
        public Animation FontSize { get; } = new(48, 1, 1000);
        public Animation Width { get; } = new(400, 0, 10000);
        public Animation MaxSpacing { get; } = new(100, 0, 1000);

        public SharedData() { }
        public SharedData(JustificationParameter parameter)
        {
            Text = parameter.Text;
            Font = parameter.Font;
            Mode = parameter.Mode;
            JustifyLast = parameter.JustifyLast;
            FontSize.CopyFrom(parameter.FontSize);
            Width.CopyFrom(parameter.Width);
            MaxSpacing.CopyFrom(parameter.MaxSpacing);
        }

        public void ApplyTo(JustificationParameter parameter)
        {
            parameter.Text = Text;
            parameter.Font = Font;
            parameter.Mode = Mode;
            parameter.JustifyLast = JustifyLast;
            parameter.FontSize.CopyFrom(FontSize);
            parameter.Width.CopyFrom(Width);
            parameter.MaxSpacing.CopyFrom(MaxSpacing);
        }
    }
}

#if SHAPE_TEST_HOOKS
internal sealed class JustificationSource(IGraphicsDevicesAndContext devices, JustificationParameter parameter, Action<ID2D1DeviceContext6>? afterBegin = null, Action<string, ID2D1DeviceContext6, ID2D1CommandList>? testHook = null, Action<string>? cleanupHook = null) : IShapeSource
#else
internal sealed class JustificationSource(IGraphicsDevicesAndContext devices, JustificationParameter parameter) : IShapeSource
#endif
{
    private ID2D1CommandList? output;
    public ID2D1Image Output => output ?? throw new InvalidOperationException("Update must run first.");
    public void Update(TimelineItemSourceDescription time)
    {
        float size = (float)parameter.FontSize.GetValue(time.ItemPosition.Frame, time.ItemDuration.Frame, time.FPS);
        double width = parameter.Width.GetValue(time.ItemPosition.Frame, time.ItemDuration.Frame, time.FPS);
        double max = parameter.MaxSpacing.GetValue(time.ItemPosition.Frame, time.ItemDuration.Frame, time.FPS);
        IDWriteFactory? factory = null;
        IDWriteTextFormat? format = null;
        ID2D1SolidColorBrush? brush = null;
        ID2D1Image? previousTarget = null;
        var layouts = new List<IDWriteTextLayout>();
        Exception? updateFailure = null;
        ID2D1CommandList? pending = null;
        try
        {
            factory = DWriteCreateFactory<IDWriteFactory>();
            format = factory.CreateTextFormat(parameter.Font, FontWeight.Normal, FontStyle.Normal, FontStretch.Normal, size);
            format.WordWrapping = WordWrapping.NoWrap;
            var parts = Justification.SplitLines(parameter.Text ?? "");
            var lines = new List<Line>();
            foreach (var part in parts)
            {
                var layout = factory.CreateTextLayout(part.Text, format, 100000, size * 2);
                layouts.Add(layout);
                var metrics = layout.ClusterMetrics;
                if (metrics.Any(m => m.IsRightToLeft)) throw new NotSupportedException("RTL text is not supported by this prototype.");
                int offset = 0;
                var clusters = new List<Cluster>();
                var boundaries = StringInfo.ParseCombiningCharacters(part.Text).Append(part.Text.Length).ToHashSet();
                foreach (var metric in metrics)
                {
                    int end = offset + metric.Length;
                    if (end > part.Text.Length || !boundaries.Contains(end)) throw new NotSupportedException("Shaping cluster splits a grapheme.");
                    clusters.Add(new Cluster(part.Text.Substring(offset, metric.Length), metric.Width));
                    offset = end;
                }
                if (offset != part.Text.Length) throw new InvalidOperationException("Incomplete cluster coverage.");
                lines.Add(new Line(part.Text, clusters, part.Break));
            }
            var result = Justification.Calculate(lines, parameter.Mode, width, parameter.JustifyLast, max);
            for (int i = 0; i < lines.Count; i++)
            {
                if (result.Lines[i].Adjustment == 0) continue;
                var layout1 = layouts[i].QueryInterface<IDWriteTextLayout1>();
                Exception? spacingFailure = null;
                try
                {

#if SHAPE_TEST_HOOKS
cleanupHook?.Invoke("layout1-use");
#endif

                    int start = 0;
                    foreach (var cluster in lines[i].Clusters.Take(Math.Max(0, lines[i].Clusters.Count - 1)))
                    {
                        layout1.SetCharacterSpacing(0, (float)result.Lines[i].Adjustment, 0, new TextRange(start, cluster.Text.Length));
                        start += cluster.Text.Length;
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
            brush = dc.CreateSolidColorBrush(new Color(1f, 1f, 1f, 1f));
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
                for (int i = 0; i < layouts.Count; i++) dc.DrawTextLayout(new Vector2(0, i * size * 1.3f), layouts[i], brush);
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
