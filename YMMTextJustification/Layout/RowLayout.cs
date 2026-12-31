using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace YMMTextJustification.Layout;

public enum SideSpacing
{
    [Display(Name = nameof(Texts.SideSpacingNatural), ResourceType = typeof(Texts))] Natural,
    [Display(Name = nameof(Texts.SideSpacingJustify), ResourceType = typeof(Texts))] Justify,
}

public enum RowPlacement
{
    [Display(Name = nameof(Texts.RowPlacementPreserve), ResourceType = typeof(Texts))] Preserve,
    [Display(Name = nameof(Texts.RowPlacementLeft), ResourceType = typeof(Texts))] Left,
    [Display(Name = nameof(Texts.RowPlacementCenter), ResourceType = typeof(Texts))] Center,
    [Display(Name = nameof(Texts.RowPlacementRight), ResourceType = typeof(Texts))] Right,
    [Display(Name = nameof(Texts.RowPlacementJustify), ResourceType = typeof(Texts))] Justify,
}

internal sealed record MarkerSettings(string Text, double Percent, int Occurrence, SideSpacing Left, SideSpacing Right,
    double Before, double After, RowPlacement Missing);
internal sealed record RowSettings(MarkerSettings? Marker, LineExceptions? Exceptions, RowPlacement NumberPlacement,
    RowPlacement TextPlacement)
{
    internal RowPlacement? ExceptionFor(int number, string text)
    {
        if (Exceptions is null) return null;
        if (Exceptions.MatchesNumber(number)) return NumberPlacement;
        return Exceptions.MatchesText(text) ? TextPlacement : null;
    }
}
internal sealed record DisplayLine(Line Line, double Anchor, RowPlacement? Exception);

internal static class RowLayout
{
    // Return absolute horizontal positions in the same transformed space as the glyph advances.
    internal static double[][] Calculate(List<DisplayLine> rows, double alignment, Mode mode, double width,
        double maxSpacing, bool justifyLast, RowSettings? settings)
    {
        var marker = settings?.Marker;
        var layout = TextJustificationCalculator.Calculate(rows.Select(r => r.Line).ToArray(),
            mode == Mode.Anchor ? Mode.FixedWidth : mode, width, justifyLast, maxSpacing);
        var target = mode == Mode.Normal ? layout.Lines.Max(l => l.Width) : layout.Target;
        double origin = rows.Min(r => r.Anchor) - target * alignment;
        var matches = new int[rows.Count];
        Array.Fill(matches, -1);
        double minLeft = 0, minRight = 0;
        if (marker is not null && marker.Text.Length is > 0 and <= 100000 &&
            StringInfo.GetNextTextElementLength(marker.Text) == marker.Text.Length)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Exception.HasValue || (!justifyLast && i == rows.Count - 1)) continue;
                var clusters = rows[i].Line.Clusters;
                int index = matches[i] = FindMarker(clusters, marker);
                if (index < 0) continue;
                double left = clusters.Take(index).Sum(c => c.Advance);
                minLeft = Math.Max(minLeft, left + (index > 0 ? marker.Before : 0));
                minRight = Math.Max(minRight, layout.Lines[i].Width - left + (index + 1 < clusters.Count ? marker.After : 0));
            }
        }
        // Clamp once across all participating rows. If both sides cannot fit, allow right overflow.
        double column = Math.Clamp(target * (marker?.Percent ?? 0) / 100, minLeft, Math.Max(minLeft, target - minRight));
        var positions = new double[rows.Count][];
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var line = layout.Lines[i];
            var clusters = row.Line.Clusters;
            if (matches[i] >= 0)
            {
                positions[i] = AlignMarker(clusters, matches[i], marker!, origin, column, target, maxSpacing);
                continue;
            }

            RowPlacement? placement = row.Exception ??
                (!justifyLast && i == rows.Count - 1 ? RowPlacement.Preserve : marker?.Missing);
            if (placement is null)
            {
                positions[i] = Translate(line.Positions, row.Anchor - alignment * line.FinalWidth);
                continue;
            }
            bool justify = placement == RowPlacement.Justify;
            var placed = TextJustificationCalculator.Place(clusters, line.Width, justify ? target : null, maxSpacing);
            double x = placement switch
            {
                RowPlacement.Left => origin,
                RowPlacement.Center => origin + (target - line.Width) / 2,
                RowPlacement.Right => origin + target - line.Width,
                _ => row.Anchor - alignment * placed.FinalWidth,
            };
            positions[i] = Translate(placed.Positions, x);
        }
        return positions;
    }

    private static int FindMarker(IReadOnlyList<Cluster> clusters, MarkerSettings marker)
    {
        int seen = 0, last = -1;
        for (int i = 0; i < clusters.Count; i++)
        {
            if (clusters[i].Text != marker.Text) continue;
            last = i;
            if (++seen == marker.Occurrence) return i;
        }
        return marker.Occurrence == 0 ? last : -1;
    }

    private static double[] Translate(double[] positions, double x)
    {
        for (int i = 0; i < positions.Length; i++) positions[i] += x;
        return positions;
    }

    private static double[] AlignMarker(IReadOnlyList<Cluster> clusters, int index, MarkerSettings marker,
        double origin, double column, double target, double maxSpacing)
    {
        double leftEnd = column - marker.Before;
        double rightStart = column + clusters[index].Advance + marker.After;
        var left = Side(clusters.Take(index).ToArray(), marker.Left, leftEnd);
        var right = Side(clusters.Skip(index + 1).ToArray(), marker.Right, target - rightStart);
        var positions = new double[clusters.Count];
        Translate(left.Positions, origin + leftEnd - left.FinalWidth).CopyTo(positions, 0);
        positions[index] = origin + column;
        Translate(right.Positions, origin + rightStart).CopyTo(positions, index + 1);
        return positions;

        LineResult Side(Cluster[] part, SideSpacing spacing, double available) =>
            TextJustificationCalculator.Place(part, part.Sum(c => c.Advance),
                spacing == SideSpacing.Justify ? available : null, maxSpacing);
    }
}
