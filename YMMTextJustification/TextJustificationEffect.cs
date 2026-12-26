using System.ComponentModel.DataAnnotations;
using YMMTextJustification.Layout;
using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.ItemEditor.CustomVisibilityAttributes;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Effects;
using YukkuriMovieMaker.Plugin;

namespace YMMTextJustification;
[VideoEffect("YMMTextJustification（文字の均等配置）", ["テキスト"], ["均等割付", "字間"], false, false)]
public sealed class TextJustificationEffect : VideoEffectBase
{
    private Mode mode = Mode.LongestLine;
    private bool justifyLast = true;
    private bool keepPunctuation;
    private bool includeSymbols;
    private string marker = "：";
    private int occurrence = 1;
    private SideSpacing leftSpacing = SideSpacing.Justify;
    private SideSpacing rightSpacing;
    private double beforeMarker, afterMarker;
    private RowPlacement missingPlacement, numberPlacement, textPlacement;
    private bool useExceptions;
    private string exceptionNumbers = "", exceptionText = "";
    private MatchKind exceptionMatch;
    private WrapBasis wrapBasis;
    private bool avoidLineStart = true;
    private bool avoidLineEnd = true;
    private bool keepWords = true;
    private bool breakAfterPunctuation;
    private bool hangPunctuation;

    internal string Status = "未評価";
    public override string Label => $"YMMTextJustification";

    [Display(Name = "配置基準")][EnumComboBox]
    public Mode Mode { get => mode; set => Set(ref mode, value); }
    [Display(Name = "指定幅", Description = "文字の形は変えず、文字間隔を広げます。元の行幅より狭くはしません。")]
    [AnimationSlider("F1", "px", 0, 2000)]
    public Animation Width { get; } = new(400, 0, 10000);
    [Display(Name = "追加間隔の上限")][AnimationSlider("F1", "px", 0, 100)]
    public Animation MaxSpacing { get; } = new(100, 0, 1000);
    [Display(Name = "最終行も揃える", Description = "最後の表示行も均等配置します。")][ToggleSlider]
    public bool JustifyLast { get => justifyLast; set => Set(ref justifyLast, value); }
    [Display(Name = "句読点を離さない", Description = "、。！？などの前後には追加の文字間隔を入れません。")][ToggleSlider]
    public bool KeepPunctuation { get => keepPunctuation; set => Set(ref keepPunctuation, value); }

    [Display(Name = "記号の対応を拡張", Description = "文字情報がない描画でも©や矢印などを照合します。基準文字に合わせる場合は常に有効です。")][ToggleSlider]
    public bool IncludeSymbols { get => includeSymbols; set => Set(ref includeSymbols, value); }

    [Display(GroupName = "基準文字配置", Name = "基準文字", Description = "1文字だけ入力します。文字情報がない場合、同じ字形の文字は区別できません。")][TextEditor]
    [ShowPropertyEditorWhen(nameof(Mode), Mode.Anchor)]
    public string Marker { get => marker; set => Set(ref marker, value ?? ""); }
    [Display(GroupName = "基準文字配置", Name = "基準位置", Description = "指定幅の左端から基準文字の送りの開始位置までの割合。字間を詰めずに収まる位置に補正します。")]
    [AnimationSlider("F1", "%", 0, 100)][ShowPropertyEditorWhen(nameof(Mode), Mode.Anchor)]
    public Animation MarkerPosition { get; } = new(50, 0, 100);
    [Display(GroupName = "基準文字配置", Name = "何番目", Description = "表示行ごとに左から数えます。1で最初、0で最後を選びます。")]
    [TextBoxSlider("F0", "番目", 0, 10)][Range(0, 100000)][ShowPropertyEditorWhen(nameof(Mode), Mode.Anchor)]
    public int Occurrence { get => occurrence; set => Set(ref occurrence, Math.Clamp(value, 0, 100000)); }
    [Display(GroupName = "基準文字配置", Name = "左側の配置")][EnumComboBox][ShowPropertyEditorWhen(nameof(Mode), Mode.Anchor)]
    public SideSpacing LeftSpacing { get => leftSpacing; set => Set(ref leftSpacing, value); }
    [Display(GroupName = "基準文字配置", Name = "右側の配置")][EnumComboBox][ShowPropertyEditorWhen(nameof(Mode), Mode.Anchor)]
    public SideSpacing RightSpacing { get => rightSpacing; set => Set(ref rightSpacing, value); }
    [Display(GroupName = "基準文字配置", Name = "直前の余白")][TextBoxSlider("F1", "px", 0, 100)]
    [Range(0, 1000)][ShowPropertyEditorWhen(nameof(Mode), Mode.Anchor)]
    public double BeforeMarker { get => beforeMarker; set => Set(ref beforeMarker, Margin(value)); }
    [Display(GroupName = "基準文字配置", Name = "直後の余白")][TextBoxSlider("F1", "px", 0, 100)]
    [Range(0, 1000)][ShowPropertyEditorWhen(nameof(Mode), Mode.Anchor)]
    public double AfterMarker { get => afterMarker; set => Set(ref afterMarker, Margin(value)); }
    [Display(GroupName = "基準文字配置", Name = "基準文字がない行")][EnumComboBox][ShowPropertyEditorWhen(nameof(Mode), Mode.Anchor)]
    public RowPlacement MissingPlacement { get => missingPlacement; set => Set(ref missingPlacement, value); }

