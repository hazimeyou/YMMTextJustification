using System.IO;
using System.Numerics;
using Vortice.Direct2D1;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Player.Video;

internal static class Boundaries
{
    internal static void Run(string dir, ID2D1DeviceContext6 dc, EffectDescription description,
        Func<string, string, DecorationKind?, bool, ID2D1CommandList> draw,
        Func<TextJustificationEffect, string> status)
    {
        ID2D1CommandList Compose(params (ID2D1CommandList image, float x, float y)[] parts)
        {
            var list = dc.CreateCommandList();
            using var old = dc.Target;
            try
            {
                dc.Target = list;
                dc.BeginDraw();
                foreach (var (image,x,y) in parts) dc.DrawImage(image, new Vector2(x,y));
                dc.EndDraw().CheckError();
                list.Close().CheckError();
                return list;
            }
            catch { list.Dispose(); throw; }
            finally { dc.Target = old; }
        }

        // One small bordered header and a long body. Separate nested images.
        using var outlines = new StreamWriter(Path.Combine(dir, "outlines.csv"));
        outlines.WriteLine("font,glyph,count,omit,style,result,status,output,retry");
        foreach (string font in new[] { "Yu Gothic", "Meiryo" })
        foreach (char glyph in new[] { '響', '森', 'a' })
        foreach (int count in new[] { 200, 500, 800 })
        foreach (bool omit in new[] { false, true })
        {
            var e = new TextJustificationEffect();
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            using var good = draw("春夏", font, null, false);
            using var label = draw("説明", font, DecorationKind.Round, false);
            using var plain = draw(new string(glyph, count), font, null, omit);
            using var mixed = Compose((label,0,0),(plain,0,60));
            foreach (var (type, input) in new[]{ ("plain",plain), ("mixed",mixed) })
            {
                p.SetInput(good);
                p.Update(description);
                var previous = p.Output;
                p.SetInput(input);
                var result = "ok";
                try { p.Update(description); }
                catch (Exception ex) { result = $"{ex.GetType().Name} 0x{ex.HResult:X8}"; }
                var state = status(e);
                var output = ReferenceEquals(p.Output, input) ? "input" : ReferenceEquals(p.Output, previous) ? "old" : "new";
                p.SetInput(good);
                p.Update(description);
                outlines.WriteLine($"{font},{glyph},{count},{omit},{type},{result},{state},{output},{status(e)}");
            }
        }

        // Same-y branches separated in stream order by a longer, lower line.
        using var sequence = new StreamWriter(Path.Combine(dir, "order.csv"));
        sequence.WriteLine("mode,status,output,originalDx,finalDx,finalDy");
        using var a = draw("赤赤", "Meiryo", null, false);
        using var b = draw("黒黒黒黒黒黒", "Meiryo", null, false);
        using var c = draw("青青", "Meiryo", null, false);
        var dx = GlyphProbe.Read(c)[0].X + 120 - GlyphProbe.Read(a)[1].X;
        using var list = Compose((a,0,0),(b,0,72),(c,120,0));
        foreach (var mode in new[] { "longest", "fixed", "wrap-wide", "wrap-narrow" })
        {
            var e = new TextJustificationEffect();
            if (mode != "longest")
            {
                e.Mode = Mode.FixedWidth;
                e.Width.SetFirstValue(144);
            }
            if (mode.StartsWith("wrap"))
            {
                e.WrapBasis = WrapBasis.FixedWidth;
                e.WrapWidth.SetFirstValue(mode == "wrap-wide" ? 500 : 88);
            }
            using var p = e.CreateVideoEffect(new TestDevices(dc));
            p.SetInput(list);
            p.Update(description);
            if (ReferenceEquals(p.Output, list))
                sequence.WriteLine(FormattableString.Invariant($"{mode},{status(e)},input,{dx},{dx},0"));
            else
            {
                var output = GlyphProbe.Read(p.Output);
                sequence.WriteLine(FormattableString.Invariant($"{mode},{status(e)},new,{dx},{output[^2].X-output[1].X},{output[^2].Y-output[1].Y}"));
            }
        }
    }
}
