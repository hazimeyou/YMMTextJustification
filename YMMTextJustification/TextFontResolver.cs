using System.Collections.Concurrent;
using Vortice.DirectWrite;

namespace YMMTextJustification;

// UI font names can identify an individual face (Arial Bold), not a DirectWrite family (Arial).
// Cache only successful alias resolutions and managed values, never COM wrappers or missing names.
internal static class TextFontResolver
{
    private readonly record struct Selection(string Family, FontWeight Weight, FontStyle Style, FontStretch Stretch);
    private static readonly ConcurrentDictionary<string, Selection> Aliases = new(StringComparer.OrdinalIgnoreCase);

    internal static IDWriteTextFormat CreateTextFormat(IDWriteFactory factory, string name, float size)
    {
        name = name.Trim();
        using var collection = factory.GetSystemFontCollection(false);
        var selected = new Selection(name, FontWeight.Normal, FontStyle.Normal, FontStretch.Normal);
        if (!collection.FindFamilyName(name, out _))
        {
            if (Aliases.TryGetValue(name, out var cached)) selected = cached;
            else if (FindFace(collection, name) is { } face)
            {
                selected = face;
                Aliases.TryAdd(name, face);
            }
        }
        return factory.CreateTextFormat(selected.Family, collection, selected.Weight, selected.Style,
            selected.Stretch, size, "");
    }

    private static Selection? FindFace(IDWriteFontCollection collection, string name)
    {
        Selection? win32Match = null;
        int bestScore = int.MaxValue;
        for (int i = 0; i < collection.FontFamilyCount; i++)
        {
            using var family = collection.GetFontFamily(i);
            using var familyNames = family.FamilyNames;
            for (int j = 0; j < family.FontCount; j++)
            {
                using var font = family.GetFont(j);
                // Simulated oblique faces can repeat the physical font's full name.
                if (font.Simulations != FontSimulations.None) continue;
                var selection = new Selection(familyNames.GetString(0), font.Weight, font.Style, font.Stretch);
                if (Matches(font, InformationalStringId.FullName, name)) return selection;
                if (!Matches(font, InformationalStringId.Win32FamilyNames, name)) continue;
                int score = Math.Abs((int)font.Weight - (int)FontWeight.Normal) +
                    1000 * Math.Abs((int)font.Stretch - (int)FontStretch.Normal) +
                    (font.Style == FontStyle.Normal ? 0 : 10000);
                if (score < bestScore) { bestScore = score; win32Match = selection; }
            }
        }
        return win32Match;
    }

    private static bool Matches(IDWriteFont font, InformationalStringId kind, string name)
    {
        font.GetInformationalStrings(kind, out var strings, out var exists);
        using (strings)
        {
            if (!exists || strings is null) return false;
            for (int i = 0; i < strings.Count; i++)
                if (string.Equals(strings.GetString(i), name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
