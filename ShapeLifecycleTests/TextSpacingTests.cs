using System.ComponentModel.DataAnnotations;
using System.Reflection;
using YMMTextJustification;
using YMMTextJustification.Layout;
using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;

internal static class TextSpacingTests
{
    internal static void Run(IGraphicsDevicesAndContext devices, TimelineItemSourceDescription time)
    {
        void Check(bool value, string name) { if (!value) throw new Exception(name); Console.WriteLine("PASS R21 " + name); }
        var line = new Line("春は桜、夏は海。", "春は桜、夏は海。".Select(c => new Cluster(c.ToString(), 10)).ToArray(), BreakKind.Explicit);
        var protectedLine = SpacingPolicy.Apply(line, true);
        var result = TextJustificationCalculator.Calculate([protectedLine], Mode.FixedWidth, 400, true, 100);
        Check(result.Lines[0].Positions[3] - result.Lines[0].Positions[2] == 10 &&
              result.Lines[0].Positions[4] - result.Lines[0].Positions[3] == 10 &&
              result.Lines[0].Positions[7] - result.Lines[0].Positions[6] == 10, "punctuation neighbors retain original advances");
        Check(result.Lines[0].FinalWidth == 400 && line.Clusters.All(c => c.EligibleAfter), "spacing redistributes without modifying original clusters");
        var parameter = new TextJustificationShapeParameter { Text = "春は海。", Mode = Mode.FixedWidth, JustifyLast = true, KeepPunctuation = true };
        parameter.Width.SetFirstValue(500);
        var segments = SegmentLayout.Read("", parameter.Text).SplitCharacters(0);
        var geometry = TextJustificationShapeSource.Preview(parameter, segments, 48);
        parameter.SegmentData = segments.Save();
        Check(Math.Abs(geometry[3].Origin.X - geometry[2].Origin.X - geometry[2].Width) < .001, "punctuation policy crosses saved group boundaries");
        using (var source = parameter.CreateShapeSource(devices))
        {
            source.Update(time);
            foreach (var font in new[] { "Arial", "MS Mincho", "Yu Gothic" })
            {
                parameter.Font = font; source.Update(time);
                Check(parameter.FontSize.GetFirstValue() == 48, "shape font change keeps size setting " + font);
            }
        }
        var restored = new TextJustificationShapeParameter(parameter.GetSharedData());
        Check(restored.KeepPunctuation && restored.SegmentData == parameter.SegmentData, "shared store retains punctuation and hidden segment data");
        Check(typeof(TextJustificationShapeParameter).GetProperty(nameof(parameter.SegmentData))!.GetCustomAttribute<DisplayAttribute>() is null,
            "segment setting hidden without removing property or editor implementation");
        var run = new GlyphRunMetrics(new(0, 0), "海。", 0, [40, 40], [1, 1, 2, 2]);
        var plan = GlyphSpacing.Plan([run], Mode.FixedWidth, 400, 500, true, true).Single();
        Check(plan.Advances.SequenceEqual(new float[] { 40, 40 }), "effect does not expand between character and full stop");
        var ligature = new GlyphRunMetrics(new(0, 0), "ffiA", 0, [30, 20], [3, 1, 4, 2]);
        Check(GlyphSpacing.Plan([ligature], Mode.FixedWidth, 100, 500, true, false).Single().Advances.SequenceEqual(new float[] { 80, 20 }), "effect expands after shaped ligature, never inside it");
    }
}
