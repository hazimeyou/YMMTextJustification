using YMMTextJustification.Layout;

namespace YMMTextJustification;

internal static class SpacingPolicy
{
    internal static Line Apply(Line line, bool keepPunctuation)
    {
        if (!keepPunctuation) return line;
        var clusters = line.Clusters.ToArray();
        for (int i = 0; i + 1 < clusters.Length; i++)
            if (IsPunctuation(clusters[i].Text[^1]) || IsPunctuation(clusters[i + 1].Text[0]))
                clusters[i] = clusters[i] with { EligibleAfter = false };
        return line with { Clusters = clusters };
    }

    // Explicit scope: sentence punctuation, including ASCII forms. Brackets and ordinary spaces keep their original policy.
    private static bool IsPunctuation(char value) => "、。，．！？!?：:；;".Contains(value);
}