    [Display(GroupName = "例外行", Name = "例外行を指定", Description = "行番号か文字列条件に一致した行と、その折り返し先に適用します。")][ToggleSlider]
    public bool UseExceptions { get => useExceptions; set => Set(ref useExceptions, value); }
    [Display(GroupName = "例外行", Name = "例外行番号", Description = "例 1-3,5,8-10。折り返し前の文字描画がある行を1から数え、描画のない空行は数えません。")]
    [TextEditor][ShowPropertyEditorWhen(nameof(UseExceptions), true)]
    public string ExceptionNumbers { get => exceptionNumbers; set => Set(ref exceptionNumbers, value ?? ""); }
    [Display(GroupName = "例外行", Name = "番号一致時の配置", Description = "文字列条件や最終行の設定よりも優先します。")]
    [EnumComboBox][ShowPropertyEditorWhen(nameof(UseExceptions), true)]
    public RowPlacement NumberPlacement { get => numberPlacement; set => Set(ref numberPlacement, value); }
    [Display(GroupName = "例外行", Name = "文字列条件")][EnumComboBox][ShowPropertyEditorWhen(nameof(UseExceptions), true)]
    public MatchKind ExceptionMatch { get => exceptionMatch; set => Set(ref exceptionMatch, value); }
    [Display(GroupName = "例外行", Name = "対象文字列", Description = "空欄で無効。大文字・小文字を区別します。文字情報がない場合は字形から復元した文字列で判定します。")]
    [TextEditor][ShowPropertyEditorWhen(nameof(UseExceptions), true)]
    public string ExceptionText { get => exceptionText; set => Set(ref exceptionText, value ?? ""); }
    [Display(GroupName = "例外行", Name = "文字列一致時の配置", Description = "最終行の設定よりも優先します。")]
    [EnumComboBox][ShowPropertyEditorWhen(nameof(UseExceptions), true)]
    public RowPlacement TextPlacement { get => textPlacement; set => Set(ref textPlacement, value); }

    private static double Margin(double value) => double.IsFinite(value) ? Math.Clamp(value, 0, 1000) : 0;

    [Display(GroupName = "テキスト折り返し", Name = "折り返し基準")][EnumComboBox]
    public WrapBasis WrapBasis { get => wrapBasis; set => Set(ref wrapBasis, value); }
    [Display(GroupName = "テキスト折り返し", Name = "折り返し幅", Description = "折り返し基準が「指定幅」のときに使用します。")]
    [AnimationSlider("F1", "px", 0, 2000)]
    [ShowPropertyEditorWhen(nameof(WrapBasis), WrapBasis.FixedWidth)]
    public Animation WrapWidth { get; } = new(960, 0, 100000);
    [Display(GroupName = "テキスト折り返し", Name = "余白", Description = "折り返し幅を両端からこの長さずつ狭めます。")]
    [AnimationSlider("F1", "px", 0, 200)]
    public Animation WrapMargin { get; } = new(0, -100000, 100000);
    [Display(GroupName = "テキスト折り返し", Name = "行頭禁則")][ToggleSlider]
    public bool AvoidLineStart { get => avoidLineStart; set => Set(ref avoidLineStart, value); }
    [Display(GroupName = "テキスト折り返し", Name = "行末禁則")][ToggleSlider]
    public bool AvoidLineEnd { get => avoidLineEnd; set => Set(ref avoidLineEnd, value); }
    [Display(GroupName = "テキスト折り返し", Name = "英数字を分けない")][ToggleSlider]
    public bool KeepWords { get => keepWords; set => Set(ref keepWords, value); }
    [Display(GroupName = "テキスト折り返し", Name = "句読点で折り返す")][ToggleSlider]
    public bool BreakAfterPunctuation { get => breakAfterPunctuation; set => Set(ref breakAfterPunctuation, value); }
    [Display(GroupName = "テキスト折り返し", Name = "ぶら下げ")][ToggleSlider]
    public bool HangPunctuation { get => hangPunctuation; set => Set(ref hangPunctuation, value); }

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices)
        => new TextJustificationProcessor(devices.DeviceContext, this);
    protected override IEnumerable<IAnimatable> GetAnimatables() => [Width, MaxSpacing, WrapWidth, WrapMargin, MarkerPosition];
    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription desc) => [];
}

