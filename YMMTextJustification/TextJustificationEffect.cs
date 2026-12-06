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
    protected override IEnumerable<IAnimatable> GetAnimatables() => [Width, MaxSpacing, WrapWidth, WrapMargin];
    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription desc) => [];
}

// The input belongs to the host. Only the command list produced here belongs to this processor.
internal sealed class TextJustificationProcessor(ID2D1DeviceContext6 context, TextJustificationEffect effect) : IVideoEffectProcessor
{
    private ID2D1Image? input;
    private ID2D1CommandList? output;
    private bool disposed;
    public ID2D1Image Output => output ?? input ?? throw new InvalidOperationException("入力画像がありません。");
    public void SetInput(ID2D1Image? image) { input = image; }
    public void ClearInput() { input = null; ReleaseOutput(); }

    public DrawDescription Update(EffectDescription description)
    {
        if (disposed) throw new ObjectDisposedException(nameof(TextJustificationProcessor));
        if (input is null) throw new InvalidOperationException("入力画像がありません。");
        bool wrap = effect.WrapBasis != WrapBasis.None;
        if (effect.Mode == Mode.Normal && !wrap) { PassThrough("通常配置"); return description.DrawDescription; }
        using var commands = input.QueryInterfaceOrNull<ID2D1CommandList>();
        if (commands is null) { PassThrough("未適用：文字描画命令なし"); return description.DrawDescription; }
        using var geometryFactory = context.Factory;
        using var decorations = new GlyphDecorations(geometryFactory);
        using var analysis = new TextCommandSink(decorations: decorations, measureLineHeight: wrap);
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
            plans = GlyphSpacing.Plan(analysis.Runs, effect.Mode, effect.Width.GetValue(frame, duration, fps),
                effect.MaxSpacing.GetValue(frame, duration, fps), effect.JustifyLast, effect.KeepPunctuation, options);
        }
        catch (NotSupportedException ex) { PassThrough("未適用：" + ex.Message); return description.DrawDescription; }
        catch (ArgumentException) { effect.Status = "入力値エラー"; throw; }
        if (plans.Count == 0) { PassThrough("文字なし"); return description.DrawDescription; }
        if (decorations.HasCommands) {
            try {
                using var outlines = new TextCommandSink(plans: plans, decorations: decorations, collectOutlines: true);
                TextCommandStream.Stream(commands, outlines);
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
        effect.Status = analysis.UsedGlyphMap ? "適用済み：字形ベース" : "適用済み";
        previous?.Dispose();
        return description.DrawDescription;
    }
    private void PassThrough(string status) { effect.Status = status; ReleaseOutput(); }
    private void ReleaseOutput() { var previous = output; output = null; previous?.Dispose(); }
    public void Dispose() { if (disposed) return; disposed = true; input = null; ReleaseOutput(); }
}
