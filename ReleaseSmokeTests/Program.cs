using System.IO;
using System.Runtime.Loader;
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
AssemblyLoadContext.Default.Resolving += (_,name) => { var path=Path.Combine(dir,name.Name+".dll"); return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null; };
D3D11CreateDevice(IntPtr.Zero,DriverType.Warp,DeviceCreationFlags.BgraSupport,new[]{Vortice.Direct3D.FeatureLevel.Level_11_0},out ID3D11Device? d3d).CheckError();
using(d3d!) using(var dxgi=d3d!.QueryInterface<IDXGIDevice>()) using(var device=D2D1CreateDevice(dxgi,null)) using(var basic=device.CreateDeviceContext()) using(var dc=basic.QueryInterface<ID2D1DeviceContext6>()) {
 var timeline=new TimelineSourceDescription(new System.Drawing.Size(640,480),new YukkuriMovieMaker.Player.Video.FrameTime(0,30),new YukkuriMovieMaker.Player.Video.FrameTime(120,30),30,default,Guid.Empty,Array.Empty<ISceneInfo>());
 var time=new TimelineItemSourceDescription(timeline,0,120,0);
 var parameter=new JustificationParameter {Text="長い文章です\n短い行",Font="Yu Gothic"};
 using var source=parameter.CreateShapeSource(new TestDevices(dc));
 source.Update(time); var first=dc.GetImageLocalBounds(source.Output);
 parameter.FontSize.SetFirstValue(72);source.Update(time);var second=dc.GetImageLocalBounds(source.Output);
 if(second.Right<=first.Right) throw new Exception("font size did not change bounds");
 Console.WriteLine($"PASS Release ShapeSource and configuration change first={first} second={second}");
 foreach (var mode in new[]{Prototype.Mode.Normal,Prototype.Mode.LongestLine,Prototype.Mode.FixedWidth}) {
  parameter.Mode=mode; parameter.JustifyLast=false; parameter.Width.SetFirstValue(360); parameter.Text="日本語の長い文章\n短い行\n\n終わり";
  source.Update(time); var bounds=dc.GetImageLocalBounds(source.Output);
  Console.WriteLine($"NORMAL_CASE mode={mode} bounds={bounds}");
 }
 var jsonType=typeof(YukkuriMovieMaker.Plugin.Shape.IShapeParameter).Assembly.GetType("YukkuriMovieMaker.Json.Json")!;
 var encode=jsonType.GetMethods(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static).Single(m=>m.Name=="GetJsonText" && m.IsGenericMethodDefinition).MakeGenericMethod(typeof(JustificationParameter));
 var decode=jsonType.GetMethods(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static).Single(m=>m.Name=="LoadFromText" && m.IsGenericMethodDefinition).MakeGenericMethod(typeof(JustificationParameter));
 string data=(string)encode.Invoke(null,[parameter,null])!; var restored=(JustificationParameter)decode.Invoke(null,[data])!;
 using var restoredSource=restored.CreateShapeSource(new TestDevices(dc)); restoredSource.Update(time);
 var restoredBounds=dc.GetImageLocalBounds(restoredSource.Output); var currentBounds=dc.GetImageLocalBounds(source.Output);
 if(restoredBounds.Left!=currentBounds.Left || restoredBounds.Top!=currentBounds.Top || restoredBounds.Right!=currentBounds.Right || restoredBounds.Bottom!=currentBounds.Bottom) throw new Exception("synthetic JSON bounds mismatch");
 Console.WriteLine($"NORMAL_CASE synthetic-json bounds={restoredBounds}");
}
sealed class TestDevices(ID2D1DeviceContext6 context) : IGraphicsDevicesAndContext {
 public ID2D1DeviceContext6 DeviceContext => context;
 public D3DDevices D3D => throw new NotSupportedException(); public DXGIDevices DXGI => throw new NotSupportedException(); public D2DDevices D2D => throw new NotSupportedException(); public MFDevices MF => throw new NotSupportedException(); public CacheProvider CacheProvider => throw new NotSupportedException(); public IGraphicsDevicesAndContext CreateContext() => throw new NotSupportedException(); public void Dispose() { }
}
