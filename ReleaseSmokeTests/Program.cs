using System.IO;
using System.Runtime.Loader;
using YMMTextJustification;
using Vortice.Direct2D1;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin;
using static Vortice.Direct3D11.D3D11;
using static Vortice.Direct2D1.D2D1;
var dir=Environment.GetEnvironmentVariable("YMM4_DIR") ?? throw new InvalidOperationException("YMM4_DIR required");
AssemblyLoadContext.Default.Resolving += (_,name) => { var path=Path.Combine(dir,name.Name+".dll"); return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null; };
D3D11CreateDevice(IntPtr.Zero,DriverType.Warp,DeviceCreationFlags.BgraSupport,new[]{Vortice.Direct3D.FeatureLevel.Level_11_0},out ID3D11Device? d3d).CheckError();
using(d3d!) using(var dxgi=d3d!.QueryInterface<IDXGIDevice>()) using(var device=D2D1CreateDevice(dxgi,null)) using(var basic=device.CreateDeviceContext()) using(var dc=basic.QueryInterface<ID2D1DeviceContext6>()) {
 var timeline=new TimelineSourceDescription(new System.Drawing.Size(640,480),new YukkuriMovieMaker.Player.Video.FrameTime(0,30),new YukkuriMovieMaker.Player.Video.FrameTime(120,30),30,default,Guid.Empty,Array.Empty<ISceneInfo>());
 var time=new TimelineItemSourceDescription(timeline,0,120,0);
 TestUninitializedFontSettings(dc, time);
 var reportedTimeline=new TimelineSourceDescription(new System.Drawing.Size(640,480),new YukkuriMovieMaker.Player.Video.FrameTime(49,30),new YukkuriMovieMaker.Player.Video.FrameTime(300,30),30,default,Guid.Empty,Array.Empty<ISceneInfo>());
 TestUninitializedFontSettings(dc, new TimelineItemSourceDescription(reportedTimeline,0,300,0));
 var parameter=new TextJustificationShapeParameter {Text="長い文章です\n短い行",Font="Yu Gothic"};
 using var source=parameter.CreateShapeSource(new TestDevices(dc));
 source.Update(time); var first=dc.GetImageLocalBounds(source.Output);
 parameter.FontSize.SetFirstValue(72);source.Update(time);var second=dc.GetImageLocalBounds(source.Output);
 if(second.Right<=first.Right) throw new Exception("font size did not change bounds");
 Console.WriteLine($"PASS Release ShapeSource and configuration change first={first} second={second}");
 foreach (var mode in new[]{YMMTextJustification.Layout.Mode.Normal,YMMTextJustification.Layout.Mode.LongestLine,YMMTextJustification.Layout.Mode.FixedWidth}) {
  parameter.Mode=mode; parameter.JustifyLast=false; parameter.Width.SetFirstValue(360); parameter.Text="日本語の長い文章\n短い行\n\n終わり";
  source.Update(time); var bounds=dc.GetImageLocalBounds(source.Output);
  Console.WriteLine($"NORMAL_CASE mode={mode} bounds={bounds}");
 }
 var jsonType=typeof(YukkuriMovieMaker.Plugin.Shape.IShapeParameter).Assembly.GetType("YukkuriMovieMaker.Json.Json")!;
 var encode=jsonType.GetMethods(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static).Single(m=>m.Name=="GetJsonText" && m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationShapeParameter));
 var decode=jsonType.GetMethods(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static).Single(m=>m.Name=="LoadFromText" && m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationShapeParameter));
 string data=(string)encode.Invoke(null,[parameter,null])!; var restored=(TextJustificationShapeParameter)decode.Invoke(null,[data])!;
 using var restoredSource=restored.CreateShapeSource(new TestDevices(dc)); restoredSource.Update(time);
 var restoredBounds=dc.GetImageLocalBounds(restoredSource.Output); var currentBounds=dc.GetImageLocalBounds(source.Output);
 if(restoredBounds.Left!=currentBounds.Left || restoredBounds.Top!=currentBounds.Top || restoredBounds.Right!=currentBounds.Right || restoredBounds.Bottom!=currentBounds.Bottom) throw new Exception("synthetic JSON bounds mismatch");
 Console.WriteLine($"NORMAL_CASE synthetic-json bounds={restoredBounds}");
 parameter.Text = "AB";
 parameter.Mode = YMMTextJustification.Layout.Mode.FixedWidth;
 parameter.Width.SetFirstValue(300);
 parameter.JustifyLast = true;
 parameter.MaxSpacing.SetFirstValue(300);
 var groups = SegmentLayout.Read("", parameter.Text).SplitCharacters(0);
 parameter.SegmentData = groups.Save();
 source.Update(time);
 var automatic = dc.GetImageLocalBounds(source.Output);
 groups.Groups[1] = groups.Groups[1] with { X = 80, Y = 95, Rotation = 20, ScaleX = 1.8, ScaleY = 1.3, Color = 0xffff0000 };
 parameter.SegmentData = groups.Save();
 parameter.TextColor = System.Windows.Media.Colors.Cyan;
 var transform = dc.Transform;
 source.Update(time);
 var moved = dc.GetImageLocalBounds(source.Output);
 if (moved.Right <= automatic.Right + 30 || moved.Bottom <= automatic.Bottom + 50 || dc.Transform != transform)
    throw new Exception("Segment transformation or context restoration failed.");
 var committed = source.Output.NativePointer;
 parameter.SegmentData = "{";
 try { source.Update(time); throw new Exception("Invalid segment data accepted."); }
 catch (System.Text.Json.JsonException) { }
 if (source.Output.NativePointer != committed) throw new Exception("Failed update must retain output.");
 parameter.SegmentData = groups.Save();
 parameter.Width.SetFirstValue(380);
 source.Update(time);
 var adjusted = dc.GetImageLocalBounds(source.Output);
 if (adjusted.Right <= moved.Right + 40) throw new Exception("Automatic width change erased or ignored manual placement.");
 Console.WriteLine($"PASS R15 independent segment transforms, automatic width changes, target transform and failed update: {automatic} -> {moved} -> {adjusted}");
 var cyan = CountInk(dc, source.Output);
 parameter.TextColor = System.Windows.Media.Colors.Lime;
 source.Update(time);
 var lime = CountInk(dc, source.Output);
 if (cyan.Red == 0 || cyan.Inherited == 0 || cyan.Red != lime.Red ||
     lime.Inherited != 0 || lime.Green == 0)
    throw new Exception($"Segment colors did not inherit or override correctly: {cyan} -> {lime}");
 Console.WriteLine($"PASS R15 rendered override and inherited colors: {cyan} -> {lime}");
}
static void TestUninitializedFontSettings(ID2D1DeviceContext6 dc, TimelineItemSourceDescription time)
{
 var expected = new TextJustificationShapeParameter { Text = "初期化テスト", Font = "Yu Gothic" };
 using var expectedSource = expected.CreateShapeSource(new TestDevices(dc));
 expectedSource.Update(time);
 var expectedBounds = dc.GetImageLocalBounds(expectedSource.Output);
 foreach (string? font in new string?[] { null, "", "   " })
 {
  var parameter = new TextJustificationShapeParameter { Text = expected.Text, Font = font! };
  using var source = parameter.CreateShapeSource(new TestDevices(dc));
  source.Update(time);
  if (!dc.GetImageLocalBounds(source.Output).Equals(expectedBounds) || parameter.Font != font)
   throw new Exception("Uninitialized font did not use a non-destructive default.");
  parameter.FontSize.SetFirstValue(double.NaN);
  source.Update(time);
  if (!dc.GetImageLocalBounds(source.Output).Equals(expectedBounds) || !double.IsNaN(parameter.FontSize.GetFirstValue()))
   throw new Exception("Invalid font size did not use a non-destructive default.");
  parameter.Font = "Arial";
  parameter.FontSize.SetFirstValue(72);
  source.Update(time);
  if (dc.GetImageLocalBounds(source.Output).Equals(expectedBounds)) throw new Exception("Font settings did not recover.");
 }
 Console.WriteLine("PASS empty/null font and NaN size use defaults without rewriting inputs; edits recover");
}

