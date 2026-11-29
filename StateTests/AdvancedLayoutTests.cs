using System.Reflection;
using System.Text.Json;
using System.Windows.Media;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Plugin.Shape;

static class AdvancedLayoutTests
{
    public static int Run()
    {
        var cases = new (string Name, Action Test)[]
        {
            ("empty, one character, mixed newlines and long text", () =>
            {
                Check(SegmentLayout.Read("", "").Groups.Length == 0);
                Check(SegmentLayout.Read("", "一").Groups.Single().Length == 1);
                var lines = SegmentLayout.Read("", "a\r\n\nb\rc");
                Check(lines.Text == "a\n\nb\nc" && lines.Groups.Select(g => g.Start).SequenceEqual([0, 3, 5]));
                var longText = SegmentLayout.Read("", new string('字', 4096)).SplitCharacters(0);
                Check(SegmentLayout.Read(longText.Save(), longText.Text).Groups.Length == 4096);
            }),
            ("graphemes, arbitrary split and merge", () =>
            {
                var original = SegmentLayout.Read("", "あe\u0301👩‍💻い");
                var split = original.SplitCharacters(0);
                Check(split.Groups.Select(g => split.Text.Substring(g.Start, g.Length)).SequenceEqual(["あ", "e\u0301", "👩‍💻", "い"]));
                Throws<ArgumentException>(() => original.Split(0, 2));
                Check(original.Split(0, 3).MergeNext(0).Groups.SequenceEqual(original.Groups));
                Throws<ArgumentException>(() => SegmentLayout.Read("", "a\nb").MergeNext(0));
            }),
            ("retain unique group after insertion, move and deletion", () =>
            {
                var original = SegmentLayout.Read("", "今日はとてもいい天気です").Split(0, 3).Split(1, 3);
                original.Groups[1] = original.Groups[1] with { X = 23, Y = -8, Rotation = 12, ScaleX = 1.5, ScaleY = .8, Color = 0xffff0000 };
                var rebased = SegmentLayout.Read(original.Save(), "いい天気です\n今日は本当にとても");
                Check(rebased.Groups.Length == 4);
                var moved = rebased.Groups.Single(g => rebased.Text.Substring(g.Start, g.Length) == "とても");
                Check(moved == original.Groups[1] with { Start = moved.Start });
                Check(SegmentLayout.Read(original.Save(), "ひらがな").Groups.Single().X == 0);
                Check(SegmentLayout.Read(original.Save(), "いい天気です").Groups.Single().Color is null);
            }),
            ("ambiguous duplicate stays unstyled when text changes", () =>
            {
                var original = SegmentLayout.Read("", "ああ").SplitCharacters(0);
                original.Groups[0] = original.Groups[0] with { X = 20, Color = 0xffff0000 };
                Check(SegmentLayout.Read(original.Save(), "ああ").Groups[0].X == 20);
                Check(SegmentLayout.Read(original.Save(), "ああい").Groups.All(g => g.X == 0 && g.Color is null));
                var unique = SegmentLayout.Read("", "あ").SplitCharacters(0);
                unique.Groups[0] = unique.Groups[0] with { X = 10 };
                Check(SegmentLayout.Read(unique.Save(), "ああ").Groups.All(g => g.X == 0));
            }),
            ("invalid spans, extreme scale and invalid numbers", () =>
            {
                Throws<JsonException>(() => SegmentLayout.Read("{", "a"));
                Throws<FormatException>(() => new SegmentLayout("ab", [new(0, 1)]).Save());
                Throws<FormatException>(() => new SegmentLayout("ab", [new(0, 2, ScaleY: 21)]).Save());
                Throws<FormatException>(() => new SegmentLayout("ab", [new(0, 2, X: double.NaN)]).Save());
            }),
            ("first line width and no compression", () =>
            {
                Line[] lines = [new("abc", [new("a", 2), new("b", 2), new("c", 2)], BreakKind.Explicit),
                    new("de", [new("d", 1), new("e", 1)], BreakKind.Explicit),
                    new("f", [new("f", 10)], BreakKind.ParagraphEnd)];
                var result = TextJustificationCalculator.Calculate(lines, Mode.FirstLine, null, true, 3);
                Check(result.Target == 6 && result.Lines[1].FinalWidth == 5 && result.Lines[2].FinalWidth == 10);
            }),
            ("SDK JSON and shared state preserve edits and default white", () =>
            {
                var parameter = new TextJustificationShapeParameter { Text = "分割", TextColor = Colors.AliceBlue, Mode = Mode.FirstLine };
                var model = SegmentLayout.Read("", parameter.Text).SplitCharacters(0);
                model.Groups[0] = model.Groups[0] with { X = 12, Y = 20, ScaleX = 2, ScaleY = 3, Rotation = 23, Color = 0xff00ff00 };
                parameter.SegmentData = model.Save();
                var jsonType = typeof(IShapeParameter).Assembly.GetType("YukkuriMovieMaker.Json.Json")!;
                var encode = jsonType.GetMethods().Single(m => m.Name == "GetJsonText" && m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationShapeParameter));
                var decode = jsonType.GetMethods().Single(m => m.Name == "LoadFromText" && m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationShapeParameter));
                var restored = (TextJustificationShapeParameter)decode.Invoke(null, [encode.Invoke(null, [parameter, null])])!;
                foreach (var item in new[] { restored, new TextJustificationShapeParameter(parameter.GetSharedData()) })
                {
                    Check(item.Text == parameter.Text && item.Mode == Mode.FirstLine && item.TextColor == Colors.AliceBlue);
                    Check(SegmentLayout.Read(item.SegmentData, item.Text).Groups.SequenceEqual(model.Groups));
                }
                var legacy = (TextJustificationShapeParameter)decode.Invoke(null, ["{\"Text\":\"old\",\"Mode\":2}"])!;
                Check(legacy.TextColor == Colors.White && legacy.SegmentData == "" && legacy.Mode == Mode.FixedWidth);
            }),
        };
        cases = [.. cases, ("stable IDs and unique line duplicate anchors", () =>
        {
            var model = SegmentLayout.Read("", "ああ\n別の行").SplitCharacters(0);
            model.Groups[0] = model.Groups[0] with { X = 19 };
            var restored = SegmentLayout.Read(model.Save(), "前の行\nああ\n別の行");
            var first = restored.Groups.Single(g => g.Start == 4);
            Check(first.X == 19 && first.Id == model.Groups[0].Id);
            Check(restored.Groups.Select(g => g.Id).Distinct().Count() == restored.Groups.Length);
            var legacy = SegmentLayout.Read("{\"Text\":\"ab\",\"Groups\":[{\"Start\":0,\"Length\":2}]}", "ab");
            Check(legacy.Groups.Single().Id != Guid.Empty);
            Check(SegmentLayout.Read(legacy.Save(), "ab").Groups.Single().Id == legacy.Groups.Single().Id);
        })];
        int failures = 0;
        foreach (var (name, test) in cases)
        {
            try { test(); Console.WriteLine($"PASS R15 {name}"); }
            catch (Exception e) { failures++; Console.WriteLine($"FAIL R15 {name}: {e}"); }
        }
        return failures;
    }

    private static void Check(bool result)
    {
        if (!result) throw new InvalidOperationException("Advanced layout assertion failed.");
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }
}
