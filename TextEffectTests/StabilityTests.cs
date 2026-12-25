using System.Numerics;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Player.Video;

// Exercise the public processor with real DirectWrite runs, including the outline collection pass.
internal static class StabilityTests
{
    internal static int Run(ID2D1DeviceContext6 dc, IDWriteFactory factory, EffectDescription description, string font,
        Func<string, string, float, ID2D1CommandList> input, Func<string, ID2D1CommandList> bordered,
        Func<ID2D1Image, byte[]> pixels, Func<TextJustificationEffect, string> status, Action<bool, string> check)
    {
        int failures = 0;
        void Test(string name, Action body)
        {
            try { body(); check(true, name); }
            catch (Exception ex)
            {
                Console.WriteLine($"FAIL {name}: {ex.GetType().Name} 0x{ex.HResult:X8} {ex.Message}");
                failures++;
            }
        }
        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        ID2D1CommandList Record(Action draw)
        {
            var list = dc.CreateCommandList();
            using var previous = dc.Target;
            var transform = dc.Transform;
            try
            {
                dc.Target = list;
                dc.Transform = Matrix3x2.Identity;
                dc.BeginDraw();
                try { draw(); }
                finally { dc.EndDraw().CheckError(); }
                list.Close().CheckError();
                return list;
            }
            catch { list.Dispose(); throw; }
            finally { dc.Target = previous; dc.Transform = transform; }
        }
        static TextJustificationEffect Wide()
        {
            var e = new TextJustificationEffect { Mode = Mode.FixedWidth };
            e.Width.SetFirstValue(580);
            e.MaxSpacing.SetFirstValue(36);
            return e;
        }

        Test($"REV-022 mixed outline limit and retry ({font})", () => {
            using var label = bordered("説明");
            using var shortText = input("春夏", font, 24);
            using var longText = input(new string('響', 800), font, 24);
            ID2D1CommandList Page(ID2D1Image body) => Record(() => {
                dc.DrawImage(label);
                dc.DrawImage(body, new Vector2(0, 80));
            });
            using var good = Page(shortText);
            using var mixed = Page(longText);
            var e = Wide();
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            foreach (var image in new[] { longText, good, mixed, good, mixed, good })
            {
                p.SetInput(image);
                p.Update(description);
                bool rejected = image == mixed;
                Require(ReferenceEquals(p.Output, image) == rejected &&
                    status(e).StartsWith(rejected ? "未適用：文字輪郭" : "適用済み"), status(e));
            }
        });

        foreach (var (mode, wrapWidth, lastY, reject) in new (Mode, int, float, bool)[] {
            (Mode.LongestLine, 0, 0, true), (Mode.FixedWidth, 0, .005f, true),
            (Mode.FixedWidth, 500, 0, true), (Mode.FixedWidth, 80, 0, true),
            (Mode.FixedWidth, 0, 36, false), (Mode.LongestLine, 0, 144, false) })
        Test($"REV-005 {mode} wrap={wrapWidth} y=0/72/{lastY} reject={reject}", () => {
            using var a = input("春夏", font, 24);
            using var b = input("青空白雲夕日", font, 24);
            using var c = input("秋冬", font, 24);
            using var page = Record(() => {
                dc.DrawImage(a);
                dc.DrawImage(b, new Vector2(0, 72));
                dc.DrawImage(c, new Vector2(120, lastY));
            });
            var e = new TextJustificationEffect { Mode = mode };
            e.Width.SetFirstValue(144);
            if (wrapWidth > 0) { e.WrapBasis = WrapBasis.FixedWidth; e.WrapWidth.SetFirstValue(wrapWidth); }
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            p.SetInput(page);
            p.Update(description);
            Require(ReferenceEquals(p.Output, page) == reject &&
                status(e).StartsWith(reject ? "未適用：行の並び順" : "適用済み"), status(e));
        });

        Test("REV-005 revisiting a non-leading run within baseline tolerance", () => {
            using var a = input("春夏", font, 24);
            using var b = input("青空白雲夕日", font, 24);
            using var page = Record(() => {
                dc.DrawImage(a);
                dc.DrawImage(a, new Vector2(48, .009f));
                dc.DrawImage(b, new Vector2(0, 72));
                dc.DrawImage(a, new Vector2(120, .018f));
            });
            var e = Wide();
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            p.SetInput(page);
            p.Update(description);
            Require(ReferenceEquals(p.Output, page) && status(e).Contains("行の並び順"), status(e));
        });

        // Force separate runs with distinct brushes of identical color. The reference places
        // the entire decoration and foreground using DirectWrite's own trailing spacing.
        ID2D1CommandList Repeated(string text, float size, DecorationKind kind, bool spaced,
            bool stroke = false, bool partial = false)
        {
            using var format = factory.CreateTextFormat("Arial", FontWeight.Normal, FontStyle.Normal, FontStretch.Normal, size);
            using var layout = factory.CreateTextLayout(text, format, 600, 100);
            using var foreground = dc.CreateSolidColorBrush(new Color4(1, 1, 1, 1));
            using var alternate = dc.CreateSolidColorBrush(new Color4(1, 1, 1, 1));
            using var background = dc.CreateSolidColorBrush(new Color4(.98f, .2f, .35f, kind == DecorationKind.ShadowThin ? .4f : 1));
            for (int i = 0; i < text.Length; i++)
                layout.SetDrawingEffect(i % 2 == 0 ? foreground : alternate, new TextRange(i, 1));
            if (spaced)
            {
                using var spacing = layout.QueryInterface<IDWriteTextLayout1>();
                spacing.SetCharacterSpacing(0, 36, 0, new TextRange(0, text.Length - 1));
            }
            using var gf = dc.Factory;
            return Record(() => {
                using var shadow = new DecoratedTextRenderer(dc, gf, foreground, background, kind, true, false);
                if (partial)
                {
                    using var first = factory.CreateTextLayout(text[..1], format, 600, 100);
                    first.Draw(IntPtr.Zero, shadow, 20, 12);
                }
                else layout.Draw(IntPtr.Zero, shadow, 20, 12);
                using var front = new DecoratedTextRenderer(dc, gf, foreground, background, DecorationKind.Round, stroke, true);
                layout.Draw(IntPtr.Zero, front, 20, 12);
            });
        }
        foreach (var (text, size, kind, stroke) in new[] {
            ("iiii", 24, DecorationKind.Shadow, false), ("iiii", 40, DecorationKind.Shadow, false),
            ("iiii", 24, DecorationKind.ShadowThin, false), ("||||", 20, DecorationKind.Shadow, false),
            ("iiii", 24, DecorationKind.Round, false), ("iiii", 24, DecorationKind.Shadow, true) })
        Test($"REV-010 Arial {text} {size}px {kind} extraStroke={stroke}", () => {
            using var raw = Repeated(text, size, kind, false, stroke);
            Require(GlyphProbe.Read(raw, out int runs).Length == text.Length && runs == text.Length,
                $"Expected one run per letter, got {runs}");
            using var expected = Repeated(text, size, kind, true, stroke);
            var e = Wide();
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            p.SetInput(raw);
            p.Update(description);
            var actual = pixels(p.Output);
            var reference = pixels(expected);
            long signal = 0, difference = 0;
            for (int i = 0; i < actual.Length; i++)
            {
                signal += reference[i];
                difference += Math.Abs(actual[i] - reference[i]);
            }
            Require(status(e).StartsWith("適用済み") && signal > 0 && difference == 0,
                $"{status(e)} relative pixel difference={(double)difference / signal:G7}");
        });
        Test("REV-010 partial shadow with two nearby candidates preserves entire input", () => {
            using var raw = Repeated("ii", 24, DecorationKind.Shadow, false, partial: true);
            Require(GlyphProbe.Read(raw, out int runs).Length == 2 && runs == 2, $"Expected two runs, got {runs}");
            var e = Wide();
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            p.SetInput(raw);
            p.Update(description);
            Require(ReferenceEquals(raw, p.Output) && status(e).Contains("曖昧"), status(e));
        });

        Test("REV-010 unrelated unstyled glyph on another line does not invalidate a full layer", () => {
            using var raw = Repeated("iiii", 40, DecorationKind.Round, false);
            using var reference = Repeated("iiii", 40, DecorationKind.Round, true);
            using var plain = input("i", "Arial", 40);
            ID2D1CommandList Page(ID2D1Image title) => Record(() => {
                dc.DrawImage(title);
                dc.DrawImage(plain, new Vector2(20, 80));
            });
            using var page = Page(raw);
            using var expected = Page(reference);
            var e = Wide();
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            p.SetInput(page);
            p.Update(description);
            Require(status(e).StartsWith("適用済み") && pixels(p.Output).SequenceEqual(pixels(expected)), status(e));
        });

        // Two identical paths. An inner shear on just the second path must not
        // inherit the first one's valid transform. Neither order nor distance
        // alone identifies the owner of a narrow letter's shadow.
        foreach (string variant in new[] { "reverse", "shear", "duplicate", "unequal" })
        Test($"REV-010 repeated outline layer {variant}", () => {
            using var fonts = factory.GetSystemFontCollection(false);
            Require(fonts.FindFamilyName("Arial", out int index), "Arial");
            using var family = fonts.GetFontFamily(index);
            using var regular = family.GetFirstMatchingFont(FontWeight.Normal, FontStretch.Normal, FontStyle.Normal);
            using var face = regular.CreateFontFace();
            using var brush = dc.CreateSolidColorBrush(new Color4(1, 1, 1, 1));
            using var shadow = dc.CreateSolidColorBrush(new Color4(1, 0, 0, 1));
            using var gf = dc.Factory;
            using var path = gf.CreatePathGeometry();
            var run = new GlyphRun { FontFace = face, FontEmSize = 24, Indices = face.GetGlyphIndices([(int)'i']),
                Advances = [5], Offsets = new GlyphOffset[1] };
            using (var sink = path.Open())
            {
                face.GetGlyphRunOutline(24, run.Indices, run.Advances, run.Offsets, false, false, sink);
                sink.Close();
            }
            ID2D1CommandList Pair(int spacing) => Record(() => {
                dc.Transform = Matrix3x2.CreateScale(1.5f);
                foreach (int i in new[] { 1, 0 })
                {
                    var position = Matrix3x2.CreateTranslation(24 + i * spacing, 44);
                    if (i == 0 && variant == "shear") position.M12 = .1f;
                    if (i == 0 && variant == "duplicate") position.M31 += spacing;
                    if (i == 0 && variant == "unequal") position.M31 -= 1;
                    using var geometry = gf.CreateTransformedGeometry(path, position);
                    dc.FillGeometry(geometry, shadow);
                }
                dc.DrawGlyphRun(new(20, 40), run, brush);
                dc.DrawGlyphRun(new(20 + spacing, 40), run, brush);
            });
            using var raw = Pair(5);
            var e = Wide();
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            p.SetInput(raw);
            p.Update(description);
            if (variant == "reverse")
            {
                using var expected = Pair(5 + 24); // 36 px in the scaled output.
                Require(status(e).StartsWith("適用済み") && pixels(p.Output).SequenceEqual(pixels(expected)), status(e));
            }
            else Require(ReferenceEquals(raw, p.Output) && status(e).StartsWith("未適用"), status(e));
        });

        foreach (bool keep in new[] { true, false })
        Test($"REV-001 ideographic full stop + VS1, keep={keep}", () => {
            using var raw = input("A。\uFE00B", "Yu Gothic", 32);
            var e = Wide();
            e.KeepPunctuation = keep;
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            p.SetInput(raw);
            p.Update(description);
            var before = GlyphProbe.Read(raw);
            var after = GlyphProbe.Read(p.Output);
            double shift = after[^1].X - before[^1].X;
            Require(status(e).StartsWith("適用済み") && before.Select(g => g.Id).SequenceEqual(after.Select(g => g.Id)) &&
                Math.Abs(shift - (keep ? 0 : 72)) < .01, $"{status(e)} shift={shift}");
        });

        foreach (string word in new[] { "Ae\u0301B", "AéB" })
        Test($"REV-003 keep word, UTF16 length={word.Length}", () => {
            using var raw = input("春" + word, "Yu Gothic", 32);
            var before = GlyphProbe.Read(raw);
            var e = new TextJustificationEffect { Mode = Mode.Normal, WrapBasis = WrapBasis.FixedWidth, KeepWords = true };
            e.WrapWidth.SetFirstValue(before[^1].X + .5);
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            p.SetInput(raw);
            p.Update(description);
            var after = GlyphProbe.Read(p.Output);
            Require(before.Select(g => g.Id).SequenceEqual(after.Select(g => g.Id)) && after[1].Y > after[0].Y &&
                after.Skip(1).All(g => Math.Abs(g.Y - after[1].Y) < .01), string.Join(",", after.Select(g => g.Y)));
        });

        Test("REV-004 10000 glyphs, five runs, 250000 px", () => {
            using var fonts = factory.GetSystemFontCollection(false);
            Require(fonts.FindFamilyName(font, out int index), font);
            using var family = fonts.GetFontFamily(index);
            using var regular = family.GetFirstMatchingFont(FontWeight.Normal, FontStretch.Normal, FontStyle.Normal);
            using var face = regular.CreateFontFace();
            using var brush = dc.CreateSolidColorBrush(new Color4(1, 1, 1, 1));
            void Emit(char c, int count, int x, int y, int advance)
            {
                // This run borrows the enclosing face.
                var run = new GlyphRun { FontFace = face, FontEmSize = 24,
                    Indices = face.GetGlyphIndices(Enumerable.Repeat((int)c, count).ToArray()),
                    Advances = Enumerable.Repeat((float)advance, count).ToArray(), Offsets = new GlyphOffset[count] };
                dc.DrawGlyphRun(new(x, y), run, brush, Vortice.DCommon.MeasuringMode.Natural);
            }
            using var raw = Record(() => {
                Emit('Ｍ', 10000, 0, 30, 25);
                for (int i = 0; i < 5; i++) Emit('i', 2000, i * 16000, 70, 8);
            });
            var e = new TextJustificationEffect();
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            p.SetInput(raw);
            p.Update(description);
            var output = GlyphProbe.Read(p.Output);
            double End(int n) => (double)output[n - 1].X + output[n - 1].Advance;
            Require(output.Length == 20000 && Math.Abs(End(20000) - 250000) <= .02, $"{status(e)} end={End(output.Length):F6}");
            for (int i = 12000; i < 20000; i += 2000)
                Require(Math.Abs(output[i].X - End(i)) <= .02, $"gap at {i}: {output[i].X - End(i)}");
        });

        foreach (string property in new[] { "Mode", "WrapBasis" })
        Test($"REV-020 SDK {property}=999 retains previous output and permits recovery", () => {
            var type = typeof(TextJustificationEffect);
            var api = type.BaseType!.Assembly.GetType("YukkuriMovieMaker.Json.Json")!;
            var decode = api.GetMethods().Single(m => m.Name == "LoadFromText" && m.IsGenericMethodDefinition).MakeGenericMethod(type);
            var e = (TextJustificationEffect)decode.Invoke(null, ["{\"" + property + "\":999}"])!;
            var mode = e.Mode;
            var wrap = e.WrapBasis;
            Require((property == "Mode" ? (int)mode : (int)wrap) == 999, "SDK changed the unknown enum");
            e.Mode = Mode.LongestLine;
            e.WrapBasis = WrapBasis.None;
            using var raw = input("春夏", font, 24);
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            p.SetInput(raw);
            p.Update(description);
            var previous = p.Output;
            e.Mode = mode;
            e.WrapBasis = wrap;
            try { p.Update(description); throw new InvalidOperationException("invalid setting accepted"); }
            catch (ArgumentException) { }
            Require(status(e) == "入力値エラー" && ReferenceEquals(previous, p.Output) &&
                e.Mode == mode && e.WrapBasis == wrap, status(e));
            e.Mode = Mode.LongestLine;
            e.WrapBasis = WrapBasis.None;
            p.Update(description);
            Require(!ReferenceEquals(previous, p.Output) && status(e).StartsWith("適用済み"), status(e));
        });
        return failures;
    }
}
