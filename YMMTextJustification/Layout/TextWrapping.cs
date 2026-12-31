using System.ComponentModel.DataAnnotations;

namespace YMMTextJustification.Layout;

public enum WrapBasis
{
    [Display(Name = nameof(Texts.WrapBasisNone), ResourceType = typeof(Texts))] None,
    [Display(Name = nameof(Texts.WrapBasisLongestLine), ResourceType = typeof(Texts))] LongestLine,
    [Display(Name = nameof(Texts.WrapBasisShortestLine), ResourceType = typeof(Texts))] ShortestLine,
    [Display(Name = nameof(Texts.WrapBasisFixedWidth), ResourceType = typeof(Texts))] FixedWidth,
}

internal sealed record WrapOptions(WrapBasis Basis, double Width, double Margin, bool AvoidLineStart,
    bool AvoidLineEnd, bool KeepWords, bool BreakAfterPunctuation, bool HangPunctuation);

// Folding rules adapted from TextWrapping with the author's permission.
internal static class TextWrapping
{
    private const string ForbiddenAtStart = "、。，．,.：；:;？！?!‼⁇⁈⁉・…‥ー―‐゠–〜～）〕］｝〉》」』】〙〗〟’”｠»)]}ヽヾゝゞ々〻ぁぃぅぇぉっゃゅょゎゕゖァィゥェォッャュョヮヵヶㇰㇱㇲㇳㇴㇵㇶㇷㇸㇹㇺㇻㇼㇽㇾㇿ％%℃°′″､｡｣ｧｨｩｪｫｬｭｮｯｰ";
    private const string ForbiddenAtEnd = "（〔［｛〈《「『【〘〖〝‘“｟«([{｢";
    private const string Hangable = "、。，．,.､｡";
    private const string PreferredBreak = Hangable + "！？!?）〕］｝〉》」』】〙〗〟’”｠»)]}｣";

    internal static double GetWidth(IEnumerable<Line> lines, WrapOptions options)
    {
        if (!double.IsFinite(options.Width) || !double.IsFinite(options.Margin))
            throw new ArgumentException(Texts.InvalidWrapWidth);
        var visibleWidths = lines.Select(VisibleWidth).Where(width => width > 0).DefaultIfEmpty(0);
        double basis = options.Basis switch
        {
            WrapBasis.LongestLine => visibleWidths.Max(),
            WrapBasis.ShortestLine => visibleWidths.Min(),
            WrapBasis.FixedWidth => options.Width,
            _ => throw new ArgumentOutOfRangeException(nameof(options)),
        };
        return Math.Max(1, basis - 2 * options.Margin);
    }

    private static double VisibleWidth(Line line)
    {
        int last = line.Clusters.Count - 1;
        while (last >= 0 && IsBlank(line.Clusters[last]))
            last--;
        double width = 0;
        for (int i = 0; i <= last; i++)
            width += line.Clusters[i].Advance;
        return width;
    }

    internal static IEnumerable<Range> Split(IReadOnlyList<Cluster> clusters, double width, WrapOptions options)
    {
        // Measure each candidate once and remember the last legal and preferred breaks.
        int start = 0;
        while (start < clusters.Count)
        {
            double used = clusters[start].Advance;
            int lastBreak = start, preferredBreak = start;
            int end = start + 1;
            char lastVisible = IsBlank(clusters[start]) ? '\0' : clusters[start].LastBase;
            for (; end < clusters.Count; end++)
            {
                var next = clusters[end];
                bool blank = IsBlank(next);
                if (!blank && CanBreak(clusters[end - 1], next, options))
                {
                    lastBreak = end;
                    if (PreferredBreak.Contains(lastVisible))
                        preferredBreak = end;
                }
                used += next.Advance;
                if (!blank && used > width + .001 && !(options.HangPunctuation && Hangable.Contains(next.Text[0])))
                {
                    end = options.BreakAfterPunctuation && preferredBreak > start ? preferredBreak :
                        lastBreak > start ? lastBreak : end;
                    break;
                }
                if (!blank)
                    lastVisible = next.LastBase;
            }
            while (end < clusters.Count && IsBlank(clusters[end]))
                end++;
            yield return start..end;
            start = end;
        }
    }

    private static bool CanBreak(Cluster previous, Cluster next, WrapOptions options)
    {
        char before = previous.LastBase, after = next.Text[0];
        if (options.AvoidLineStart && ForbiddenAtStart.Contains(after))
            return false;
        if (IsBlank(previous))
            return true;
        return !(options.AvoidLineEnd && ForbiddenAtEnd.Contains(before)) &&
            !(options.KeepWords && IsWordPart(before) && IsWordPart(after));
    }

    private static bool IsBlank(Cluster cluster) => cluster.Text.All(c => char.IsWhiteSpace(c) || c == '\u200b');

    private static bool IsWordPart(char c) =>
        (c < '\u2e80' && char.IsLetterOrDigit(c)) ||
        c is >= '０' and <= '９' or >= 'Ａ' and <= 'Ｚ' or >= 'ａ' and <= 'ｚ'
            or >= '\ufb00' and <= '\ufb06' or '\'' or '’' or '-' or '_';
}
