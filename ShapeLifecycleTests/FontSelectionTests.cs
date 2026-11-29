using System.Numerics;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.DXGI;
using Vortice.Mathematics;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;
using static Vortice.DirectWrite.DWrite;

internal static class FontSelectionTests
{
    internal static void Run(IGraphicsDevicesAndContext devices, TimelineItemSourceDescription time)
    {
        using var factory = DWriteCreateFactory<IDWriteFactory>();
        using var collection = factory.GetSystemFontCollection(false);
        var dc = devices.DeviceContext;
        const string text = "春は桜、夏は海。AV office 012";
        var parameter = new TextJustificationShapeParameter { Text = text, Font = "Arial", Mode = Mode.Normal };
        parameter.FontSize.SetFirstValue(48);
        using var source = parameter.CreateShapeSource(devices);
        var failures = new List<Exception>();
        int tested = 0;
        foreach (var (name, family, weight, style) in new[] {
            ("Noto Sans JP", "Noto Sans JP", FontWeight.Normal, FontStyle.Normal),
            ("Noto Sans JP Bold", "Noto Sans JP", FontWeight.Bold, FontStyle.Normal),
            ("Noto Serif JP", "Noto Serif JP", FontWeight.Normal, FontStyle.Normal),
            ("Arial", "Arial", FontWeight.Normal, FontStyle.Normal),
            ("Arial Bold", "Arial", FontWeight.Bold, FontStyle.Normal),
            ("Arial Black", "Arial", FontWeight.Black, FontStyle.Normal),
            ("Arial Italic", "Arial", FontWeight.Normal, FontStyle.Italic),
            ("Yu Gothic Medium", "Yu Gothic", FontWeight.Medium, FontStyle.Normal),
            ("ＭＳ 明朝", "MS Mincho", FontWeight.Normal, FontStyle.Normal),
            ("Arial", "Arial", FontWeight.Normal, FontStyle.Normal),
            ("Arial Bold", "Arial", FontWeight.Bold, FontStyle.Normal) })
        {
            if (!collection.FindFamilyName(family, out int index)) { Console.WriteLine("NOT_RUN font family unavailable: " + family); continue; }
            using var availableFamily = collection.GetFontFamily(index);
            using var available = availableFamily.GetFirstMatchingFont(weight, FontStretch.Normal, style);
            if (available.Weight != weight || available.Style != style) { Console.WriteLine("NOT_RUN font face unavailable: " + name); continue; }
            try
            {
                using var format = factory.CreateTextFormat(family, weight, style, FontStretch.Normal, 48);
                format.WordWrapping = WordWrapping.NoWrap;
                using var layout = factory.CreateTextLayout(text, format, 100000, 96);
                using var reference = dc.CreateCommandList();
                using var brush = dc.CreateSolidColorBrush(new Color4(1, 1, 1, 1));
                using (var previous = dc.Target)
                {
                    try { dc.Target = reference; dc.BeginDraw(); dc.Clear(null); dc.DrawTextLayout(Vector2.Zero, layout, brush); dc.EndDraw().CheckError(); }
                    finally { dc.Target = previous; }
                }
                reference.Close().CheckError();
                parameter.Font = name;
                source.Update(time);
                if (!Pixels(dc, reference).SequenceEqual(Pixels(dc, source.Output)))
                    throw new Exception("font selection differs from the independently selected family/weight/style");
                var preview = TextJustificationShapeSource.Preview(parameter, SegmentLayout.Read("", text), 48).Single();
                if (Math.Abs(preview.Width - layout.Metrics.WidthIncludingTrailingWhitespace) > .005)
                    throw new Exception("preview ignores the selected face");
                if (parameter.Font != name || parameter.FontSize.GetFirstValue() != 48)
                    throw new Exception("font rendering rewrote stored font or size");
                tested++;
                Console.WriteLine("PASS font selection and same-source edit: " + name);
            }
            catch (Exception e) { Console.WriteLine("FAIL font selection " + name + ": " + e.Message); failures.Add(e); }
        }
        if (tested == 0 && failures.Count == 0) throw new Exception("No font selection cases could run");
        if (failures.Count > 0) throw new AggregateException("Font selection regression", failures);
    }

    private static byte[] Pixels(ID2D1DeviceContext6 dc, ID2D1Image image)
    {
        const int width = 640, height = 150;
        var pixelFormat = new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
        using var target = dc.CreateBitmap(new SizeI(width, height), IntPtr.Zero, 0, new BitmapProperties1(pixelFormat, 96, 96, BitmapOptions.Target));
        using var previous = dc.Target;
        var transform = dc.Transform;
        try { dc.Target = target; dc.Transform = Matrix3x2.Identity; dc.BeginDraw(); dc.Clear(null); dc.DrawImage(image); dc.EndDraw().CheckError(); }
        finally { dc.Target = previous; dc.Transform = transform; }
        using var cpu = dc.CreateBitmap(new SizeI(width, height), IntPtr.Zero, 0, new BitmapProperties1(pixelFormat, 96, 96, BitmapOptions.CpuRead | BitmapOptions.CannotDraw));
        cpu.CopyFromBitmap(target).CheckError();
        var data = cpu.Map(MapOptions.Read);
        try { var pixels = new byte[width * height * 4]; for (int y = 0; y < height; y++) System.Runtime.InteropServices.Marshal.Copy(data.Bits + y * (int)data.Pitch, pixels, y * width * 4, width * 4); return pixels; }
        finally { cpu.Unmap(); }
    }
}
