using YukkuriMovieMaker.Plugin;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using YMMTextJustification;
using YMMTextJustification.Layout;
using Vortice.Direct2D1;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DirectWrite;
using Vortice.DXGI;
using Vortice.Mathematics;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;
using static Vortice.Direct3D11.D3D11;
using static Vortice.Direct2D1.D2D1;
using static Vortice.DirectWrite.DWrite;
var dir = Environment.GetEnvironmentVariable("YMM4_DIR") ?? throw new Exception("YMM4_DIR required");
AssemblyLoadContext.Default.Resolving += (_, name) => File.Exists(Path.Combine(dir, name.Name + ".dll")) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dir, name.Name + ".dll")) : null;
Run(args.FirstOrDefault());
[MethodImpl(MethodImplOptions.NoInlining)]
static void Run(string? evidenceDirectory)
{
    D3D11CreateDevice(IntPtr.Zero, DriverType.Warp, DeviceCreationFlags.BgraSupport, new[] { Vortice.Direct3D.FeatureLevel.Level_11_0 }, out ID3D11Device? d3d).CheckError();
    using (d3d!) using (var dxgi = d3d!.QueryInterface<IDXGIDevice>()) using (var device = D2D1CreateDevice(dxgi, null)) using (var basic = device.CreateDeviceContext()) using (var dc = basic.QueryInterface<ID2D1DeviceContext6>())
    using (var factory = DWriteCreateFactory<IDWriteFactory>())
    {
        var timeline = new TimelineSourceDescription(new System.Drawing.Size(640, 480), new YukkuriMovieMaker.Player.Video.FrameTime(0, 30), new YukkuriMovieMaker.Player.Video.FrameTime(120, 30), 30, default, Guid.Empty, Array.Empty<ISceneInfo>());
        var time = new TimelineItemSourceDescription(timeline, 0, 120, 0);
        var description = new EffectDescription(time, new DrawDescription(Vector3.Zero, Vector2.Zero, Vector2.One, Vector3.Zero, Matrix4x4.Identity, Vortice.Direct2D1.InterpolationMode.Linear, 1, false, []), 0, 1, 0, 1);
        string Status(TextJustificationEffect effect) => (string)typeof(TextJustificationEffect).GetField("Status", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(effect)!;
        byte[] Raster(ID2D1Image image, int h)
        {
            const int w = 640;
            using var target = dc.CreateBitmap(new SizeI(w, h), IntPtr.Zero, 0, new BitmapProperties1(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied), 96, 96, BitmapOptions.Target));
            using var previous = dc.Target; var transform = dc.Transform;
            try { dc.Target = target; dc.Transform = Matrix3x2.Identity; dc.BeginDraw(); dc.Clear(null); dc.DrawImage(image); dc.EndDraw().CheckError(); }
            finally { dc.Target = previous; dc.Transform = transform; }
            using var cpu = dc.CreateBitmap(new SizeI(w, h), IntPtr.Zero, 0, new BitmapProperties1(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied), 96, 96, BitmapOptions.CpuRead | BitmapOptions.CannotDraw));
            cpu.CopyFromBitmap(target).CheckError(); var data = cpu.Map(MapOptions.Read);
            try { var pixels = new byte[w * h * 4]; for (int y = 0; y < h; y++) System.Runtime.InteropServices.Marshal.Copy(data.Bits + y * (int)data.Pitch, pixels, y * w * 4, w * 4); return pixels; }
            finally { cpu.Unmap(); }
        }

        const int w = 640, h = 160;
        Directory.CreateDirectory(evidenceDirectory!);
        void Save(string name, params byte[][] pictures)
        {
            var bytes = pictures.SelectMany(p => p).ToArray();
            for (int i = 3; i < bytes.Length; i += 4) bytes[i] = 255;
            var bitmap = System.Windows.Media.Imaging.BitmapSource.Create(w, h * pictures.Length, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, bytes, w * 4);
            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            using var file = new FileStream(Path.Combine(evidenceDirectory!, name + ".png"), FileMode.CreateNew);
            encoder.Save(file);
        }
        ID2D1CommandList Draw(string text, string font, float size, DecorationKind? kind = null, bool split = false,
            float extra = 0, FontWeight weight = FontWeight.Normal, FontStyle style = FontStyle.Normal,
            bool omit = false, TextAlignment alignment = TextAlignment.Leading, float angle = 0, float opacity = 1, bool gradient = false, float scale = 1, float lineStep = 0)
        {
            using var format = factory.CreateTextFormat(font, weight, style, FontStretch.Normal, size);
            format.WordWrapping = WordWrapping.NoWrap;
            format.TextAlignment = alignment;
            if (lineStep > 0) format.SetLineSpacing(LineSpacingMethod.Uniform, lineStep, 18);
            using var layout = factory.CreateTextLayout(text, format, w - 40, h - 20);
            using var stops = dc.CreateGradientStopCollection(new GradientStop[] { new(0, new Color4(.9f, .1f, .4f, opacity)), new(1, new Color4(.25f, .7f, 1, opacity)) });
            using ID2D1Brush foreground = gradient ? dc.CreateLinearGradientBrush(new LinearGradientBrushProperties(new Vector2(20, 0), new Vector2(440, 0)), stops) : dc.CreateSolidColorBrush(new Color4(1, 1, 1, opacity));
            using var alternate = dc.CreateSolidColorBrush(new Color4(1, 1, 1, opacity));
            bool thin = kind is DecorationKind.RoundThin or DecorationKind.SquareThin or DecorationKind.ShadowThin;
            using var border = dc.CreateSolidColorBrush(new Color4(.98f, .2f, .35f, thin ? .4f : 1));
            if (split)
                for (int i = 0; i < text.Length; i++)
                    layout.SetDrawingEffect((i % 2 == 0) ? foreground : alternate, new TextRange(i, 1));
            if (extra > 0)
            {
                using var spacing = layout.QueryInterface<IDWriteTextLayout1>();
                var n = 0;
                foreach (var line in text.Split('\n'))
                {
                    spacing.SetCharacterSpacing(0, extra, 0, new TextRange(n, line.Length - 1));
                    n += line.Length + 1;
                }
            }
            using var gf = dc.Factory;
            var image = dc.CreateCommandList();
            using var previous = dc.Target;
            var matrix = dc.Transform;
            try
            {
                dc.Target = image;
                dc.Transform = Matrix3x2.CreateRotation(angle) * Matrix3x2.CreateScale(scale);
                dc.BeginDraw();
                if (kind.HasValue)
                {
                    using var renderer = new DecoratedTextRenderer(dc, gf, foreground, border, kind.Value, true, true);
                    layout.Draw(IntPtr.Zero, renderer, 20, 12);
                }
                else if (omit)
                {
                    using var renderer = new MetadataFreeRenderer(dc, foreground);
                    layout.Draw(IntPtr.Zero, renderer, 20, 12);
                }
                else dc.DrawTextLayout(new Vector2(20, 12), layout, foreground);
                dc.EndDraw().CheckError();
                image.Close().CheckError();
                return image;
            }
            catch { image.Dispose(); throw; }
            finally { dc.Target = previous; dc.Transform = matrix; }
        }
        static double Relative(byte[] a, byte[] b)
        {
            long error = 0, sum = 0;
            for (int i = 0; i < a.Length; i++) { error += Math.Abs(a[i] - b[i]); sum += b[i]; }
            return (double)error / Math.Max(sum, 1);
        }
        static string Hash(byte[] b) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(b))[..16];
        // The cap is intentionally saturated. DirectWrite places the reference glyphs independently.
        using var table = new StreamWriter(Path.Combine(evidenceDirectory!, "comparison.csv"));
        table.WriteLine("test,font,style,size,alignment,text,decoration,split,runs,faces,status,glyphs,idMatch,maxPositionDiff,relativePixelDiff,output,reference");
        void Compare(string test, string font, string sample, float size, DecorationKind? kind, bool split,
                     FontWeight weight = FontWeight.Normal, FontStyle style = FontStyle.Normal,
                     TextAlignment alignment = TextAlignment.Leading, float opacity = 1, bool save = false, bool gradient = false, float scale = 1)
        {
            const float extra = 36;
            using var raw = Draw(sample, font, size, kind, split, 0, weight, style, false, alignment, 0, opacity, gradient, scale);
            using var expected = Draw(sample, font, size, kind, split, extra, weight, style, false, alignment, 0, opacity, gradient, scale);
            var effect = new TextJustificationEffect { Mode = Mode.FixedWidth };
            effect.Width.SetFirstValue(580);
            effect.MaxSpacing.SetFirstValue(extra * scale);
            using var processor = effect.CreateVideoEffect(new TestDevices(dc));
            processor.SetInput(raw);
            processor.Update(description);
            var before = GlyphProbe.Read(raw);
            int runs = GlyphProbe.Runs, faces = GlyphProbe.Faces.Count;
            var actual = GlyphProbe.Read(processor.Output);
            var target = GlyphProbe.Read(expected);
            bool same = before.Select(g => g.Id).SequenceEqual(target.Select(g => g.Id)) &&
              actual.Select(g => g.Id).SequenceEqual(target.Select(g => g.Id));
            var error = actual.Zip(target, (a, b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y))).DefaultIfEmpty().Max();
            byte[] a = Raster(processor.Output, h), b = Raster(expected, h);
            if (save) Save(test, Raster(raw, h), a, b);
            table.WriteLine(FormattableString.Invariant($"{test},{font},{weight}-{style},{size},{alignment},{sample.Replace("\n", "/")},{kind},{split},{runs},{faces},{Status(effect)},{actual.Length},{same},{error},{Relative(a, b):G7},{Hash(a)},{Hash(b)}"));
        }
        Compare("split-shadow", "Arial", "iiii", 24, DecorationKind.Shadow, true, save: true);
        Compare("one-shadow", "Arial", "iiii", 24, DecorationKind.Shadow, false, save: true);
        Compare("split-border", "Arial", "iiii", 24, DecorationKind.Round, true, save: true);
        Compare("split-shadow-large", "Arial", "iiii", 40, DecorationKind.Shadow, true, save: true);
        Compare("split-shadow-thin", "Arial", "iiii", 24, DecorationKind.ShadowThin, true);
        Compare("split-shadow-bars", "Arial", "||||", 20, DecorationKind.Shadow, true);
        Compare("split-shadow-dots", "Arial", "....", 20, DecorationKind.Shadow, true);
        Compare("split-shadow-mixed", "Arial", "hiiA", 24, DecorationKind.Shadow, true);
        Compare("split-shadow-full", "Meiryo", "春春春", 24, DecorationKind.Shadow, true);
        foreach (var kind in new DecorationKind?[] { null, DecorationKind.Round, DecorationKind.Shadow })
            foreach (float scale in new[] { .5f, 1f, 1.25f })
            {
                Compare("gradient-" + kind + "-" + scale, "Meiryo", "春夏秋冬", 24, kind, false, opacity: .75f, save: true, gradient: true, scale: scale);
            }
        var fonts = new[] { "Yu Gothic", "Yu Mincho", "Meiryo", "Noto Sans JP", "Consolas", "Arial", "Times New Roman" };
        using var collection = factory.GetSystemFontCollection(false);
        int id = 0;
        foreach (string font in fonts)
        {
            if (!collection.FindFamilyName(font, out _)) throw new Exception("Missing font " + font);
            foreach (var (size, weight, style, alignment) in new[] {
      (20f,FontWeight.Normal,FontStyle.Normal,TextAlignment.Leading),
      (32f,FontWeight.Bold,FontStyle.Normal,TextAlignment.Center),
      (27f,FontWeight.Normal,FontStyle.Italic,TextAlignment.Trailing)})
            {
                string text = font switch
                {
                    "Consolas" or "Times New Roman" => "TEXT123\nABC",
                    "Arial" => "春AカB\n字X",
                    _ => "漢かな春\nア星"
                };
                foreach (var kind in new DecorationKind?[]{null,DecorationKind.Round,DecorationKind.RoundThin,DecorationKind.Square,
                      DecorationKind.SquareThin,DecorationKind.Shadow,DecorationKind.ShadowThin})
                {
                    Compare("matrix-" + (++id), font, text, size, kind, false, weight, style, alignment, size == 27 ? .55f : 1f,
                        (font == "Yu Mincho" && size == 32 && kind == DecorationKind.Square) ||
                        (font == "Arial" && size == 27 && kind == DecorationKind.Shadow));
                }
            }
        }
        // No-op pixel identity, glyph sequence and unsupported pass-through are distinct checks.
        using var items = new StreamWriter(Path.Combine(evidenceDirectory!, "unicode.csv"));
        items.WriteLine("test,font,omit,text,units,runes,graphemes,glyphs,runs,faces,notdef,status,noopPixelEqual,idMatch,outsidePassEqual,widthBefore,widthAfter,source,output");
        var samples = new (string Name, string Text)[] {
  ("kana","桜ひらカタなＡＢ１２９"),("marks","「、。！」（春）"),("symbols","A©B"),("arrows","A→B"),
  ("halfkana","AｶﾞB"),("nfd","Ae\u0301B"),("nfd-jp","Aか\u3099B"),("nfc","AéB"),
  ("surrogate","A𠮷B"),("zwj","A👨‍👩‍👧‍👦B"),("emoji","A😀B"),("vs","A葛\U000E0100B"),("variation","A☀️B"),
  ("chinese","A汉字龙B"),("korean","A한글B"),("arabic","AالعربيةB"),("hebrew","AשלוםB"),
  ("ligature","office fluff"),("explicit-fi","AﬁB"),("kern","AVATAR"),("tab","A\tB"),
  ("spaces","A B　C"),("whitespace"," 　"),("blank",""),("one","A"),
  ("lf","AB\n\nCD\n"),("crlf","AB\r\n\r\nCD\r\n"),("ellipsis","A…B"),("rotate","ABCD")
 };
        foreach (string font in new[] { "Meiryo", "Arial", "Noto Sans JP", "Times New Roman" })
            foreach (var pair in samples)
                foreach (bool omit in new[] { false, true })
                {
                    var text = pair.Text;
                    using var input = Draw(text, font, 26, omit: omit, angle: pair.Name == "rotate" ? .08f : 0f);
                    var original = GlyphProbe.Read(input);
                    int runs = GlyphProbe.Runs, faces = GlyphProbe.Faces.Count;
                    var raw = Raster(input, h);
                    var effect = new TextJustificationEffect { Mode = Mode.FixedWidth };
                    effect.Width.SetFirstValue(460);
                    effect.MaxSpacing.SetFirstValue(0);
                    using var processor = effect.CreateVideoEffect(new TestDevices(dc));
                    processor.SetInput(input);
                    processor.Update(description);
                    bool noop = raw.SequenceEqual(Raster(processor.Output, h));
                    effect.MaxSpacing.SetFirstValue(20);
                    processor.Update(description);
                    var actual = GlyphProbe.Read(processor.Output);
                    var after = Raster(processor.Output, h);
                    bool ids = actual.Select(g => g.Id).SequenceEqual(original.Select(g => g.Id));
                    var status = Status(effect);
                    string pass = status.StartsWith("適用済み") ? "n/a" : raw.SequenceEqual(after).ToString();
                    string escaped = text.Replace("\n", "[LF]").Replace("\r", "[CR]").Replace("\t", "[TAB]");
                    float Width(GlyphProbe.Glyph[] sequence) => sequence.Length == 0 ? 0 : sequence.Max(g => g.X + g.Advance) - sequence.Min(g => g.X);
                    items.WriteLine(FormattableString.Invariant($"{pair.Name},{font},{omit},{escaped},{text.Length},{text.EnumerateRunes().Count()},{System.Globalization.StringInfo.ParseCombiningCharacters(text).Length},{original.Length},{runs},{faces},{original.Count(g => g.Id == 0)},{status},{noop},{ids},{pass},{Width(original)},{Width(actual)},{Hash(raw)},{Hash(after)}"));
                    if (font == "Meiryo" && pair.Name is "halfkana" or "zwj" or "arabic" or "tab")
                        Save($"{pair.Name}-{omit}", raw, after);
                }
        using var marks = new StreamWriter(Path.Combine(evidenceDirectory!, "punctuation.csv"));
        marks.WriteLine("font,text,omit,status,units,glyphs,xStart,xEnd,xAfter,extra,source,output");
        foreach (string font in new[] { "Meiryo", "Arial", "Noto Sans JP", "Times New Roman" })
            foreach (string mark in new[] { "，", "，\uFE00", "、\uFE00", "。\uFE00", "！\uFE00", "：\uFE00", "?\uFE0F", "!?", "。", "、" })
                foreach (bool omit in new[] { false, true })
                {
                    var text = "A" + mark + "B";
                    using var input = Draw(text, font, 26, omit: omit);
                    var original = GlyphProbe.Read(input);
                    var raw = Raster(input, h);
                    var effect = new TextJustificationEffect { Mode = Mode.FixedWidth, KeepPunctuation = true };
                    effect.Width.SetFirstValue(260);
                    effect.MaxSpacing.SetFirstValue(60);
                    using var processor = effect.CreateVideoEffect(new TestDevices(dc));
                    processor.SetInput(input);
                    processor.Update(description);
                    var actual = GlyphProbe.Read(processor.Output);
                    var after = Raster(processor.Output, h);
                    string repr = string.Join("+", mark.Select(c => ((int)c).ToString("X4")));
                    marks.WriteLine(FormattableString.Invariant($"{font},{repr},{omit},{Status(effect)},{text.Length},{original.Length},{original[0].X},{original[^1].X},{actual[^1].X},{actual[^1].X - original[^1].X},{Hash(raw)},{Hash(after)}"));
                    if (font == "Meiryo" && mark == "，\uFE00" && !omit) Save("comma-vs", raw, after);
                }
        // Chaining separate instances probes how the second consumes the first command list.
        using var chained = new StreamWriter(Path.Combine(evidenceDirectory!, "chained.csv"));
        chained.WriteLine("test,omit,firstStatus,secondStatus,xBefore,xFirst,xSecond,advanceBefore,advanceFirst,advanceSecond,pixelDiff");
        foreach (string test in new[] { "plain", "exceptions", "marker", "wrap" })
            foreach (bool omit in new[] { false, true })
            {
                if (test is "exceptions" or "marker" && typeof(TextJustificationEffect).GetProperty("UseExceptions") is null) continue;
                using var input = Draw("春夏：秋冬", "Meiryo", 24, omit: omit);
                TextJustificationEffect Set()
                {
                    var e = new TextJustificationEffect { Mode = Mode.FixedWidth };
                    e.Width.SetFirstValue(300);
                    e.MaxSpacing.SetFirstValue(100);
                    if (test == "exceptions") typeof(TextJustificationEffect).GetProperty("UseExceptions")!.SetValue(e, true);
                    if (test == "marker") e.Mode = Enum.Parse<Mode>("Anchor");
                    if (test == "wrap")
                    {
                        e.WrapBasis = WrapBasis.FixedWidth;
                        e.WrapWidth.SetFirstValue(76);
                    }
                    return e;
                }
                var a = Set();
                var b = Set();
                using var first = a.CreateVideoEffect(new TestDevices(dc));
                using var second = b.CreateVideoEffect(new TestDevices(dc));
                first.SetInput(input);
                first.Update(description);
                second.SetInput(first.Output);
                second.Update(description);
                var before = GlyphProbe.Read(input);
                var one = GlyphProbe.Read(first.Output);
                var two = GlyphProbe.Read(second.Output);
                var actual = Raster(first.Output, h);
                var repeated = Raster(second.Output, h);
                chained.WriteLine(FormattableString.Invariant($"{test},{omit},{Status(a)},{Status(b)},{before[^1].X},{one[^1].X},{two[^1].X},{before.Sum(g => g.Advance)},{one.Sum(g => g.Advance)},{two.Sum(g => g.Advance)},{Relative(repeated, actual):G7}"));
                if (!omit) Save("duplicate-" + test, Raster(input, h), actual, repeated);
            }
        // Uniform spacing after a soft wrap is a comparator only. Large gaps can also mean blank lines.
        using var spacing = new StreamWriter(Path.Combine(evidenceDirectory!, "line-spacing.csv"));
        spacing.WriteLine("spacing,omit,status,base1,base2,result1,result2,result3,firstDistance,secondDistance,relativeDiffToUniform");
        foreach (float step in new[] { 23f, 32f, 40f, 45f, 54f })
        foreach (bool omit in new[] { false, true })
        {
            using var input = Draw("春夏秋冬\n花", "Meiryo", 18, omit: omit, lineStep: step);
            using var manual = Draw("春夏\n秋冬\n花", "Meiryo", 18, omit: omit, lineStep: step);
            var effect = new TextJustificationEffect { Mode = Mode.Normal, WrapBasis = WrapBasis.FixedWidth };
            effect.WrapWidth.SetFirstValue(50);
            using var processor = effect.CreateVideoEffect(new TestDevices(dc));
            processor.SetInput(input);
            processor.Update(description);
            var before = GlyphProbe.Read(input);
            var after = GlyphProbe.Read(processor.Output);
            byte[] a = Raster(processor.Output, h), b = Raster(manual, h);
            spacing.WriteLine(FormattableString.Invariant($"{step},{omit},{Status(effect)},{before[0].Y},{before[4].Y},{after[0].Y},{after[2].Y},{after[4].Y},{after[2].Y-after[0].Y},{after[4].Y-after[2].Y},{Relative(a,b):G7}"));
            if (!omit && step == 54) Save("line-spacing", Raster(input, h), a, b);
        }
        using var order = new StreamWriter(Path.Combine(evidenceDirectory!, "blur.csv"));
        order.WriteLine("order,status,output,reference,pixelDiff");
        foreach (bool first in new[] { false, true })
        {
            using var input = Draw("春夏秋冬", "Meiryo", 24);
            using var manual = Draw("春夏秋冬", "Meiryo", 24, extra: 36);
            var effect = new TextJustificationEffect { Mode = Mode.FixedWidth };
            effect.Width.SetFirstValue(400);
            effect.MaxSpacing.SetFirstValue(36);
            using var processor = effect.CreateVideoEffect(new TestDevices(dc));
            using var blur = new Vortice.Direct2D1.Effects.GaussianBlur(dc) { StandardDeviation = 1.6f };
            using var reference = new Vortice.Direct2D1.Effects.GaussianBlur(dc) { StandardDeviation = 1.6f };
            reference.SetInput(0, first ? manual : input, true);
            using var target = reference.Output;
            if (first)
            {
                processor.SetInput(input);
                processor.Update(description);
                blur.SetInput(0, processor.Output, true);
            }
            else blur.SetInput(0, input, true);
            using var blurred = blur.Output;
            if (!first)
            {
                processor.SetInput(blurred);
                processor.Update(description);
            }
            var a = Raster(first ? blurred : processor.Output, h);
            var b = Raster(target, h);
            order.WriteLine(FormattableString.Invariant($"{(first ? "justify-blur" : "blur-justify")},{Status(effect)},{Hash(a)},{Hash(b)},{Relative(a,b):G7}"));
        }
        Boundaries.Run(evidenceDirectory!, dc, description,
            (text, font, kind, omit) => Draw(text, font, 24, kind, omit: omit), Status);
    }
}
sealed class TestDevices(ID2D1DeviceContext6 context) : IGraphicsDevicesAndContext
{
    public ID2D1DeviceContext6 DeviceContext => context;
    public D3DDevices D3D => throw new NotSupportedException(); public DXGIDevices DXGI => throw new NotSupportedException(); public D2DDevices D2D => throw new NotSupportedException(); public MFDevices MF => throw new NotSupportedException(); public CacheProvider CacheProvider => throw new NotSupportedException(); public IGraphicsDevicesAndContext CreateContext() => throw new NotSupportedException(); public void Dispose() { }
}
sealed class MetadataFreeRenderer(ID2D1DeviceContext6 context, ID2D1Brush brush) : TextRendererBase
{
    public override void DrawGlyphRun(IntPtr clientContext, float x, float y, Vortice.DCommon.MeasuringMode mode, GlyphRun glyphs, GlyphRunDescription description, SharpGen.Runtime.IUnknown effect)
    {
        try { if (glyphs.Indices is { Length: > 0 }) context.DrawGlyphRun(new Vector2(x, y), glyphs, brush, mode); }
        finally { glyphs.Dispose(); }
    }
}
