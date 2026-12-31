using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace YMMTextJustification.Layout;

public enum MatchKind
{
    [Display(Name = nameof(Texts.MatchKindExact), ResourceType = typeof(Texts))] Exact,
    [Display(Name = nameof(Texts.MatchKindContains), ResourceType = typeof(Texts))] Contains,
    [Display(Name = nameof(Texts.MatchKindStartsWith), ResourceType = typeof(Texts))] StartsWith,
}

internal sealed class LineExceptions(string? numbers, MatchKind kind, string? pattern)
{
    // Match the command sink's text limit and bound work on malformed settings.
    private const int MaxInputLength = 100000;
    private readonly List<(int First, int Last)> ranges = ParseRanges(numbers);
    private readonly string? value = pattern is { Length: <= MaxInputLength } && !string.IsNullOrWhiteSpace(pattern) ? pattern : null;

    internal bool MatchesNumber(int oneBasedRow)
    {
        if (oneBasedRow < 1) return false;
        int low = 0, high = ranges.Count - 1;
        while (low <= high)
        {
            int middle = (low + high) / 2;
            var (first, last) = ranges[middle];
            if (oneBasedRow < first) high = middle - 1;
            else if (oneBasedRow > last) low = middle + 1;
            else return true;
        }
        return false;
    }

    internal bool MatchesText(string text)
    {
        if (value is null || string.IsNullOrEmpty(text)) return false;
        return kind switch
        {
            MatchKind.Exact => text.Equals(value, StringComparison.Ordinal),
            MatchKind.Contains => text.Contains(value, StringComparison.Ordinal),
            MatchKind.StartsWith => text.StartsWith(value, StringComparison.Ordinal),
            _ => false,
        };
    }

    // Parse once per layout. Never expand a range, even for 1-2147483647.
    private static List<(int First, int Last)> ParseRanges(string? numbers)
    {
        var ranges = new List<(int First, int Last)>();
        if (numbers is null || numbers.Length > MaxInputLength) return ranges;
        ReadOnlySpan<char> input = numbers;
        foreach (var part in input.Split(','))
        {
            var token = input[part];
            int dash = token.IndexOf('-');
            if (!TryNumber(dash < 0 ? token : token[..dash], out int first)) continue;
            int last = first;
            if (dash >= 0 && (!TryNumber(token[(dash + 1)..], out last) || last < first)) continue;
            ranges.Add((first, last));
        }

        // Merge overlaps so binary search also works for duplicates and nested ranges.
        ranges.Sort();
        int count = 0;
        for (int i = 0; i < ranges.Count; i++)
        {
            var next = ranges[i];
            if (count == 0 || ranges[count - 1].Last < next.First)
                ranges[count++] = next;
            else if (next.Last > ranges[count - 1].Last)
                ranges[count - 1] = (ranges[count - 1].First, next.Last);
        }
        ranges.RemoveRange(count, ranges.Count - count);
        return ranges;

        static bool TryNumber(ReadOnlySpan<char> s, out int number)
        {
            s = s.Trim();
            return int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out number) &&
                number > 0 && !s.ContainsAnyExceptInRange('0', '9');
        }
    }
}
