using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Security.Cryptography;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;
using FrameTime = YukkuriMovieMaker.Player.Video.FrameTime;

// Opt-in measurements only. Keep timing outside the regression counts and out of the plugin.
internal static class UpdateProfile
{
    private const string Line = "春は桜、夏には海。秋には紅葉、冬は雪。";
    private const int Samples = 51;

    internal static void Run(string? only, ID2D1DeviceContext6 dc, IDWriteFactory factory, EffectDescription description,
        Func<TextJustificationEffect> settings, Func<TextJustificationEffect, string> status,
        Func<string, string, bool, ID2D1CommandList> input, Func<string, DecorationKind, ID2D1CommandList> decorated,
        Func<ID2D1Image, byte[]> pixels)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        using var process = Process.GetCurrentProcess();
        if (only == "lifetime")
        {
            MeasureLifetime(dc, process, settings, description, input, status);
            return;
        }
        Console.WriteLine("case,updates_per_sample,n,first_ms,p50_ms,p95_ms,mean_KiB,gen0,gen1,gen2,private_MiB,peak_ws_MiB,handles,checksums");
        void Measure(string name, int items, Action<int> update, Func<string> verify)
        {
            var elapsed = new double[Samples];
            long first = Stopwatch.GetTimestamp();
            update(0);
            double cold = Stopwatch.GetElapsedTime(first).TotalMilliseconds;
            for (int i = 1; i < 20; i++) update(i);
            var gc = Enumerable.Range(0, 3).Select(GC.CollectionCount).ToArray();
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < Samples; i++)
            {
                long start = Stopwatch.GetTimestamp();
                update(i);
                elapsed[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            for (int i = 0; i < gc.Length; i++) gc[i] = GC.CollectionCount(i) - gc[i];
            Array.Sort(elapsed);
            process.Refresh();
            if (process.PrivateMemorySize64 > 768L * 1024 * 1024 || process.HandleCount > 5000)
                throw new InvalidOperationException("Profile resource limit");
            string row = $"{name},{items},{Samples},{cold:F6},{elapsed[Samples/2]:F6},{elapsed[(int)Math.Ceiling(.95*Samples)-1]:F6}," +
                $"{allocated / 1024d / Samples:F3},{gc[0]},{gc[1]},{gc[2]},{process.PrivateMemorySize64/1048576d:F2}," +
                $"{process.PeakWorkingSet64/1048576d:F2},{process.HandleCount}";
            Console.WriteLine(row + "," + verify());
        }

        var frames = Enumerable.Range(0, 120).Select(i => {
            var timeline = new TimelineSourceDescription(new System.Drawing.Size(640, 480),
                new FrameTime(i, 30), new FrameTime(120, 30), 30, default, Guid.Empty, []);
            var frame = new EffectDescription(new TimelineItemSourceDescription(timeline, i, 120, 0),
                description.DrawDescription, 0, 1, 0, 1);
            if (frame.ItemPosition.Frame != i) throw new InvalidOperationException("Invalid frame");
            return frame;
        }).ToArray();
        foreach (int rows in new[] { 1, 15 })
        {
            var text = string.Join("\n", Enumerable.Repeat(Line, rows));
            foreach (string kind in new[] { "described", "plain", "round", "shadow", "seek", "fonts", "group" })
            {
                if (rows > 1 && kind is "group" or "fonts") continue;
                if (only != null && only != $"{kind}-{rows}") continue;
                int items = kind == "group" ? 19 : 1;
                using var devices = new TestDevices(dc);
                using var other = kind == "fonts" ? input(text, "Yu Gothic", true) : null;
                var effects = Enumerable.Range(0, items).Select(_ => settings()).ToArray();
                var sources = new List<ID2D1CommandList>();
                var processors = new List<IVideoEffectProcessor>();
                try
                {
                    foreach (var effect in effects)
                    {
                        var raw = kind switch {
                            "round" => decorated(text, DecorationKind.Round),
                            "shadow" => decorated(text, DecorationKind.Shadow),
                            _ => input(text, "Meiryo", kind != "described")
                        };
                        sources.Add(raw);
                        effect.Width.SetFirstValue(560);
                        if (kind == "seek")
                        {
                            var keys = new KeyFrames();
                            effect.SetKeyFrames(keys);
                            foreach (int i in new[] { 20, 60, 100 }) keys.Insert(i);
                            effect.SetAnimationParameters(120, 30);
                            effect.BeginEdit();
                            effect.Width.AnimationType = AnimationType.直線移動;
                            effect.EndEditAsync().GetAwaiter().GetResult();
                            for (int i = 0; i < effect.Width.Values.Count; i++) effect.Width.Values[i].Value = 480 + i * 32;
                        }
                        var processor = effect.CreateVideoEffect(devices);
                        processors.Add(processor);
                        processor.SetInput(raw);
                    }
                    void Update(int i)
                    {
                        for (int j = 0; j < items; j++)
                        {
                            if (other != null) processors[j].SetInput(i % 2 == 0 ? sources[j] : other);
                            processors[j].Update(kind == "seek" ? frames[i * 37 % 120] : description);
                        }
                    }
                    string Verify()
                    {
                        foreach (var effect in effects)
                            if (!status(effect).StartsWith("適用済み")) throw new InvalidOperationException(status(effect));
                        string Hash(int i)
                        {
                            Update(i);
                            byte[] actual = pixels(processors[0].Output);
                            if (!actual.Any(v => v != 0)) throw new InvalidOperationException("Blank output");
                            for (int j = 1; j < items; j++)
                                if (!pixels(processors[j].Output).SequenceEqual(actual)) throw new InvalidOperationException("Inconsistent group");
                            return Convert.ToHexString(SHA256.HashData(actual));
                        }
                        string start = Hash(0);
                        string next = Hash(1);
                        if ((start != next) != (kind is "seek" or "fonts") || start != Hash(0))
                            throw new InvalidOperationException($"Unexpected change or stale output in {kind}");
                        return start + (next != start ? "/" + next : "");
                    }
                    Measure($"{kind}-{rows}", items, Update, Verify);
                    if (only != null) return;
                }
                finally
                {
                    foreach (var processor in processors) processor.Dispose();
                    foreach (var raw in sources) raw.Dispose();
                }
            }
        }

        if (only != null) throw new ArgumentException("Unknown Update profile: " + only);
        // Separate constructor and plan costs. Reuse arguments, no public diagnostic hooks.
        var assembly = typeof(TextJustificationEffect).Assembly;
        Type Product(string simpleName) => assembly.GetType("YMMTextJustification." + simpleName, true)!;
        using var fonts = factory.GetSystemFontCollection(false);
        if (!fonts.FindFamilyName("Meiryo", out int index)) throw new InvalidOperationException("Meiryo required");
        using var family = fonts.GetFontFamily(index);
        using var font = family.GetFirstMatchingFont(FontWeight.Normal, FontStretch.Normal, FontStyle.Normal);
        using var face = font.CreateFontFace();
        var ctor = Product("GlyphCharacterMap").GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
        object?[] args = [face, false, null];
        Measure("map-build", 1, _ => ctor.Invoke(args), () => "diagnostic");
        var metrics = Product("GlyphRunMetrics");
        var plan = Product("GlyphSpacing").GetMethod("Plan", BindingFlags.Static | BindingFlags.NonPublic)!;
        foreach (int rows in new[] { 1, 15 })
        {
            var runs = Array.CreateInstance(metrics, rows);
            var ends = Enumerable.Range(1, Line.Length).SelectMany(i => new[] { i, i }).ToArray();
            for (int i = 0; i < rows; i++)
                runs.SetValue(Activator.CreateInstance(metrics, new Vector2(0, i * 34), Line, 0f,
                    Enumerable.Repeat(24f, Line.Length).ToArray(), ends), i);
            object?[] call = [runs, Mode.FixedWidth, 560d, 500d, true, false, null, null];
            Measure($"plan-{rows}", 1, _ => plan.Invoke(null, call), () => "diagnostic");
        }
    }