// The input belongs to the host. Only the command list produced here belongs to this processor.
internal sealed class TextJustificationProcessor(ID2D1DeviceContext6 context, TextJustificationEffect effect) : IVideoEffectProcessor
{
    private ID2D1Image? input;
    private ID2D1CommandList? output;
    private readonly GlyphCharacterMapCache characterMaps = new();
    private SpacingSnapshot? lastSpacing;
    private bool disposed;
    public ID2D1Image Output => output ?? input ?? throw new InvalidOperationException("入力画像がありません。");
    public void SetInput(ID2D1Image? image)
    {
        input = image;
        if (image is null) { lastSpacing = null; characterMaps.Clear(); }
    }
    public void ClearInput()
    {
        try { SetInput(null); }
        finally { ReleaseOutput(); }
    }

    // Only the pure, unwrapped spacing calculation is reusable. Always inspect and replay
    // the current commands, including their actual brushes, glyphs, offsets and decorations.
    private readonly record struct SpacingOptions(Mode Mode, double Width, double MaxSpacing, bool JustifyLast, bool KeepPunctuation);
    private sealed record SpacingSnapshot(SpacingOptions Options, List<GlyphRunMetrics> Runs, List<GlyphRunPlan> Plans)
    {
        // Bound both object count and array sizes. Larger inputs still use the regular plan.
        internal static bool Fits(List<GlyphRunMetrics> runs) =>
            runs.Count <= 256 && runs.Sum(r => r.Text.Length + r.Advances.Length) <= 4096;

        internal bool Matches(SpacingOptions options, List<GlyphRunMetrics> runs)
        {
            if (Options != options || Runs.Count != runs.Count) return false;
            for (int i = 0; i < runs.Count; i++)
            {
                var a = Runs[i];
                var b = runs[i];
                if (a.Origin != b.Origin || a.Text != b.Text || a.LineHeight != b.LineHeight ||
                    !a.Advances.AsSpan().SequenceEqual(b.Advances) || !a.Ends.AsSpan().SequenceEqual(b.Ends))
                    return false;
            }
            return true;
        }
    }

