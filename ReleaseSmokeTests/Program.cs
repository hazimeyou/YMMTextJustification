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
}
sealed class TestDevices(ID2D1DeviceContext6 context) : IGraphicsDevicesAndContext {
 public ID2D1DeviceContext6 DeviceContext => context;
 public D3DDevices D3D => throw new NotSupportedException(); public DXGIDevices DXGI => throw new NotSupportedException(); public D2DDevices D2D => throw new NotSupportedException(); public MFDevices MF => throw new NotSupportedException(); public CacheProvider CacheProvider => throw new NotSupportedException(); public IGraphicsDevicesAndContext CreateContext() => throw new NotSupportedException(); public void Dispose() { }
}
