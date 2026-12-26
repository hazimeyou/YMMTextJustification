using System.Globalization;
using Vortice.DirectWrite;

namespace YMMTextJustification;

// YMM4's foreground renderer can omit GlyphRunDescription. Recover spacing classes for simple
// Japanese/ASCII glyphs, common symbols and standard Latin ligatures. A ligature stays one spacing cluster.
internal sealed class GlyphCharacterMap
{
    private static readonly int[] CodePoints = Enumerable.Range(0x20, 0x7f - 0x20)
        .Concat(Enumerable.Range(0x3000, 0x3100 - 0x3000))
        .Concat(Enumerable.Range(0x3400, 0xa000 - 0x3400))
        // ff, fi, fl, ffi, ffl and st presentation forms. Do not split a shaped ligature into letters.
        .Concat(Enumerable.Range(0xfb00, 7))
        .Concat(Enumerable.Range(0xff01, 0xffef - 0xff01))
        .Where(c => CharUnicodeInfo.GetUnicodeCategory((char)c) is not
            (UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark or UnicodeCategory.OtherNotAssigned))
        .ToArray();
    // Keep the v0.2.0 mapping intact unless opted in. Only add standalone BMP symbols,
    // not entire blocks containing composed letters, modifiers or controls.
    private static readonly int[] SymbolCodePoints = "©®™←↑→↓±×÷≠".Select(c => (int)c).Concat(CodePoints).ToArray();
    // Allocate only populated pages of the 16-bit glyph space. U+0000 is neither a
    // candidate nor an eligible marker, so zero denotes an unmapped or ambiguous glyph.
    private readonly char[]?[] pages = new char[256][];
    private char Lookup(ushort glyph) => pages[glyph >> 8]?[glyph & 255] ?? '\0';

    internal GlyphCharacterMap(IDWriteFontFace face, bool includeSymbols, string? marker)
    {
        var codePoints = includeSymbols ? SymbolCodePoints : CodePoints;
        var glyphs = face.GetGlyphIndices(codePoints);
        var ambiguous = new HashSet<ushort>();
        for (int i = 0; i < glyphs.Length; i++)
        {
            ushort glyph = glyphs[i];
            Add(glyph, (char)codePoints[i]);
        }
        // Let the chosen marker extend the reverse map without accepting arbitrary shaping components.
        if (marker is { Length: 1 } && char.GetUnicodeCategory(marker[0]) is
            UnicodeCategory.OtherSymbol or UnicodeCategory.MathSymbol or UnicodeCategory.CurrencySymbol or
            UnicodeCategory.OtherPunctuation or UnicodeCategory.DashPunctuation or UnicodeCategory.OpenPunctuation or
            UnicodeCategory.ClosePunctuation)
        {
            Add(face.GetGlyphIndices([marker[0]])[0], marker[0]);
        }
        var substitutions = LocalizedGlyphSubstitutions.Read(face);
        var nominal = substitutions.Select(pair => pair.Source).Distinct()
            .Where(source => Lookup(source) != '\0').ToDictionary(source => source, Lookup);
        foreach (var (source, substitute) in substitutions)
        {
            // Always resolve the source through the nominal map. A localized form isn't evidence
            // for a chain of substitutions from different language systems.
            if (nominal.TryGetValue(source, out char value))
                Add(substitute, value);
        }

        void Add(ushort glyph, char value)
        {
            if (glyph == 0 || ambiguous.Contains(glyph)) return;
            var page = pages[glyph >> 8] ??= new char[256];
            ref char previous = ref page[glyph & 255];
            if (previous == '\0') previous = value;
            else if (SpacingClass(previous) != SpacingClass(value))
            {
                previous = '\0';
                ambiguous.Add(glyph);
            }
        }
    }

    private static int SpacingClass(char c) => char.IsWhiteSpace(c) ? 2 : "、。，．！？!?：:；;".Contains(c) ? 1 : 0;

    internal string? Read(GlyphRun run)
    {
        if (run.Indices is null || run.Advances is null || run.Indices.Length > ushort.MaxValue || run.Indices.Length != run.Advances.Length) return null;
        var text = new char[run.Indices.Length];
        for (int i = 0; i < text.Length; i++)
        {
            // A zero-advance or displaced glyph could be a combining component. Do not invent its cluster boundary.
            text[i] = Lookup(run.Indices[i]);
            if (run.Advances[i] <= 0 || text[i] == '\0') return null;
            if (run.Offsets is { } offsets && (i >= offsets.Length || offsets[i].AdvanceOffset != 0 || offsets[i].AscenderOffset != 0)) return null;
        }
        return new string(text);
    }
}
