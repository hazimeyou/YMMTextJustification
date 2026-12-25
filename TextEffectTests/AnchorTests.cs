using System.Numerics;
using Vortice.Direct2D1;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Player.Video;
using static GlyphProbe;

internal static class AnchorTests
{
    internal const string Measurements =
        "環境測定\n\n測定日時 10:00\n\n室内情報\n気温：24度\n相対湿度：50%\n照度：500 lx\n二酸化炭素：600 ppm\n\n" +
        "屋外情報\n風向：北東\n風速：2 m/s\n視界：10 km\n気圧：1013 hPa\n\nSensor Status\n稼働中\n\n© Test Data\n";
    internal static TextJustificationEffect Sample()
    {
        var effect = new TextJustificationEffect { Mode = Mode.Anchor, UseExceptions = true, ExceptionNumbers = "3,8,13",
            ExceptionMatch = MatchKind.StartsWith, ExceptionText = "©" };
        effect.Width.SetFirstValue(560);
        effect.MaxSpacing.SetFirstValue(120);
        effect.MarkerPosition.SetFirstValue(30);
        return effect;
    }

    internal static void Run(ID2D1DeviceContext6 dc, EffectDescription description,
        Func<string, bool, float, ID2D1CommandList> input, Func<TextJustificationEffect, string> status, Action<bool, string> check)
    {
        const double tolerance = .01;
        bool Near(double a, double b) => Math.Abs(a - b) <= tolerance;
        var effect = new TextJustificationEffect { Mode = Mode.Anchor };
        effect.Width.SetFirstValue(400);
        effect.MaxSpacing.SetFirstValue(500);
        using var processor = effect.CreateVideoEffect(new TestDevices(dc));
        Glyph[] Render(ID2D1CommandList image)
        {
            processor.SetInput(image);
            processor.Update(description);
            if (!status(effect).StartsWith("適用済み")) throw new Exception(status(effect));
            return Read(processor.Output);
        }

        foreach (var free in new[] { false, true })
        foreach (var size in new[] { 16f, 28f })
        foreach (string marker in new[] { "：", ":", "=", "|", "/", "→", "©", "発", "X", "4", "★", "※" })
        {
            effect.Marker = marker;
            using var image = input($"AB{marker}CD\nABC{marker}D\n{marker}A\nA{marker}\n{marker}\nAB", free, size);
            var original = Read(image);
            foreach (int percent in new[] { 25, 50, 75 })
            {
                effect.MarkerPosition.SetFirstValue(percent);
                var result = Render(image);
                int[] indices = [2, 8, 10, 13, 14];
                double error = indices.Max(i => Math.Abs(result[i].X - percent * 4));
                check(error <= tolerance && result.Select(g => g.Id).SequenceEqual(original.Select(g => g.Id))
                    && result[^2..].SequenceEqual(original[^2..]),
                    $"marker {marker} {percent}% {size}px free={free} maxError={error:F6}px, IDs and missing row preserved");
            }
        }
        effect.Marker = "：";
        effect.MarkerPosition.SetFirstValue(50);
        using (var a = input("あ：い", true, 18))
        using (var b = input("あいう：え", true, 32))
        using (var group = dc.CreateCommandList())
        {
            using var previous = dc.Target;
            dc.Target = group;
            dc.BeginDraw();
            dc.DrawImage(a, new Vector2(0, 0));
            dc.DrawImage(b, new Vector2(0, 60));
            dc.EndDraw().CheckError();
            dc.Target = previous;
            group.Close().CheckError();
            var g = Render(group);
            check(Near(g[1].X, 200) && Near(g[6].X, 200) && Near(g[1].Advance, 18) && Near(g[6].Advance, 32),
                $"mixed size markers at {g[1].X:F6}/{g[6].X:F6}px, advances unchanged");
        }
        using (var image = input("場所：東京", true, 24))
        {
            var natural = Read(image);
            foreach (var left in Enum.GetValues<SideSpacing>())
            foreach (var right in Enum.GetValues<SideSpacing>())
            {
                effect.LeftSpacing = left;
                effect.RightSpacing = right;
                var g = Render(image);
                check(Near(g[0].X, left == SideSpacing.Justify ? 0 : 200 - natural[2].X)
                    && Near(g[1].X + g[1].Advance, 200) && Near(g[2].X, 200)
                    && Near(g[3].X, 200 + g[2].Advance)
                    && Near(g[4].X, right == SideSpacing.Justify ? 400 - g[4].Advance : g[3].X + g[3].Advance),
                    $"independent sides {left}/{right}");
            }
            effect.MaxSpacing.SetFirstValue(4);
            effect.BeforeMarker = 7;
            effect.AfterMarker = 9;
            var spaced = Render(image);
            check(Near(spaced[1].X - spaced[0].X, spaced[0].Advance + 4)
                && Near(spaced[4].X - spaced[3].X, spaced[3].Advance + 4)
                && Near(spaced[1].X + spaced[1].Advance, 193)
                && Near(spaced[3].X, 209 + spaced[2].Advance), "spacing caps and separate margins");
        }
        effect.BeforeMarker = effect.AfterMarker = 0;
        effect.MaxSpacing.SetFirstValue(500);
        effect.KeepPunctuation = true;
        using (var image = input("あ、い：う。え", true, 24))
        {
            var g = Render(image);
            check(Near(g[3].X, 200) && Near(g[0].X, 128) && Near(g[6].X, 272), "punctuation blocks both internal gaps");
        }
        effect.KeepPunctuation = false;
        effect.Width.SetFirstValue(30);
        using (var image = input("場所：東京\n観測地点名：大阪", true, 24))
        {
            var g = Render(image);
            check(Near(g[2].X, 120) && Near(g[10].X, 120) &&
                g.Zip(g.Skip(1)).All(p => p.First.Y != p.Second.Y || p.First.X + p.First.Advance <= p.Second.X + tolerance),
                "30px region clamps once to 120px without compression or overlap");
        }
        effect.Width.SetFirstValue(400);
        using (var image = input("お知らせ", true, 24))
        {
            foreach (var placement in Enum.GetValues<RowPlacement>())
            {
                effect.MissingPlacement = placement;
                var g = Render(image);
                double first = placement switch { RowPlacement.Center => 152, RowPlacement.Right => 304, _ => 0 };
                check(Near(g[0].X, first) && Near(g[^1].X + g[^1].Advance,
                    placement == RowPlacement.Justify ? 400 : first + 96), $"missing marker placement {placement}");
            }
            effect.MissingPlacement = RowPlacement.Preserve;
            foreach (var invalid in new[] { "", "あい", new string('x', 100001) })
            {
                effect.Marker = invalid;
                check(Render(image).SequenceEqual(Read(image)), $"invalid marker length {invalid.Length} preserves natural row");
            }
        }
        effect.Marker = ":";
        using (var image = input("12:30:45", false, 24))
        {
            foreach (var (occurrence, index) in new[] { (1, 2), (0, 5), (2, 5), (3, -1) })
            {
                effect.Occurrence = occurrence;
                var g = Render(image);
                check(index < 0 ? Read(image).SequenceEqual(g) : Near(g[index].X, 200), $"occurrence {occurrence}");
            }
        }
        effect.Occurrence = 1;
        effect.Marker = "：";
        effect.UseExceptions = true;
        effect.ExceptionNumbers = "2,2,4-3,XYZ,99999999999999999999999999";
        effect.ExceptionText = "え：";
        effect.ExceptionMatch = MatchKind.StartsWith;
        effect.JustifyLast = false;
        using (var image = input("\nあ：い\n\nう：え\nえ：お\nか：き\n", true, 24))
        {
            var g = Render(image);
            check(Near(g[1].X, 200) && g[3..].SequenceEqual(Read(image)[3..]), "blank and trailing rows, number OR prefix and last display row");
            effect.TextPlacement = RowPlacement.Center;
            effect.NumberPlacement = RowPlacement.Right;
            g = Render(image);
            check(Near(g[3].X, 328) && Near(g[6].X, 164), "number and text conditions have independent placements");
            effect.ExceptionNumbers = "2-4";
            g = Render(image);
            check(Near(g[1].X, 200) && new[] { 5, 8, 11 }.All(i => Near(g[i].X + g[i].Advance, 400)),
                "exception range overrides last-row switch and marker");
        }
        effect.JustifyLast = true;
        effect.ExceptionNumbers = "";
        effect.TextPlacement = effect.NumberPlacement = RowPlacement.Preserve;
        effect.ExceptionText = "見出し：あ";
        effect.ExceptionMatch = MatchKind.Exact;
        effect.WrapBasis = WrapBasis.FixedWidth;
        effect.WrapWidth.SetFirstValue(73);
        effect.AvoidLineStart = false;
        using (var image = input("あい：うえお\n見出し：あ\nかな：も", true, 24))
        {
            var g = Render(image);
            check(Near(g[2].X, 200) && Near(g[3].X, 0) && g[3].Y > g[2].Y &&
                Near(g[9].X, 0) && g[9].Y > g[8].Y && Near(g[13].X, 200), "marker at wrap end, missing continuation, exception inherited by next segment");
            effect.ExceptionNumbers = "1";
            effect.ExceptionText = "";
            g = Render(image);
            check(Near(g[2].X, 48) && Near(g[9].X, 200) && Near(g[13].X, 200), "marker starts continuation and numbers refer to pre-wrap rows");
        }
        using (var composite = dc.CreateCommandList())
        using (var one = input("あ", false, 24))
        using (var two = input("あいうえお", false, 24))
        {
            using var previous = dc.Target;
            dc.Target = composite;
            dc.BeginDraw();
            dc.DrawImage(one, new Vector2(0, 100));
            dc.DrawImage(one);
            dc.DrawImage(two, new Vector2(0, 50));
            dc.EndDraw().CheckError();
            dc.Target = previous;
            composite.Close().CheckError();
            foreach (var mode in new[] { Mode.Anchor, Mode.LongestLine })
            {
                effect.Mode = mode;
                effect.UseExceptions = false;
                processor.SetInput(composite);
                processor.Update(description);
                check(processor.Output.NativePointer == composite.NativePointer && status(effect).Contains("行の並び順"),
                    $"nonmonotonic baseline with only final row wrapping passes through {mode}");
            }
        }
        effect.WrapBasis = WrapBasis.None;
        using (var branches = dc.CreateCommandList())
        using (var pair = input("あ：い", false, 24))
        {
            using var previous = dc.Target;
            dc.Target = branches;
            dc.BeginDraw();
            dc.DrawImage(pair);
            dc.DrawImage(pair, new Vector2(0, 50));
            dc.DrawImage(pair, new Vector2(200, 0));
            dc.EndDraw().CheckError();
            dc.Target = previous;
            branches.Close().CheckError();
            processor.SetInput(branches);
            foreach (var mode in new[] { Mode.Anchor, Mode.FixedWidth })
            {
                effect.Mode = mode;
                effect.UseExceptions = mode == Mode.FixedWidth;
                effect.ExceptionNumbers = "1,3";
                effect.NumberPlacement = RowPlacement.Center;
                processor.Update(description);
                check(processor.Output.NativePointer == branches.NativePointer && status(effect).Contains("行の並び順"),
                    $"disjoint branches on a repeated baseline without wrapping pass through {mode}");
            }
        }
        effect.NumberPlacement = RowPlacement.Preserve;
        effect.Mode = Mode.FixedWidth;
        effect.UseExceptions = true;
        effect.ExceptionNumbers = "";
        effect.ExceptionText = "見出し";
        effect.ExceptionMatch = MatchKind.Contains;
        foreach (var (step, prefix) in new[] { ("initial", ""), ("insert", "追加\n"), ("delete", "") })
        {
            using var image = input(prefix + "【見出し】\n本文", false, 24);
            var g = Render(image);
            check(Near(g[^3].X, 96) && Near(g[^1].X + g[^1].Advance, 400), $"contains exception survives insert/delete: {step}");
        }

        var sample = Sample();
        using var measurements = input(Measurements, true, 24);
        using var sampleProcessor = sample.CreateVideoEffect(new TestDevices(dc));
        sampleProcessor.SetInput(measurements);
        sampleProcessor.Update(description);
        var initial = Read(measurements);
        var output = Read(sampleProcessor.Output);
        var plain = Measurements.Replace("\n", "");
        check(status(sample).Contains("適用済み") && plain.Length == output.Length &&
            initial.Select(g => (g.Id, g.Y, g.Advance)).SequenceEqual(output.Select(g => (g.Id, g.Y, g.Advance))),
            $"single-item measurements preserves all {output.Length} glyphs, baselines and advances: {status(sample)}");
        int[] separators = Enumerable.Range(0, plain.Length).Where(i => plain[i] == '：').ToArray();
        check(separators.Length == 8 && separators.All(i => Near(output[i].X, 168)),
            "measurements separator X(px) " + string.Join(", ", separators.Select(i => output[i].X.ToString("F6"))));
        check(separators.All(i => Near(output.First(g => g.Y == output[i].Y).X, 0)), "all eight labels start at the same left edge");
        check(separators.All(i => Enumerable.Range(i + 1, output.Length - i - 1).TakeWhile(j => output[j].Y == output[i].Y)
            .All(j => Near(output[j].X - output[i].X, initial[j].X - initial[i].X))) &&
            output.Zip(output.Skip(1)).All(p => p.First.Y != p.Second.Y || p.First.X + p.First.Advance <= p.Second.X + tolerance),
            "natural values, no overlapping advances");
        int copyright = plain.IndexOf('©');
        check(initial[copyright..].SequenceEqual(output[copyright..]), "copyright excluded");
        sample.MissingPlacement = RowPlacement.Justify;
        sample.ExceptionText = "";
        sampleProcessor.Update(description);
        var expanded = Read(sampleProcessor.Output);
        check(Near(expanded[^1].X + expanded[^1].Advance, 560) && Near(expanded[copyright].X, 0), "copyright justified");
        sample.ExceptionText = "©";
        sampleProcessor.Update(description);
        var restored = Read(sampleProcessor.Output);
        check(initial[copyright..].SequenceEqual(restored[copyright..]) &&
            new[] { "室内情報", "屋外情報", "Sensor Status" }.All(t => {
                int i = plain.IndexOf(t, StringComparison.Ordinal);
                return restored[i..(i+t.Length)].SequenceEqual(initial[i..(i+t.Length)]);
            }), "numbered headings and copyright restored together");
    }
}
