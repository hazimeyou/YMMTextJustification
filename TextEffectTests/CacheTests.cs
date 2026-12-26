using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.UndoRedo;

internal static class CacheTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static object? Field(object instance, string name) =>
        instance.GetType().GetField(name, Private)!.GetValue(instance);

    // Inspect only the wrapper owned by the cache. A GlyphRun's AddRef count alone
    // cannot detect a leaked, independently acquired DirectWrite face reference.
    private static IDWriteFontFaceReference Recent(IVideoEffectProcessor processor)
    {
        var entry = Field(Field(processor, "characterMaps")!, "first")!;
        return (IDWriteFontFaceReference)entry.GetType().GetProperty("Identity")!.GetValue(entry)!;
    }

    internal static void Run(ID2D1DeviceContext6 dc, IDWriteFactory factory, EffectDescription description,
        Func<TextJustificationEffect> settings, Func<TextJustificationEffect, string> status,
        Func<string, string, bool, ID2D1CommandList> input, Func<DecorationKind, ID2D1CommandList> decorated,
        Func<ID2D1Image, byte[]> pixels, Action<bool, string> check)
    {
        using var devices = new TestDevices(dc);
        var e = settings();
        using var processor = e.CreateVideoEffect(devices);
        void Update(ID2D1Image image)
        {
            processor.SetInput(image);
            processor.Update(description);
        }

        // Compare with a fresh processor after every edit. This also checks pass-through state.
        byte[] Verify(ID2D1Image image, string name, bool applied = true)
        {
            Update(image);
            string observed = status(e);
            var actual = pixels(processor.Output);
            using var fresh = e.CreateVideoEffect(devices);
            fresh.SetInput(image);
            fresh.Update(description);
            check(observed == status(e) && observed.StartsWith("適用済み") == applied &&
                actual.Any(v => v != 0) && actual.SequenceEqual(pixels(fresh.Output)), "OPT " + name + " " + observed);
            return actual;
        }
        using var normal = input("ABCD", "Arial", false);
        using var bold = input("ABCD", "Arial", true);
        using var other = input("ABCD", "Meiryo", false);
        var normalImage = Verify(normal, "face A");
        var a = Recent(processor);
        var boldImage = Verify(bold, "same family bold B");
        var b = Recent(processor);
        check(!a.Equals(b) && !normalImage.SequenceEqual(boldImage), "OPT different styles have separate DirectWrite identities");
        Verify(normal, "face A again");
        check(ReferenceEquals(Recent(processor), a), "OPT uses retained identity on A/B/A");
        Verify(other, "third face C");
        var c = Recent(processor);
        check(a.NativePointer != IntPtr.Zero && b.NativePointer == IntPtr.Zero, "OPT evicts and releases least recent face");
        processor.SetInput(null);
        check(a.NativePointer == IntPtr.Zero && c.NativePointer == IntPtr.Zero && Field(processor, "lastSpacing") is null,
            "OPT null input releases both identities and spacing");
        using var symbol = input("A©B", "Arial", false);
        Verify(symbol, "symbols off", false);
        e.IncludeSymbols = true;
        Verify(symbol, "symbols on");
        e.IncludeSymbols = false;
        Verify(symbol, "symbols off again", false);
        using var star = input("春★秋", "Meiryo", false);
        e.Mode = Mode.Anchor;
        e.Marker = "★";
        Verify(star, "extra marker");
        e.Marker = "☆";
        Verify(star, "other marker cannot use previous extension", false);
        e.Marker = "★";
        Verify(star, "restore marker");
        var marker = Recent(processor);
        processor.ClearInput();
        check(marker.NativePointer == IntPtr.Zero, "OPT ClearInput releases marker identity");

        e.Mode = Mode.FixedWidth;
        using var text = input("春、夏秋\n秋冬", "Meiryo", false);
        var first = Verify(text, "static");
        var plan = Field(processor, "lastSpacing");
        var output = processor.Output;
        Verify(text, "static repeat");
        check(plan != null && ReferenceEquals(plan, Field(processor, "lastSpacing")) && output.NativePointer == IntPtr.Zero,
            "OPT reuses only spacing and releases superseded output");
        e.Width.SetFirstValue(520);
        Verify(text, "width");
        e.MaxSpacing.SetFirstValue(14);
        Verify(text, "limit");
        e.KeepPunctuation = true;
        Verify(text, "punctuation");
        e.JustifyLast = false;
        Verify(text, "last line");
        e.Mode = Mode.FirstLine;
        Verify(text, "first line");
        e.WrapBasis = WrapBasis.FixedWidth;
        e.WrapWidth.SetFirstValue(60);
        Verify(text, "wrap");
        check(Field(processor, "lastSpacing") is null, "OPT wrap bypasses simple plan");
        e.WrapBasis = WrapBasis.None;
        e.Mode = Mode.FixedWidth;
        e.UseExceptions = true;
        e.ExceptionNumbers = "1";
        e.NumberPlacement = RowPlacement.Right;
        Verify(text, "exception");
        check(Field(processor, "lastSpacing") is null, "OPT exception bypasses simple plan");
        e.UseExceptions = false;
        e.KeepPunctuation = false;
        e.JustifyLast = true;
        e.Width.SetFirstValue(400);
        e.MaxSpacing.SetFirstValue(500);
        check(first.SequenceEqual(Verify(text, "restore all settings")), "OPT reversing edits restores original pixels");

        IUndoRedoCommandBase? command = null;
        void Capture(object? sender, UndoRedoEventArgs args) => command = args.Command;
        e.UndoRedoCommandCreated += Capture;
        try
        {
            e.BeginEdit();
            e.KeepPunctuation = true;
            e.EndEditAsync().GetAwaiter().GetResult();
        }
        finally { e.UndoRedoCommandCreated -= Capture; }
        var edited = Verify(text, "SDK edit punctuation");
        check(command != null && !edited.SequenceEqual(first), "OPT captured SDK edit with visible changes");
        if (command is IUndoRedoCommand sync) sync.Undo();
        else ((IUndoRedoAsyncCommand)command!).UndoAsync().GetAwaiter().GetResult();
        check(!e.KeepPunctuation && Verify(text, "undo").SequenceEqual(first), "OPT SDK Undo restores initial pixels");
        if (command is IUndoRedoCommand redo) redo.Redo();
        else ((IUndoRedoAsyncCommand)command!).RedoAsync().GetAwaiter().GetResult();
        check(e.KeepPunctuation && Verify(text, "redo").SequenceEqual(edited), "OPT SDK Redo restores edited pixels");
        using var moved = input("春夏、秋\n秋冬", "Meiryo", false);
        check(!edited.SequenceEqual(Verify(moved, "punctuation moved with same advances")),
            "OPT equal character widths cannot hide punctuation changes");

        using var round = decorated(DecorationKind.Round);
        using var shadow = decorated(DecorationKind.Shadow);
        var border = Verify(round, "round border");
        var shade = Verify(shadow, "shadow");
        check(!border.SequenceEqual(shade) && Verify(round, "restore round").SequenceEqual(border),
            "OPT same text and layout replay current decoration");
        var owned = Recent(processor);
        processor.Dispose();
        check(owned.NativePointer == IntPtr.Zero && Field(processor, "lastSpacing") is null,
            "OPT Dispose releases active face and spacing without ClearInput");

        VerifySignature(check);
        VerifyPlanLimits(dc, factory, devices, description, settings, status, check);
        VerifyPaths(dc, factory, devices, description, settings, status, pixels, check);
    }

    private static void VerifyPlanLimits(ID2D1DeviceContext6 dc, IDWriteFactory factory, TestDevices devices,
        EffectDescription description, Func<TextJustificationEffect> settings, Func<TextJustificationEffect, string> status,
        Action<bool, string> check)
    {
        using var fonts = factory.GetSystemFontCollection(false);
        if (!fonts.FindFamilyName("Arial", out int index)) throw new InvalidOperationException("Arial");
        using var family = fonts.GetFontFamily(index);
        using var font = family.GetFirstMatchingFont(FontWeight.Normal, FontStretch.Normal, FontStyle.Normal);
        using var face = font.CreateFontFace();
        using var brush = dc.CreateSolidColorBrush(new Color4(1, 1, 1, 1));
        var e = settings();
        using var p = e.CreateVideoEffect(devices);
        foreach (var (runs, count, combining, stored) in new[] {
            (256, 1, false, true), (257, 1, false, false),
            (1, 2048, false, true), (1, 2048, true, false) })
        {
            var run = new GlyphRun { FontFace = face, FontEmSize = 16,
                Indices = face.GetGlyphIndices(Enumerable.Repeat((int)'A', count).ToArray()),
                Advances = Enumerable.Repeat(10f, count).ToArray(), Offsets = new GlyphOffset[count] };
            var text = new string('A', count) + (combining ? "\u0301" : "");
            var clusters = Enumerable.Range(0, text.Length).Select(i => (short)Math.Min(count - 1, i)).ToArray();
            using var source = dc.CreateCommandList();
            using var prior = dc.Target;
            var map = Marshal.AllocHGlobal(sizeof(short) * clusters.Length);
            try
            {
                Marshal.Copy(clusters, 0, map, clusters.Length);
                var info = new GlyphRunDescription { LocaleName = "en-us", Text = text, ClusterMap = map };
                dc.Target = source;
                dc.BeginDraw();
                for (int i = 0; i < runs; i++)
                    dc.DrawGlyphRun(new Vector2(i * 10, 30), run, info, brush, Vortice.DCommon.MeasuringMode.Natural);
                dc.EndDraw().CheckError();
                source.Close().CheckError();
            }
            finally { Marshal.FreeHGlobal(map); dc.Target = prior; }
            p.SetInput(source);
            p.Update(description);
            var snapshot = Field(p, "lastSpacing");
            p.Update(description);
            check(status(e) == "適用済み" && (snapshot != null) == stored && ReferenceEquals(snapshot, Field(p, "lastSpacing"))
                && GlyphProbe.Read(p.Output, out int actualRuns).Length == runs * count && actualRuns == runs,
                $"OPT bounded plan runs={runs} units={runs * (count + text.Length)} stored={stored}");
        }
    }

    private static void VerifySignature(Action<bool, string> check)
    {
        var type = typeof(TextJustificationEffect).Assembly.GetType("YMMTextJustification.GlyphDecorations+OutlineSignature", true)!;
        foreach (int count in new[] { 1, 63, 64, 65, 200000, 200001 })
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using var sink = (ID2D1SimplifiedGeometrySink)Activator.CreateInstance(type, hash)!;
            var append = type.GetMethod("Value", Private)!.CreateDelegate<Action<int>>(sink);
            byte[] expected = new byte[count * sizeof(int)];
            for (int i = 0; i < count; i++)
            {
                int value = i * -997;
                BitConverter.TryWriteBytes(expected.AsSpan(i * sizeof(int)), value);
                append(value);
            }
            var result = (string?)type.GetMethod("Finish", Private)!.Invoke(sink, null);
            check(result == (count > 200000 ? null : Convert.ToHexString(SHA256.HashData(expected))),
                $"OPT exact outline byte sequence and limit, values={count}");
        }
    }

    private static void VerifyPaths(ID2D1DeviceContext6 dc, IDWriteFactory factory, TestDevices devices,
        EffectDescription description, Func<TextJustificationEffect> settings, Func<TextJustificationEffect, string> status,
        Func<ID2D1Image, byte[]> pixels, Action<bool, string> check)
    {
        using var fonts = factory.GetSystemFontCollection(false);
        if (!fonts.FindFamilyName("Arial", out int index)) throw new InvalidOperationException("Arial");
        using var family = fonts.GetFontFamily(index);
        using var font = family.GetFirstMatchingFont(FontWeight.Normal, FontStretch.Normal, FontStyle.Normal);
        using var face = font.CreateFontFace();
        using var brush = dc.CreateSolidColorBrush(new Color4(1, 1, 1, 1));
        using var gf = dc.Factory;
        var run = new GlyphRun { FontFace = face, FontEmSize = 24, Indices = face.GetGlyphIndices([(int)'i']),
            Advances = [10], Offsets = new GlyphOffset[1] };
        using var first = gf.CreatePathGeometry();
        using var last = gf.CreatePathGeometry();
        void MakePath(ID2D1PathGeometry path)
        {
            using var sink = path.Open();
            face.GetGlyphRunOutline(24, run.Indices, run.Advances, run.Offsets, false, false, sink);
            sink.Close();
        }
        MakePath(first);
        MakePath(last);
        static int Refs(ID2D1PathGeometry path)
        {
            Marshal.AddRef(path.NativePointer);
            return Marshal.Release(path.NativePointer);
        }
        foreach (bool reject in new[] { false, true })
        {
            using var source = dc.CreateCommandList();
            using var previous = dc.Target;
            var original = dc.Transform;
            try
            {
                dc.Target = source;
                dc.BeginDraw();
                dc.Transform = Matrix3x2.CreateTranslation(30, 60);
                dc.DrawGeometry(first, brush, 1);
                for (int i = 1; i < 512; i++)
                {
                    using var path = gf.CreatePathGeometry();
                    MakePath(path);
                    dc.DrawGeometry(path, brush, 1);
                }
                dc.DrawGeometry(last, brush, 1);
                dc.DrawGlyphRun(Vector2.Zero, run, brush, Vortice.DCommon.MeasuringMode.Natural);
                if (reject) dc.DrawLine(Vector2.Zero, Vector2.One, brush, 1);
                dc.EndDraw().CheckError();
                source.Close().CheckError();
            }
            finally { dc.Transform = original; dc.Target = previous; }
            var expected = pixels(source);
            var refs = (Refs(first), Refs(last));
            var e = settings();
            using var p = e.CreateVideoEffect(devices);
            p.SetInput(source);
            p.Update(description);
            check(ReferenceEquals(source, p.Output) == reject && status(e).StartsWith(reject ? "未適用" : "適用済み") &&
                expected.Any(v => v != 0) && pixels(p.Output).SequenceEqual(expected) && (Refs(first), Refs(last)) == refs,
                $"OPT 513 distinct paths, original refs released, reject={reject}");
        }
    }
}
