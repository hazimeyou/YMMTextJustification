using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace YMMTextJustification.Layout;

public enum Mode
{
    [Display(Name = nameof(Texts.ModeNormal), ResourceType = typeof(Texts))] Normal = 0,
    [Display(Name = nameof(Texts.ModeLongestLine), ResourceType = typeof(Texts))] LongestLine = 1,
    [Display(Name = nameof(Texts.ModeFixedWidth), ResourceType = typeof(Texts))] FixedWidth = 2,
    [Display(Name = nameof(Texts.ModeFirstLine), ResourceType = typeof(Texts))] FirstLine = 3,
    [Display(Name = nameof(Texts.ModeAnchor), ResourceType = typeof(Texts))] Anchor = 4,
}
public enum BreakKind { Explicit, SoftWrap, ParagraphEnd }
public record Cluster(string Text, double Advance, bool EligibleAfter = true)
{
    // Existing punctuation and word tables use BMP characters. Skip only trailing
    // marks (including supplementary variation selectors), without reshaping text.
    internal char LastBase
    {
        get
        {
            int i = Text.Length - 1;
            while (i > 0)
            {
                if (char.IsSurrogatePair(Text, i - 1)) i--;
                if (CharUnicodeInfo.GetUnicodeCategory(Text, i) is not
                    (UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark))
                    break;
                if (i == 0) break;
                i--;
            }
            return Text[i];
        }
    }
}
public record Line(string Text, IReadOnlyList<Cluster> Clusters, BreakKind Break);
public record LineResult(double Width, double Adjustment, double FinalWidth, double[] Positions, string? Diagnostic);
public record LayoutResult(double Target, IReadOnlyList<LineResult> Lines);

public static class TextJustificationCalculator
{
    // Measurement and shaping belong to the caller. Clusters must match the original line.
    public static LayoutResult Calculate(IReadOnlyList<Line> lines, Mode mode, double? fixedWidth, bool justifyLast, double maxSpacing)
    {
        if (mode == Mode.Anchor) throw new ArgumentException(Texts.MissingMarkerSettings, nameof(mode));
        if (!Enum.IsDefined(mode) || !double.IsFinite(maxSpacing) || maxSpacing < 0) throw new ArgumentException(Texts.InvalidModeOrSpacing);
        if (mode == Mode.FixedWidth && (fixedWidth is null || !double.IsFinite(fixedWidth.Value) || fixedWidth < 0)) throw new ArgumentException(Texts.InvalidFixedWidth);
        foreach (var line in lines)
        {
            if (string.Concat(line.Clusters.Select(c => c.Text)) != line.Text ||
                line.Clusters.Any(c => string.IsNullOrEmpty(c.Text) || !double.IsFinite(c.Advance) || c.Advance < 0))
                throw new ArgumentException(Texts.InvalidClusters);
            // Never accept a boundary within a Unicode text element, even if a caller supplies one.
            if (!HasWholeTextElements(line.Text, line.Clusters)) throw new ArgumentException(Texts.SplitTextElement);
        }
        var widths = lines.Select(l => l.Clusters.Sum(c => c.Advance)).ToArray();
        if (widths.Any(width => !double.IsFinite(width)))
            throw new ArgumentException(Texts.LineWidthOverflow, nameof(lines));
        double target = mode switch { Mode.FixedWidth => fixedWidth!.Value, Mode.LongestLine => widths.DefaultIfEmpty(0).Max(), Mode.FirstLine => widths.FirstOrDefault(), _ => 0 };
        var results = new List<LineResult>();
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i]; var width = widths[i];
            bool last = line.Break == BreakKind.ParagraphEnd || i == lines.Count - 1;
            results.Add(Place(line.Clusters, width, mode != Mode.Normal && (justifyLast || !last) ? target : null, maxSpacing));
        }
        return new(target, results);
    }

    // Both callers have already established that the clusters concatenate to text.
    // Walk forward once, allowing a shaped cluster to contain multiple text elements.
    internal static bool HasWholeTextElements(string text, IReadOnlyList<Cluster> clusters)
    {
        int boundary = 0, end = 0;
        for (int i = 0; i < clusters.Count; i++)
        {
            end += clusters[i].Text.Length;
            while (boundary < end && boundary < text.Length)
                boundary += StringInfo.GetNextTextElementLength(text.AsSpan(boundary));
            if (boundary != end) return false;
        }
        return end == text.Length;
    }

    // The same spacing limits and eligible boundaries apply to a full row and either side of a marker.
    internal static LineResult Place(IReadOnlyList<Cluster> clusters, double width, double? target, double maxSpacing)
    {
        int eligible = clusters.Take(Math.Max(0, clusters.Count - 1)).Count(c => c.EligibleAfter);
        double extra = 0;
        string? diagnostic = null;
        if (target.HasValue)
        {
            double delta = target.Value - width;
            if (delta < -1e-9) diagnostic = "overflow: compression disabled";
            else if (delta > 1e-9 && eligible == 0) diagnostic = "no eligible boundaries";
            else if (delta > 1e-9)
            {
                extra = Math.Min(delta / eligible, maxSpacing);
                if (extra * eligible < delta - 1e-9) diagnostic = "spacing limit reached";
            }
        }
        var positions = new double[clusters.Count];
        double x = 0;
        for (int j = 0; j < positions.Length; j++)
        {
            positions[j] = x;
            x += clusters[j].Advance;
            if (j + 1 < positions.Length && clusters[j].EligibleAfter) x += extra;
        }
        return new(width, extra, x, positions, diagnostic);
    }

    // A single newline is a hard line break within a paragraph; an empty line ends a paragraph.
    // This parser does not infer soft wrapping; a renderer must supply those lines explicitly.
    public static IReadOnlyList<(string Text, BreakKind Break)> SplitLines(string text)
    {
        var parts = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        return parts.Select((s, i) => (s, i == parts.Length - 1 || parts[i + 1].Length == 0 || s.Length == 0 ? BreakKind.ParagraphEnd : BreakKind.Explicit)).ToArray();
    }
}