static (int Red, int Inherited, int Green) CountInk(ID2D1DeviceContext6 dc, ID2D1Image image)
{
    const int width = 640, height = 480;
    var size = new Vortice.Mathematics.SizeI(width, height);
    var format = new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
    using var target = dc.CreateBitmap(size, IntPtr.Zero, 0, new BitmapProperties1(format, 96, 96, BitmapOptions.Target));
    using var pixels = dc.CreateBitmap(size, IntPtr.Zero, 0, new BitmapProperties1(format, 96, 96,
        BitmapOptions.CpuRead | BitmapOptions.CannotDraw));
    using var previous = dc.Target;
    try
    {
        dc.Target = target;
        dc.BeginDraw();
        dc.Clear(null);
        dc.DrawImage(image);
        dc.EndDraw().CheckError();
    }
    finally { dc.Target = previous; }

    pixels.CopyFromBitmap(target).CheckError();
    var mapped = pixels.Map(MapOptions.Read);
    try
    {
        int pitch = checked((int)mapped.Pitch);
        var buffer = new byte[pitch * height];
        System.Runtime.InteropServices.Marshal.Copy(mapped.Bits, buffer, 0, buffer.Length);
        int red = 0, cyan = 0, green = 0;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int i = y * pitch + x * 4;
            if (buffer[i + 3] < 160) continue;
            if (buffer[i + 2] >= 160 && buffer[i + 1] == 0 && buffer[i] == 0) red++;
            if (buffer[i + 2] == 0 && buffer[i + 1] >= 160 && buffer[i] >= 160) cyan++;
            if (buffer[i + 2] == 0 && buffer[i + 1] >= 160 && buffer[i] == 0) green++;
        }
        return (red, cyan, green);
    }
    finally { pixels.Unmap(); }
}
sealed class TestDevices(ID2D1DeviceContext6 context) : IGraphicsDevicesAndContext {
 public ID2D1DeviceContext6 DeviceContext => context;
 public D3DDevices D3D => throw new NotSupportedException(); public DXGIDevices DXGI => throw new NotSupportedException(); public D2DDevices D2D => throw new NotSupportedException(); public MFDevices MF => throw new NotSupportedException(); public CacheProvider CacheProvider => throw new NotSupportedException(); public IGraphicsDevicesAndContext CreateContext() => throw new NotSupportedException(); public void Dispose() { }
}
