using System.IO;
using JustificationShape;

static class AcceptanceFixtureTests
{
    public static int Run()
    {
        string folder = Path.Combine("tests", "fixtures", "r19");
        foreach (string file in Directory.GetFiles(folder, "*.txt"))
        {
            string text = File.ReadAllText(file);
            var layout = SegmentLayout.Read("", text);
            var restored = SegmentLayout.Read(layout.Save(), text);
            if (restored.Text != SegmentLayout.Normalize(text) || !restored.Groups.SequenceEqual(layout.Groups))
                throw new Exception("Acceptance input lost text or groups: " + Path.GetFileName(file));
        }
        string unicode = File.ReadAllText(Path.Combine(folder, "unicode.txt"));
        var split = SegmentLayout.Read("", unicode).SplitCharacters(0);
        string[] elements = split.Groups.Select(g => split.Text.Substring(g.Start, g.Length)).ToArray();
        if (!elements.Contains("e\u0301") || !elements.Contains("👩‍💻"))
            throw new Exception("Acceptance Unicode fixture split a grapheme.");
        string original = File.ReadAllText(Path.Combine(folder, "short.txt"));
        var groups = SegmentLayout.Read("", original).Split(0, 3).Split(1, 3);
        groups.Groups[1] = groups.Groups[1] with { X = 20, Y = -10, Rotation = 30,
            ScaleX = 1.5, ScaleY = .75, Color = 0xffff0000 };
        string changed = File.ReadAllText(Path.Combine(folder, "retention.txt"));
        var retained = SegmentLayout.Read(groups.Save(), changed);
        var target = retained.Groups.Single(g => retained.Text.Substring(g.Start, g.Length) == "とても");
        if (target != groups.Groups[1] with { Start = target.Start })
            throw new Exception("Acceptance retention fixture lost manual settings.");
        Console.WriteLine("PASS R19 synthetic input roundtrips, Unicode groups and text-edit retention; host NOT_RUN");
        return 0;
    }
}