    // Run separately so video readback buffers and previous cases cannot dominate the peak.
    private static void MeasureLifetime(ID2D1DeviceContext6 dc, Process process, Func<TextJustificationEffect> settings,
        EffectDescription description, Func<string, string, bool, ID2D1CommandList> input,
        Func<TextJustificationEffect, string> status)
    {
        using var devices = new TestDevices(dc);
        using var page = input(Line, "Meiryo", true);
        using var alternate = input(Line, "Yu Gothic", true);
        // Direct2D holds the last recording target until another EndDraw. Flush that
        // reference before measuring the two input lists, without invoking the effect.
        using (var previous = dc.Target)
        using (var blank = dc.CreateCommandList())
        {
            try
            {
                dc.Target = blank;
                dc.BeginDraw();
                dc.EndDraw().CheckError();
                blank.Close().CheckError();
            }
            finally { dc.Target = previous; }
        }
        static int References(ID2D1Image image)
        {
            System.Runtime.InteropServices.Marshal.AddRef(image.NativePointer);
            return System.Runtime.InteropServices.Marshal.Release(image.NativePointer);
        }
        var initial = (References(page), References(alternate));
        Console.WriteLine("cycle,state,heap_KiB,private_MiB,ws_MiB,peak_ws_MiB,handles,refs_A,refs_B");
        void Sample(int cycle, string state)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long heap = GC.GetTotalMemory(false);
            process.Refresh();
            var refs = (References(page), References(alternate));
            Console.WriteLine($"{cycle},{state},{heap / 1024d:F1},{process.PrivateMemorySize64 / 1048576d:F2}," +
                $"{process.WorkingSet64 / 1048576d:F2},{process.PeakWorkingSet64 / 1048576d:F2}," +
                $"{process.HandleCount},{refs.Item1},{refs.Item2}");
            if (state != "active" && refs != initial)
                throw new InvalidOperationException($"Input references changed: {initial} -> {refs}");
            if (process.PrivateMemorySize64 > 768L * 1024 * 1024 || process.HandleCount > 5000)
                throw new InvalidOperationException("Lifetime resource limit");
        }
        var effect = settings();
        effect.Width.SetFirstValue(560);
        Sample(0, "start");
        for (int cycle = 1; cycle <= 12; cycle++)
        {
            var processors = new List<IVideoEffectProcessor>();
            try
            {
                for (int i = 0; i < 19; i++)
                {
                    var processor = effect.CreateVideoEffect(devices);
                    processors.Add(processor);
                    foreach (var source in new[] { page, alternate, page })
                    {
                        processor.SetInput(source);
                        processor.Update(description);
                        if (!status(effect).StartsWith("適用済み")) throw new InvalidOperationException(status(effect));
                    }
                }
                Sample(cycle, "active");
                foreach (var processor in processors) processor.ClearInput();
                Sample(cycle, "cleared");
            }
            finally
            {
                foreach (var processor in processors) processor.Dispose();
                processors.Clear();
            }
            Sample(cycle, "disposed");
        }
    }
}
