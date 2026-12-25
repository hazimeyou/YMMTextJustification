using System.Numerics;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Player.Video;

internal static class SymbolTests
{
    internal static void Run(ID2D1DeviceContext6 dc, IDWriteFactory factory, EffectDescription description,
        Func<string, string, bool, ID2D1CommandList> input, Func<string, string, ID2D1CommandList> outlined,
        Func<ID2D1Image, byte[]> pixels, Func<TextJustificationEffect, string> status, Action<bool, string> check,
        Action<string, int> skip)
    {
        var effect = new TextJustificationEffect { Mode = Mode.FixedWidth };
        effect.Width.SetFirstValue(535);
        effect.MaxSpacing.SetFirstValue(500);
        using var processor = effect.CreateVideoEffect(new TestDevices(dc));
        using (var original = input("AB\nA©B", "Arial", true))
        {
            processor.SetInput(original);
            processor.Update(description);
            check(!effect.IncludeSymbols && processor.Output.NativePointer == original.NativePointer &&
                status(effect).Contains("文字情報のない未対応字形"), "v0.2.0 passes the entire metadata-free item through by default");
        }

        effect.IncludeSymbols = true;
        using var fonts = factory.GetSystemFontCollection(false);
        string[] samples = [
            "AB\nA©B", "© 2026 テスト", "Copyright © 2026", "© ® ™", "A©B", "天気：くもり",
            "観測所：station@example.org", "YMM4 v4.58.0.0 Lite", "12:30:45", "A：B：C",
            "日本語→English", "± × ÷ ≠", "Sensor Status", "： : ； ;", "→ ← ↑ ↓", "【】（）「」" ];
        foreach (string font in new[] { "Arial", "Times New Roman", "Meiryo", "Yu Gothic", "Noto Sans JP", "Noto Serif JP" })
        {
            if (!fonts.FindFamilyName(font, out _))
            {
                skip($"symbols {font}", samples.Length + 1);
                continue;
            }
            foreach (string sample in samples)
            {
                using var original = input(sample, font, true);
                using var reference = input(sample, font, false);
                processor.SetInput(original);
                processor.Update(description);
                string mapped = status(effect);
                byte[] actual = pixels(processor.Output);
                processor.SetInput(reference);
                processor.Update(description);
                check(mapped.Contains("字形ベース") && status(effect) == "適用済み" &&
                    !pixels(original).SequenceEqual(actual) && pixels(processor.Output).SequenceEqual(actual),
                    $"{font} metadata-free symbols match DirectWrite clusters: {sample.Replace('\n', '/')}, {mapped}");
            }

            using var decorated = outlined("A©B", font);
            processor.SetInput(decorated);
            effect.MaxSpacing.SetFirstValue(0);
            processor.Update(description);
            bool unchanged = status(effect).Contains("字形ベース") && pixels(decorated).SequenceEqual(pixels(processor.Output));
            effect.MaxSpacing.SetFirstValue(500);
            processor.Update(description);
            check(unchanged && status(effect).Contains("字形ベース") &&
                !pixels(decorated).SequenceEqual(pixels(processor.Output)), $"{font} outlined © preserves original and reflows");
        }

        using var format = factory.CreateTextFormat("Arial", FontWeight.Normal, FontStyle.Normal, FontStretch.Normal, 24);
        using (var layout = factory.CreateTextLayout("日本語→English", format, 1000, 500))
        using (var probe = new FaceProbe())
        {
            layout.Draw(IntPtr.Zero, probe, 0, 0);
            check(probe.Faces.Count > 1 && !probe.Missing, $"Arial 日本語→English uses {probe.Faces.Count} actual font faces without missing glyphs");
        }

        // Independently make room on the two outer letters. The entire middle text element
        // must move by 20px as a unit, regardless of its UTF-16 length or glyph count.
        effect.MaxSpacing.SetFirstValue(20);
        foreach (string sample in new[] { "Ae\u0301B", "A😀B", "A𠮷B", "A👩‍💻B" })
        {
            using var original = input(sample, "Arial", true);
            processor.SetInput(original);
            processor.Update(description);
            check(processor.Output.NativePointer == original.NativePointer && status(effect).Contains("未適用"),
                $"metadata-free unknown clusters pass through with symbols enabled: {sample}");

            using var metadata = input(sample, "Arial", false);
            processor.SetInput(metadata);
            processor.Update(description);
            using var layout = factory.CreateTextLayout(sample, format, 1000, 500);
            using var spacing = layout.QueryInterface<IDWriteTextLayout1>();
            spacing.SetCharacterSpacing(0, 20, 0, new TextRange(0, 1));
            spacing.SetCharacterSpacing(20, 0, 0, new TextRange(sample.Length - 1, 1));
            using var reference = dc.CreateCommandList();
            using var brush = dc.CreateSolidColorBrush(new Color4(1, 1, 1, 1));
            using var previous = dc.Target;
            try
            {
                dc.Target = reference;
                dc.BeginDraw();
                dc.DrawTextLayout(Vector2.Zero, layout, brush);
                dc.EndDraw().CheckError();
                reference.Close().CheckError();
            }
            finally { dc.Target = previous; }
            check(status(effect) == "適用済み" && pixels(reference).SequenceEqual(pixels(processor.Output)),
                $"metadata keeps inner grapheme together: {sample}");
        }
    }

    private sealed class FaceProbe : TextRendererBase
    {
        internal HashSet<IntPtr> Faces { get; } = [];
        internal bool Missing { get; private set; }

        public override void DrawGlyphRun(IntPtr clientContext, float x, float y, Vortice.DCommon.MeasuringMode mode,
            GlyphRun glyphs, GlyphRunDescription description, SharpGen.Runtime.IUnknown effect)
        {
            try
            {
                if (glyphs.Indices is not { Length: > 0 }) return;
                Faces.Add(glyphs.FontFace!.NativePointer);
                Missing |= glyphs.Indices.Contains((ushort)0);
            }
            finally { glyphs.Dispose(); }
        }
    }
}