    public DrawDescription Update(EffectDescription description)
    {
        if (disposed) throw new ObjectDisposedException(nameof(TextJustificationProcessor));
        if (input is null) throw new InvalidOperationException("入力画像がありません。");
        var priorSpacing = lastSpacing;
        lastSpacing = null;
        SpacingSnapshot? nextSpacing = null;
        bool wrap = effect.WrapBasis != WrapBasis.None;
        bool moveExceptions = effect.UseExceptions &&
            (effect.NumberPlacement != RowPlacement.Preserve || effect.TextPlacement != RowPlacement.Preserve);
        if (effect.Mode == Mode.Normal && !wrap && !moveExceptions)
        {
            PassThrough("通常配置");
            return description.DrawDescription;
        }
        using var commands = input.QueryInterfaceOrNull<ID2D1CommandList>();
        if (commands is null) { PassThrough("未適用：文字描画命令なし"); return description.DrawDescription; }
        using var geometryFactory = context.Factory;
        using var decorations = new GlyphDecorations(geometryFactory);
        using var analysis = new TextCommandSink(decorations: decorations, measureLineHeight: wrap,
            includeSymbols: effect.IncludeSymbols || effect.Mode == Mode.Anchor,
            marker: effect.Mode == Mode.Anchor ? effect.Marker : null, cache: characterMaps);
        TextCommandStream.Stream(commands, analysis);
        if (analysis.Unsupported is { } reason) { PassThrough("未適用：" + reason); return description.DrawDescription; }
        if (analysis.HasNestedImages)
        {
            var bounds = context.GetImageLocalBounds(input);
            if (bounds.Left >= bounds.Right || bounds.Top >= bounds.Bottom) { PassThrough("文字なし"); return description.DrawDescription; }
        }
        List<GlyphRunPlan> plans;
        try
        {
            int frame = description.ItemPosition.Frame, duration = description.ItemDuration.Frame, fps = description.FPS;
            WrapOptions? options = wrap ? new(effect.WrapBasis, effect.WrapWidth.GetValue(frame, duration, fps),
                effect.WrapMargin.GetValue(frame, duration, fps), effect.AvoidLineStart, effect.AvoidLineEnd,
                effect.KeepWords, effect.BreakAfterPunctuation, effect.HangPunctuation) : null;
            double width = effect.Width.GetValue(frame, duration, fps);
            MarkerSettings? marker = null;
            if (effect.Mode == Mode.Anchor)
            {
                double percent = effect.MarkerPosition.GetValue(frame, duration, fps);
                if (!double.IsFinite(percent) || !double.IsFinite(width) || width < 0)
                    throw new NotSupportedException("基準位置または指定幅が無効");
                marker = new(effect.Marker, Math.Clamp(percent, 0, 100), effect.Occurrence, effect.LeftSpacing,
                    effect.RightSpacing, effect.BeforeMarker, effect.AfterMarker, effect.MissingPlacement);
            }
            LineExceptions? exceptions = effect.UseExceptions
                ? new(effect.ExceptionNumbers, effect.ExceptionMatch, effect.ExceptionText) : null;
            RowSettings? settings = marker is null && exceptions is null ? null : new(marker, exceptions, effect.NumberPlacement, effect.TextPlacement);
            var key = new SpacingOptions(effect.Mode, width, effect.MaxSpacing.GetValue(frame, duration, fps),
                effect.JustifyLast, effect.KeepPunctuation);
            bool simple = options is null && settings is null;
            if (simple && priorSpacing?.Matches(key, analysis.Runs) == true)
            {
                plans = priorSpacing.Plans;
                nextSpacing = priorSpacing;
            }
            else
            {
                plans = GlyphSpacing.Plan(analysis.Runs, key.Mode, key.Width, key.MaxSpacing,
                    key.JustifyLast, key.KeepPunctuation, options, settings);
                if (simple && SpacingSnapshot.Fits(analysis.Runs))
                    nextSpacing = new(key, analysis.Runs, plans);
            }
        }
        catch (NotSupportedException ex) { PassThrough("未適用：" + ex.Message); return description.DrawDescription; }
        catch (ArgumentException) { effect.Status = "入力値エラー"; throw; }
        if (plans.Count == 0) { PassThrough("文字なし"); return description.DrawDescription; }
        if (decorations.HasCommands) {
            try {
                using var outlines = new TextCommandSink(plans: plans, decorations: decorations, collectOutlines: true);
                TextCommandStream.Stream(commands, outlines);
                if (outlines.Unsupported is { } limit) { PassThrough("未適用：" + limit); return description.DrawDescription; }
                if (!decorations.Resolve()) { PassThrough("未適用：文字に対応しない・曖昧な装飾"); return description.DrawDescription; }
            }
            catch (NotSupportedException ex) { PassThrough("未適用：" + ex.Message); return description.DrawDescription; }
        }

        ID2D1CommandList? pending = null;
        using var originalTarget = context.Target;
        var originalTransform = context.Transform;
        var originalAntialias = context.AntialiasMode;
        var originalTextAntialias = context.TextAntialiasMode;
        using var originalTextParameters = context.TextRenderingParams;
        var originalBlend = context.PrimitiveBlend;
        var originalUnit = context.UnitMode;
        context.GetTags(out var tag1, out var tag2);
        Exception? failure = null;
        bool drawing = false;
        try
        {
            pending = context.CreateCommandList();
            context.Target = pending;
            context.BeginDraw(); drawing = true;
            using var replay = new TextCommandSink(context, plans, decorations);
            TextCommandStream.Stream(commands, replay);
            drawing = false;
            context.EndDraw().CheckError();
            pending.Close().CheckError();
        }
        catch (Exception ex) { failure = ex; }
        finally
        {
            void Attempt(Action action) { try { action(); } catch (Exception ex) { failure = failure is null ? ex : new AggregateException(failure, ex); } }
            if (drawing) Attempt(() => context.EndDraw().CheckError());
            Attempt(() => context.Target = originalTarget);
            Attempt(() => context.Transform = originalTransform);
            Attempt(() => context.AntialiasMode = originalAntialias);
            Attempt(() => context.TextAntialiasMode = originalTextAntialias);
            Attempt(() => context.TextRenderingParams = originalTextParameters);
            Attempt(() => context.PrimitiveBlend = originalBlend);
            Attempt(() => context.UnitMode = originalUnit);
            Attempt(() => context.SetTags(tag1, tag2));
            Attempt(decorations.Dispose); // Recorded command lists retain their own geometry references.
        }
        if (failure is not null)
        {
            try { pending?.Dispose(); } catch (Exception ex) { failure = new AggregateException(failure, ex); }
            effect.Status = "描画失敗";
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
        var previous = output;
        output = pending;
        lastSpacing = nextSpacing;
        effect.Status = analysis.UsedGlyphMap ? "適用済み：字形ベース" : "適用済み";
        previous?.Dispose();
        return description.DrawDescription;
    }
    private void PassThrough(string status) { effect.Status = status; ReleaseOutput(); }
    private void ReleaseOutput() { var previous = output; output = null; previous?.Dispose(); }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        input = null;
        lastSpacing = null;
        try { ReleaseOutput(); }
        finally { characterMaps.Dispose(); }
    }
}
