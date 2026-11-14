using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.IO;
using JustificationShape;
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
AssemblyLoadContext.Default.Resolving += (_, name) => { var path=Path.Combine(dir,name.Name+".dll"); return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null; };
return Run();
[MethodImpl(MethodImplOptions.NoInlining)]
static int Run()
{
 D3D11CreateDevice(IntPtr.Zero, DriverType.Warp, DeviceCreationFlags.BgraSupport, new[] { Vortice.Direct3D.FeatureLevel.Level_11_0 }, out ID3D11Device? d3d).CheckError();
 if (d3d is null) throw new InvalidOperationException("D3D device was null");
 using (d3d)
 using (var dxgi=d3d.QueryInterface<IDXGIDevice>())
 using (var device=D2D1CreateDevice(dxgi, null))
 using (var basic=device.CreateDeviceContext())
 using (var dc=basic.QueryInterface<ID2D1DeviceContext6>())
 {
  var host=new TestDevices(dc);
  var parameter=new JustificationParameter();
  var timeline=new TimelineSourceDescription(new System.Drawing.Size(640,480),new YukkuriMovieMaker.Player.Video.FrameTime(0,30),new YukkuriMovieMaker.Player.Video.FrameTime(120,30),30,default,Guid.Empty,Array.Empty<ISceneInfo>());
  var time=new TimelineItemSourceDescription(timeline,0,120,0);
  using var previous=dc.CreateCommandList();
  dc.Target=previous;
  int fault=0;
  var source=new JustificationSource(host, parameter, context => {
   if(fault==1) throw new InvalidOperationException("injected after BeginDraw");
   if(fault==2) context.BeginDraw();
   if(fault==3) { context.BeginDraw(); throw new InvalidOperationException("injected primary"); }
  });
  void TargetIsPrevious(string where) {
   using var actual=dc.Target;
   if(actual?.NativePointer != previous.NativePointer) throw new Exception("Target mismatch: "+where);
   Console.WriteLine("PASS target restored "+where);
  }
  try { _=source.Output; throw new Exception("unexpected initial output"); } catch (InvalidOperationException) {Console.WriteLine("PASS initial output throws");}
  source.Update(time); TargetIsPrevious("normal");
  var firstOutput=source.Output;
  var first=firstOutput.NativePointer;
  source.Update(time); TargetIsPrevious("second update");
  if(source.Output.NativePointer==first) throw new Exception("output did not change");
  if(firstOutput.NativePointer != IntPtr.Zero) throw new Exception("previous wrapper was not disposed");
  Console.WriteLine("PASS previous source-owned output wrapper disposed on success");
  var old=source.Output.NativePointer;
  fault=1;
  try { source.Update(time); throw new Exception("injection not reached"); }
  catch (InvalidOperationException e) when (e.Message == "injected after BeginDraw") {Console.WriteLine("PASS after-BeginDraw exception propagated");}
  TargetIsPrevious("exception");
  if(source.Output.NativePointer!=old) throw new Exception("output changed on exception");
  fault=0; source.Update(time); TargetIsPrevious("after exception redraw");
  old=source.Output.NativePointer;
  fault=2;
  try { source.Update(time); throw new Exception("EndDraw error not detected"); }
  catch (SharpGen.Runtime.SharpGenException e) { Console.WriteLine($"PASS EndDraw failure propagated {e.ResultCode}"); }
  TargetIsPrevious("EndDraw failure");
  if(source.Output.NativePointer!=old) throw new Exception("output changed on EndDraw failure");
  fault=0; source.Update(time); TargetIsPrevious("after EndDraw failure redraw");
  old=source.Output.NativePointer; fault=3;
  try { source.Update(time); throw new Exception("combined failure not detected"); }
  catch (AggregateException e) when (e.InnerExceptions.Count==2 && e.InnerExceptions[0] is InvalidOperationException && e.InnerExceptions[1] is SharpGen.Runtime.SharpGenException) { Console.WriteLine("PASS original and cleanup errors preserved"); }
  TargetIsPrevious("combined failure");
  if(source.Output.NativePointer!=old) throw new Exception("output changed on combined failure");
  fault=0; source.Update(time); TargetIsPrevious("combined failure redraw");
  parameter.Text="مرحبا"; old=source.Output.NativePointer;
  try {source.Update(time); throw new Exception("RTL was not rejected");} catch(NotSupportedException) {Console.WriteLine("PASS pre-draw RTL rejection");}
  TargetIsPrevious("pre-draw exception");
  if(source.Output.NativePointer!=old) throw new Exception("output changed on pre-draw error");
  parameter.Text="日本語\n短い";
  var unused=new JustificationSource(host,parameter);
  unused.Dispose(); unused.Dispose(); Console.WriteLine("PASS initial dispose twice");
  var failed=new JustificationSource(host,parameter, _ => throw new InvalidOperationException("dispose test"));
  try {failed.Update(time); throw new Exception("fault not injected");} catch(InvalidOperationException e) when (e.Message == "dispose test") { }
  failed.Dispose(); failed.Dispose(); TargetIsPrevious("dispose after failure");
  Console.WriteLine("PASS dispose after failed update");
  var proc=System.Diagnostics.Process.GetCurrentProcess();
  for(int i=0;i<20;i++) source.Update(time);
  GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); proc.Refresh();
  long memory=proc.PrivateMemorySize64; int handles=proc.HandleCount;
  var watch=System.Diagnostics.Stopwatch.StartNew();
  for(int i=0;i<100;i++) source.Update(time);
  watch.Stop(); proc.Refresh();
  Console.WriteLine($"PASS 100 Source updates mean_ms={watch.Elapsed.TotalMilliseconds/100:F3} private_before={memory} private_after={proc.PrivateMemorySize64} handles_before={handles} handles_after={proc.HandleCount}");
  TargetIsPrevious("continuous");
  source.Dispose(); source.Dispose();
  try { _=source.Output; throw new Exception("output exists after dispose"); } catch(InvalidOperationException) {Console.WriteLine("PASS dispose twice and output cleared");}
  TargetIsPrevious("after Dispose");
  source.Update(time); Console.WriteLine("OBSERVATION Update after Dispose currently succeeds"); source.Dispose();
  dc.Target=null;
 }
 return 0;
}
sealed class TestDevices(ID2D1DeviceContext6 context) : IGraphicsDevicesAndContext
{
 public ID2D1DeviceContext6 DeviceContext => context;
 public D3DDevices D3D => throw new NotSupportedException();
 public DXGIDevices DXGI => throw new NotSupportedException();
 public D2DDevices D2D => throw new NotSupportedException();
 public MFDevices MF => throw new NotSupportedException();
 public CacheProvider CacheProvider => throw new NotSupportedException();
 public IGraphicsDevicesAndContext CreateContext() => throw new NotSupportedException();
 public void Dispose() { }
}
