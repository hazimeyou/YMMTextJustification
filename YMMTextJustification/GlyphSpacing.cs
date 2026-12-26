using System.Numerics;
using Vortice.DirectWrite;
using YMMTextJustification.Layout;

namespace YMMTextJustification;

internal sealed record GlyphRunMetrics(Vector2 Origin, string Text, float LineHeight, float[] Advances, int[] Ends);
internal sealed record GlyphRunPlan(float Shift, float[] Advances, Vector2[]? GlyphShifts = null)
{
    // Both native draw and outline calls consume the array as read-only input.
    internal float[] GetAdvances(Matrix3x2 transform)
    {
        if (transform.M11 == 1) return Advances;
        var scaled = new float[Advances.Length];
        for (int i = 0; i < scaled.Length; i++) scaled[i] = Advances[i] / transform.M11;
        return scaled;
    }

    internal GlyphOffset[]? GetOffsets(GlyphOffset[]? original, Matrix3x2 transform)
    {
        if (GlyphShifts is null)
            return original;
        var offsets = original is null ? new GlyphOffset[GlyphShifts.Length] : (GlyphOffset[])original.Clone();
        for (int i = 0; i < offsets.Length; i++)
        {
            offsets[i].AdvanceOffset += GlyphShifts[i].X / transform.M11;
            offsets[i].AscenderOffset -= GlyphShifts[i].Y / transform.M22;
        }
        return offsets;
    }
}

