using System.Diagnostics;
using Vortice.Direct2D1;
using Vortice.WIC;
using static Vortice.Direct2D1.D2D1;
using Color = Vortice.Mathematics.Color4;

using var wic = new IWICImagingFactory();
using var d2d = D2D1CreateFactory<ID2D1Factory>(FactoryType.SingleThreaded, DebugLevel.None);
using var bitmap = wic.CreateBitmap(64, 64, Vortice.WIC.PixelFormat.Format32bppPBGRA, BitmapCreateCacheOption.CacheOnLoad);
using var target = d2d.CreateWicBitmapRenderTarget(bitmap, new RenderTargetProperties());
target.BeginDraw();
target.BeginDraw();
var result = target.EndDraw();
Console.WriteLine($"DOUBLE_BEGIN EndDraw={result}");
try { result.CheckError(); throw new Exception("EndDraw failure was not surfaced"); }
catch (SharpGen.Runtime.SharpGenException e) { Console.WriteLine($"PASS EndDraw reports invalid draw state: {e.ResultCode}"); }

using var process = Process.GetCurrentProcess();
for (int i = 0; i < 50; i++) Draw();
GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
process.Refresh();
long baseline = process.PrivateMemorySize64;
int handles = process.HandleCount;
var stopwatch = Stopwatch.StartNew();
for (int i = 0; i < 500; i++) Draw();
stopwatch.Stop();
process.Refresh(); long during = process.PrivateMemorySize64; int duringHandles = process.HandleCount;
GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); process.Refresh();
Console.WriteLine($"PASS repeated_draw iterations=500 mean_ms={stopwatch.Elapsed.TotalMilliseconds / 500:F4} private_warm={baseline} private_end={during} private_gc={process.PrivateMemorySize64} handles_warm={handles} handles_end={duringHandles} handles_gc={process.HandleCount}");
void Draw()
{
    using var b = wic.CreateBitmap(64, 64, Vortice.WIC.PixelFormat.Format32bppPBGRA, BitmapCreateCacheOption.CacheOnLoad);
    using var t = d2d.CreateWicBitmapRenderTarget(b, new RenderTargetProperties());
    t.BeginDraw(); t.Clear(new Color(0, 0, 0, 0)); t.EndDraw().CheckError();
    byte[] pixels = new byte[64 * 64 * 4]; b.CopyPixels(64 * 4, pixels);
    if (pixels.Any(x => x != 0)) throw new Exception("transparent clear produced nonzero pixels");
}
Console.WriteLine("PASS transparent clear alpha and colour");
