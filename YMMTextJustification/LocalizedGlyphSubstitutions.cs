using System.Buffers.Binary;
using Vortice.DirectWrite;

namespace YMMTextJustification;

internal static class LocalizedGlyphSubstitutions
{
    // DirectWrite's cmap lookup returns nominal glyphs. OpenType locl can replace one
    // glyph with a regional form, e.g. the ASCII digits in some Noto Sans JP faces.
    internal static (ushort Source, ushort Substitute)[] Read(IDWriteFontFace face)
    {
        const int gsubTag = 0x42555347; // DWRITE_MAKE_OPENTYPE_TAG('G', 'S', 'U', 'B')
        if (!face.TryGetFontTable(gsubTag, out var table, out var context))
            return [];
        try
        {
            return ReadTable(table, face.GlyphCount);
        }
        catch (ArgumentOutOfRangeException)
        {
            // An incomplete table supplies no reliable substitutions.
            return [];
        }
        finally
        {
            face.ReleaseFontTable(context);
        }
    }

    private static (ushort Source, ushort Substitute)[] ReadTable(ReadOnlySpan<byte> table, int glyphCount)
    {
        if (ReadUInt16(table, 0) != 1)
            return [];

        // https://learn.microsoft.com/en-us/typography/opentype/spec/gsub
        var features = table[ReadUInt16(table, 6)..];
        var lookups = table[ReadUInt16(table, 8)..];
        int lookupCount = ReadUInt16(lookups, 0);
        var visited = new HashSet<int>();
        var pairs = new HashSet<(ushort, ushort)>();

        int featureCount = ReadUInt16(features, 0);
        for (int i = 0; i < featureCount; i++)
        {
            int record = 2 + i * 6;
            if (!features.Slice(record, 4).SequenceEqual("locl"u8))
                continue;

            var feature = features[ReadUInt16(features, record + 4)..];
            int count = ReadUInt16(feature, 2);
            for (int j = 0; j < count; j++)
            {
                int index = ReadUInt16(feature, 4 + j * 2);
                if (index < lookupCount && visited.Add(index))
                    ReadLookup(lookups[ReadUInt16(lookups, 2 + index * 2)..], glyphCount, pairs);
            }
        }
        return pairs.ToArray();
    }

    private static void ReadLookup(ReadOnlySpan<byte> lookup, int glyphCount, HashSet<(ushort, ushort)> pairs)
    {
        const int single = 1, extension = 7;
        int type = ReadUInt16(lookup, 0);
        if (type is not (single or extension))
            return;

        int count = ReadUInt16(lookup, 4);
        for (int i = 0; i < count; i++)
        {
            var subtable = lookup[ReadUInt16(lookup, 6 + i * 2)..];
            if (type == extension)
            {
                if (ReadUInt16(subtable, 0) != 1 || ReadUInt16(subtable, 2) != single)
                    continue;
                uint offset = BinaryPrimitives.ReadUInt32BigEndian(subtable.Slice(4, 4));
                if (offset >= subtable.Length)
                    continue;
                subtable = subtable[(int)offset..];
            }
            ReadSingleSubstitution(subtable, glyphCount, pairs);
        }
    }

    private static void ReadSingleSubstitution(ReadOnlySpan<byte> subtable, int glyphCount, HashSet<(ushort, ushort)> pairs)
    {
        int format = ReadUInt16(subtable, 0);
        if (format is not (1 or 2))
            return;

        int deltaOrCount = ReadUInt16(subtable, 4);
        var coverage = subtable[ReadUInt16(subtable, 2)..];
        int coverageFormat = ReadUInt16(coverage, 0);
        int count = ReadUInt16(coverage, 2);
        if (coverageFormat == 1)
        {
            for (int i = 0; i < count; i++)
                AddPair(subtable, glyphCount, pairs, format, deltaOrCount, ReadUInt16(coverage, 4 + i * 2), i);
        }
        else if (coverageFormat == 2)
        {
            int previousLast = -1;
            for (int i = 0; i < count; i++)
            {
                int record = 4 + i * 6;
                int first = ReadUInt16(coverage, record);
                int last = ReadUInt16(coverage, record + 2);
                if (first <= previousLast || last < first)
                    return;
                previousLast = last;
                int index = ReadUInt16(coverage, record + 4);
                for (int glyph = first; glyph <= last && glyph < glyphCount; glyph++)
                    AddPair(subtable, glyphCount, pairs, format, deltaOrCount, glyph, index++);
            }
        }
    }

    private static void AddPair(ReadOnlySpan<byte> subtable, int glyphCount, HashSet<(ushort, ushort)> pairs,
        int format, int deltaOrCount, int glyph, int index)
    {
        if (glyph == 0 || glyph >= glyphCount || (format == 2 && index >= deltaOrCount))
            return;
        int substitute = format == 1 ? (glyph + deltaOrCount) & 0xffff : ReadUInt16(subtable, 6 + index * 2);
        if (substitute > 0 && substitute < glyphCount)
            pairs.Add(((ushort)glyph, (ushort)substitute));
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> bytes, int offset) =>
        BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(offset, 2));
}
