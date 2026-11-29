using System.Numerics;
using YMMTextJustification.Layout;

namespace YMMTextJustification;

internal sealed record GlyphRunMetrics(Vector2 Origin, string Text, int TextPosition, float[] Advances, int[] Ends);
internal sealed record GlyphRunPlan(float Shift, float[] Advances);

internal static class GlyphSpacing
{
    // One entry is one shaped cluster, not one UTF-16 code unit or one glyph.
    internal static List<GlyphRunPlan> Plan(IReadOnlyList<GlyphRunMetrics> runs, Mode mode, double width, double maxSpacing, bool justifyLast, bool keepPunctuation)
    {
        var rows = new List<List<int>>();
        for (int i = 0; i < runs.Count; i++)
        {
            if (rows.Count == 0 || Math.Abs(runs[rows[^1][0]].Origin.Y - runs[i].Origin.Y) > .01f)
                rows.Add([]);
            rows[^1].Add(i);
        }
        var lines = new List<Line>();
        foreach (var row in rows)
        {
            var clusters = new List<Cluster>();
            float expected = runs[row[0]].Origin.X;
            foreach (int index in row)
            {
                var run = runs[index];
                // Gaps/overlays can be positioning tags, ruby or decoration. Do not reinterpret them as letter spacing.
                if (Math.Abs(run.Origin.X - expected) > .05f)
                    throw new NotSupportedException("文字列内の個別位置指定");
                int textStart = 0, glyphStart = 0;
                for (int i = 0; i < run.Ends.Length; i += 2)
                {
                    int textEnd = run.Ends[i], glyphEnd = run.Ends[i + 1];
                    double advance = 0;
                    for (int glyph = glyphStart; glyph < glyphEnd; glyph++) advance += run.Advances[glyph];
                    clusters.Add(new(run.Text[textStart..textEnd], advance));
                    textStart = textEnd; glyphStart = glyphEnd;
                }
                expected += run.Advances.Sum();
            }
            var text = string.Concat(clusters.Select(c => c.Text));
            // A callback boundary may split a grapheme across fonts. Reject rather than introduce a new spacing boundary.
            var valid = System.Globalization.StringInfo.ParseCombiningCharacters(text).Append(text.Length).ToHashSet();
            int offset = 0;
            foreach (var cluster in clusters) { offset += cluster.Text.Length; if (!valid.Contains(offset)) throw new NotSupportedException("フォントをまたぐ結合文字"); }
            lines.Add(SpacingPolicy.Apply(new(text, clusters, BreakKind.Explicit), keepPunctuation));
        }
        var layout = TextJustificationCalculator.Calculate(lines, mode, width, justifyLast, maxSpacing);
        // A video effect has no TextItem alignment property. Recognize a shared line anchor
        // from the original shaped positions; otherwise preserve the existing left/indent policy.
        bool SharesAnchor(double fraction) {
            if (rows.Count < 2) return false;
            double anchor = runs[rows[0][0]].Origin.X + layout.Lines[0].Width * fraction;
            for (int row = 1; row < rows.Count; row++)
                if (Math.Abs(runs[rows[row][0]].Origin.X + layout.Lines[row].Width * fraction - anchor) > .05)
                    return false;
            return true;
        }
        double alignment = 0;
        if (!SharesAnchor(0)) {
            if (SharesAnchor(.5)) alignment = .5;
            else if (SharesAnchor(1)) alignment = 1;
        }
        var plans = new GlyphRunPlan[runs.Count];
        for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            float extra = (float)layout.Lines[rowIndex].Adjustment;
            float shift = (float)(-alignment * (layout.Lines[rowIndex].FinalWidth - layout.Lines[rowIndex].Width));
            int clusterIndex = 0;
            foreach (int index in row)
            {
                var run = runs[index];
                var advances = (float[])run.Advances.Clone();
                float startShift = shift;
                for (int i = 1; i < run.Ends.Length; i += 2)
                {
                    bool last = index == row[^1] && i == run.Ends.Length - 1;
                    if (!last && lines[rowIndex].Clusters[clusterIndex].EligibleAfter) { advances[run.Ends[i] - 1] += extra; shift += extra; }
                    clusterIndex++;
                }
                plans[index] = new(startShift, advances);
            }
        }
        return plans.ToList();
    }
}