internal static class GlyphSpacing
{
    // One entry is one shaped cluster, not one UTF-16 code unit or one glyph.
    internal static List<GlyphRunPlan> Plan(IReadOnlyList<GlyphRunMetrics> runs, Mode mode, double width, double maxSpacing,
        bool justifyLast, bool keepPunctuation, WrapOptions? wrap, RowSettings? settings = null)
    {
        if (runs.Count == 0)
            return [];
        var rows = new List<List<int>>();
        const float baselineTolerance = .01f;
        bool outOfOrder = false;
        for (int i = 0; i < runs.Count; i++)
        {
            if (rows.Count == 0 || Math.Abs(runs[rows[^1][0]].Origin.Y - runs[i].Origin.Y) > baselineTolerance)
            {
                if (rows.Count > 0 && runs[i].Origin.Y < runs[rows[^1][0]].Origin.Y)
                    outOfOrder = true;
                rows.Add([]);
            }
            rows[^1].Add(i);
        }
        // A nonadjacent return to an earlier baseline creates two independently
        // expanding segments on one row. Keep distinct, unordered rows usable.
        if (outOfOrder)
        {
            var baselines = rows.SelectMany((row, id) => row.Select(i => (Y: runs[i].Origin.Y, Row: id)))
                .OrderBy(b => b.Y).ToArray();
            for (int i = 1; i < baselines.Length; i++)
                if (baselines[i].Row != baselines[i - 1].Row && baselines[i].Y - baselines[i - 1].Y <= baselineTolerance)
                    throw new NotSupportedException("行の並び順");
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
            var text = row.Count == 1 ? runs[row[0]].Text : string.Concat(clusters.Select(c => c.Text));
            // A callback boundary may split a grapheme across fonts. Reject rather than introduce a new spacing boundary.
            if (!TextJustificationCalculator.HasWholeTextElements(text, clusters))
                throw new NotSupportedException("フォントをまたぐ結合文字");
            lines.Add(SpacingPolicy.Apply(new(text, clusters, BreakKind.Explicit), keepPunctuation));
        }
        var widths = lines.Select(line => line.Clusters.Sum(cluster => cluster.Advance)).ToArray();
        // A video effect has no TextItem alignment property. Recognize a shared line anchor
        // from the original shaped positions; otherwise preserve the existing left/indent policy.
        bool SharesAnchor(double fraction) {
            if (rows.Count < 2) return false;
            double anchor = runs[rows[0][0]].Origin.X + widths[0] * fraction;
            for (int row = 1; row < rows.Count; row++)
                if (Math.Abs(runs[rows[row][0]].Origin.X + widths[row] * fraction - anchor) > .05)
                    return false;
            return true;
        }
        double alignment = 0;
        if (!SharesAnchor(0)) {
            if (SharesAnchor(.5)) alignment = .5;
            else if (SharesAnchor(1)) alignment = 1;
        }

        if (wrap is not null)
        {
            double wrapWidth = TextWrapping.GetWidth(lines, wrap);
            var segments = lines.Select(line => TextWrapping.Split(line.Clusters, wrapWidth, wrap).ToArray()).ToArray();
            if (settings is not null || segments.Any(line => line.Length > 1))
                return PlanWrapped(runs, rows, lines, widths, segments, alignment, mode, width, maxSpacing, justifyLast, settings);
        }
        else if (settings is not null)
        {
            var segments = lines.Select(l => new[] { 0..l.Clusters.Count }).ToArray();
            return PlanWrapped(runs, rows, lines, widths, segments, alignment, mode, width, maxSpacing, justifyLast, settings);
        }

        var layout = TextJustificationCalculator.Calculate(lines, mode, width, justifyLast, maxSpacing);
        var plans = new GlyphRunPlan[runs.Count];
        for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            double extra = layout.Lines[rowIndex].Adjustment;
            double shift = -alignment * (layout.Lines[rowIndex].FinalWidth - layout.Lines[rowIndex].Width);
            int clusterIndex = 0;
            foreach (int index in row)
            {
                var run = runs[index];
                var advances = (float[])run.Advances.Clone();
                float startShift = (float)shift;
                for (int i = 1; i < run.Ends.Length; i += 2)
                {
                    bool last = index == row[^1] && i == run.Ends.Length - 1;
                    if (!last && lines[rowIndex].Clusters[clusterIndex].EligibleAfter) { advances[run.Ends[i] - 1] += (float)extra; shift += extra; }
                    clusterIndex++;
                }
                plans[index] = new(startShift, advances);
            }
        }
        return plans.ToList();
    }

    private static List<GlyphRunPlan> PlanWrapped(IReadOnlyList<GlyphRunMetrics> runs, List<List<int>> rows,
        List<Line> sourceLines, double[] widths, Range[][] segments, double alignment, Mode mode, double width,
        double maxSpacing, bool justifyLast, RowSettings? settings)
    {
        var wrappedLines = new List<DisplayLine>();
        for (int i = 0; i < rows.Count; i++)
        {
            var source = sourceLines[i];
            var ranges = segments[i];
            double anchor = runs[rows[i][0]].Origin.X + widths[i] * alignment;
            var except = settings?.ExceptionFor(i + 1, source.Text);
            foreach (var range in ranges)
            {
                var clusters = source.Clusters.Skip(range.Start.Value).Take(range.End.Value - range.Start.Value).ToArray();
                wrappedLines.Add(new(new Line(string.Concat(clusters.Select(c => c.Text)), clusters,
                    range.End.Value == source.Clusters.Count ? BreakKind.Explicit : BreakKind.SoftWrap), anchor, except));
            }
        }

        var positions = RowLayout.Calculate(wrappedLines, alignment, mode, width, maxSpacing, justifyLast, settings);
        var plans = runs.Select(run => new GlyphRunPlan(0, run.Advances, new Vector2[run.Advances.Length])).ToList();
        // Require monotonic baselines even without wraps: separate branches at the same Y
        // could otherwise move onto one another when aligned to the same column.
        bool rangesNeedHeight = segments.Any(ranges => ranges.Length > 1);
        double addedHeight = 0;
        int outputRow = 0;
        for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            var origin = runs[row[0]].Origin;
            float naturalHeight = row.Max(i => runs[i].LineHeight);
            float lineHeight = naturalHeight;
            if (rows.Count > 1)
            {
                float distance = rowIndex + 1 < rows.Count ? runs[rows[rowIndex + 1][0]].Origin.Y - origin.Y
                    : origin.Y - runs[rows[rowIndex - 1][0]].Origin.Y;
                if (!float.IsFinite(distance) || distance <= 0)
                    throw new NotSupportedException("行の並び順");
                // Preserve the original gap, including blank lines, without repeating it for each inserted line.
                if (distance < naturalHeight * 1.6f)
                    lineHeight = distance;
            }
            if (!float.IsFinite(lineHeight) || (rangesNeedHeight && lineHeight <= 0))
                throw new NotSupportedException("行の高さ");

            var ranges = segments[rowIndex];
            int cluster = 0, segment = 0;
            foreach (int index in row)
            {
                var run = runs[index];
                int glyphStart = 0;
                double glyphX = run.Origin.X;
                for (int i = 1; i < run.Ends.Length; i += 2)
                {
                    double x = positions[outputRow][cluster - ranges[segment].Start.Value];
                    double y = origin.Y + addedHeight + segment * (double)lineHeight;
                    var shift = new Vector2((float)(x - glyphX), (float)(y - run.Origin.Y));
                    if (!float.IsFinite(shift.X) || !float.IsFinite(shift.Y))
                        throw new NotSupportedException("描画位置の上限");

                    int glyphEnd = run.Ends[i];
                    Array.Fill(plans[index].GlyphShifts!, shift, glyphStart, glyphEnd - glyphStart);
                    for (int glyph = glyphStart; glyph < glyphEnd; glyph++)
                        glyphX += run.Advances[glyph];
                    glyphStart = glyphEnd;
                    if (++cluster == ranges[segment].End.Value) { segment++; outputRow++; }
                }
            }
            addedHeight += (ranges.Length - 1) * (double)lineHeight;
        }
        return plans;
    }
}
