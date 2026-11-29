using System.Globalization;
using System.Text.Json;

namespace YMMTextJustification;

public sealed record TextSegment(int Start, int Length, double X = 0, double Y = 0,
    double Rotation = 0, double ScaleX = 1, double ScaleY = 1, uint? Color = null, Guid Id = default)
{
    internal int End => Start + Length;
    internal bool IsValid => double.IsFinite(X) && Math.Abs(X) <= 100000 &&
        double.IsFinite(Y) && Math.Abs(Y) <= 100000 && double.IsFinite(Rotation) &&
        Math.Abs(Rotation) <= 3600 && ScaleX is >= .01 and <= 20 && ScaleY is >= .01 and <= 20;

    internal TextSegment ResetPosition() => this with { X = 0, Y = 0, Rotation = 0, ScaleX = 1, ScaleY = 1 };
}

public sealed record SegmentLayout(string Text, TextSegment[] Groups)
{
    public static string Normalize(string? text) => (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');

    public static SegmentLayout Read(string? data, string? currentText)
    {
        string text = Normalize(currentText);
        if (string.IsNullOrEmpty(data)) return Cover(text, []);
        var saved = JsonSerializer.Deserialize<SegmentLayout>(data) ?? throw new FormatException("Missing segment layout.");
        saved.Validate();
        saved = saved with { Groups = saved.Groups.Select(g => g.Id == Guid.Empty ? g with { Id = Guid.NewGuid() } : g).ToArray() };
        if (saved.Text == text) return saved;

        // Retain only complete, uniquely identifiable groups. Conflicts fall back to defaults.
        var boundaries = Boundaries(text);
        var candidates = new List<TextSegment>();
        foreach (var group in saved.Groups)
        {
            string value = saved.Text.Substring(group.Start, group.Length);
            int start = -1;
            if (UniqueIndex(saved.Text, value) == group.Start)
                start = UniqueIndex(text, value);
            if (start < 0)
            {
                int lineStart = saved.Text.LastIndexOf('\n', Math.Max(0, group.Start - 1));
                lineStart = group.Start == 0 ? 0 : lineStart + 1;
                int end = saved.Text.IndexOf('\n', group.End);
                if (end < 0) end = saved.Text.Length;
                string line = saved.Text.Substring(lineStart, end - lineStart);
                if (UniqueIndex(saved.Text, line) == lineStart)
                {
                    int newLine = UniqueIndex(text, line);
                    bool fullLine = newLine >= 0 && (newLine == 0 || text[newLine - 1] == '\n') &&
                        (newLine + line.Length == text.Length || text[newLine + line.Length] == '\n');
                    if (fullLine) start = newLine + group.Start - lineStart;
                }
            }
            if (start >= 0 && boundaries.Contains(start) && boundaries.Contains(start + group.Length))
                candidates.Add(group with { Start = start });
        }
        candidates.Sort((a, b) => a.Start.CompareTo(b.Start));
        var retained = new List<TextSegment>();
        int previousEnd = 0;
        for (int i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            if (candidate.Start >= previousEnd && (i + 1 == candidates.Count || candidate.End <= candidates[i + 1].Start))
                retained.Add(candidate);
            previousEnd = Math.Max(previousEnd, candidate.End);
        }
        return Cover(text, retained);
    }

    public string Save()
    {
        Validate();
        return JsonSerializer.Serialize(this);
    }

    public SegmentLayout Split(int index, int offset)
    {
        var group = Groups[index];
        int cut = group.Start + offset;
        if (offset <= 0 || offset >= group.Length || !Boundaries(Text).Contains(cut))
            throw new ArgumentException("文字の境界を指定してください。");
        return this with { Groups = [.. Groups.Take(index), group with { Length = offset },
            group with { Start = cut, Length = group.Length - offset, Id = Guid.NewGuid() }, .. Groups.Skip(index + 1)] };
    }

    public SegmentLayout SplitCharacters(int index)
    {
        var group = Groups[index];
        var offsets = StringInfo.ParseCombiningCharacters(Text.Substring(group.Start, group.Length)).Append(group.Length).ToArray();
        var pieces = offsets.Zip(offsets.Skip(1), (start, end) =>
            group with { Start = group.Start + start, Length = end - start, Id = start == 0 ? group.Id : Guid.NewGuid() });
        return this with { Groups = [.. Groups.Take(index), .. pieces, .. Groups.Skip(index + 1)] };
    }

    public SegmentLayout MergeNext(int index)
    {
        var first = Groups[index];
        if (index + 1 >= Groups.Length || Groups[index + 1].Start != first.End)
            throw new ArgumentException("同じ行の次のグループを結合できます。");
        var next = Groups[index + 1];
        if (next with { Start = first.Start, Length = first.Length, Id = first.Id } != first)
            throw new ArgumentException("結合するグループの位置・変形・色を揃えてください。");
        return this with { Groups = [.. Groups.Take(index), first with { Length = first.Length + next.Length },
            .. Groups.Skip(index + 2)] };
    }

    private void Validate()
    {
        if (Text is null || Text != Normalize(Text) || Groups is null)
            throw new FormatException("Invalid segment layout.");
        var boundaries = Boundaries(Text);
        int cursor = 0;
        var ids = new HashSet<Guid>();
        foreach (var group in Groups)
        {
            while (cursor < Text.Length && Text[cursor] == '\n') cursor++;
            if (group is null || group.Start != cursor || group.Length <= 0 || group.Length > Text.Length - cursor ||
                !boundaries.Contains(cursor) || !boundaries.Contains(group.End) ||
                Text.AsSpan(cursor, group.Length).Contains('\n') || !group.IsValid || (group.Id != Guid.Empty && !ids.Add(group.Id)))
                throw new FormatException("Invalid text segment.");
            cursor = group.End;
        }
        if (Text.AsSpan(cursor).IndexOfAnyExcept('\n') >= 0)
            throw new FormatException("Segment layout does not cover the text.");
    }

    private static SegmentLayout Cover(string text, List<TextSegment> retained)
    {
        var groups = new List<TextSegment>();
        int cursor = 0;
        void Fill(int end)
        {
            while (cursor < end)
            {
                if (text[cursor] == '\n') { cursor++; continue; }
                int newline = text.IndexOf('\n', cursor);
                int stop = newline < 0 ? end : Math.Min(end, newline);
                groups.Add(new(cursor, stop - cursor, Id: Guid.NewGuid()));
                cursor = stop;
            }
        }
        foreach (var segment in retained)
        {
            Fill(segment.Start);
            groups.Add(segment);
            cursor = segment.End;
        }
        Fill(text.Length);
        return new(text, groups.ToArray());
    }

    private static int UniqueIndex(string text, string value)
    {
        int first = text.IndexOf(value, StringComparison.Ordinal);
        return first >= 0 && text.IndexOf(value, first + 1, StringComparison.Ordinal) < 0 ? first : -1;
    }

    private static HashSet<int> Boundaries(string text) =>
        StringInfo.ParseCombiningCharacters(text).Append(text.Length).ToHashSet();
}
