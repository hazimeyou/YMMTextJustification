using YukkuriMovieMaker.Plugin;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using JustificationShape;
using Prototype;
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
var dir=Environment.GetEnvironmentVariable("YMM4_DIR") ?? throw new Exception("YMM4_DIR required");
AssemblyLoadContext.Default.Resolving += (_,name)=> File.Exists(Path.Combine(dir,name.Name+".dll")) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dir,name.Name+".dll")) : null;
Run(args.FirstOrDefault());
[MethodImpl(MethodImplOptions.NoInlining)]
static void Run(string? evidenceDirectory) {
 D3D11CreateDevice(IntPtr.Zero,DriverType.Warp,DeviceCreationFlags.BgraSupport,new[]{Vortice.Direct3D.FeatureLevel.Level_11_0},out ID3D11Device? d3d).CheckError();
 using(d3d!) using(var dxgi=d3d!.QueryInterface<IDXGIDevice>()) using(var device=D2D1CreateDevice(dxgi,null)) using(var basic=device.CreateDeviceContext()) using(var dc=basic.QueryInterface<ID2D1DeviceContext6>())
 using(var factory=DWriteCreateFactory<IDWriteFactory>()) {
 var timeline=new TimelineSourceDescription(new System.Drawing.Size(640,480),new YukkuriMovieMaker.Player.Video.FrameTime(0,30),new YukkuriMovieMaker.Player.Video.FrameTime(120,30),30,default,Guid.Empty,Array.Empty<ISceneInfo>());
 var time=new TimelineItemSourceDescription(timeline,0,120,0);
 var description=new EffectDescription(time,new DrawDescription(Vector3.Zero,Vector2.Zero,Vector2.One,Vector3.Zero,Matrix4x4.Identity,Vortice.Direct2D1.InterpolationMode.Linear,1,false,[]),0,1,0,1);
 int passed=0;
 void Check(bool condition,string name) {if(!condition) throw new Exception(name); Console.WriteLine("PASS "+name);passed++;}
 ID2D1CommandList Input(string value,string font="Yu Gothic",bool underline=false,bool colored=false) {
  using var format=factory.CreateTextFormat(font,FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,40);
  format.WordWrapping=WordWrapping.NoWrap;
  using var layout=factory.CreateTextLayout(value,format,1000,500);
  if(underline) layout.SetUnderline(true,new TextRange(0,value.Length));
  using var white=dc.CreateSolidColorBrush(new Color4(1,1,1,1));
  using var red=dc.CreateSolidColorBrush(new Color4(1,0,0,1));
  if(colored && value.Length>1) {layout.SetDrawingEffect(red,new TextRange(1,1));layout.SetFontFamilyName("Arial",new TextRange(1,1));}
  var image=dc.CreateCommandList(); using var previous=dc.Target;var transform=dc.Transform;
  try {dc.Target=image;dc.Transform=Matrix3x2.Identity;dc.BeginDraw();dc.DrawTextLayout(Vector2.Zero,layout,white);dc.EndDraw().CheckError();image.Close().CheckError();return image;}
  catch {image.Dispose();throw;} finally {dc.Target=previous;dc.Transform=transform;}
 }
 TextJustificationEffect Settings() {var e=new TextJustificationEffect{Mode=Mode.FixedWidth};e.Width.SetFirstValue(400);e.MaxSpacing.SetFirstValue(500);return e;}
 byte[] Pixels(ID2D1Image image) {
  const int w=640,h=300;
  using var target=dc.CreateBitmap(new SizeI(w,h),IntPtr.Zero,0,new BitmapProperties1(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm,Vortice.DCommon.AlphaMode.Premultiplied),96,96,BitmapOptions.Target));
  using var previous=dc.Target;var transform=dc.Transform;
  try {dc.Target=target;dc.Transform=Matrix3x2.Identity;dc.BeginDraw();dc.Clear(null);dc.DrawImage(image);dc.EndDraw().CheckError();}
  finally {dc.Target=previous;dc.Transform=transform;}
  using var cpu=dc.CreateBitmap(new SizeI(w,h),IntPtr.Zero,0,new BitmapProperties1(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm,Vortice.DCommon.AlphaMode.Premultiplied),96,96,BitmapOptions.CpuRead|BitmapOptions.CannotDraw));
  cpu.CopyFromBitmap(target).CheckError();var data=cpu.Map(MapOptions.Read);
  try {var pixels=new byte[w*h*4];for(int y=0;y<h;y++)System.Runtime.InteropServices.Marshal.Copy(data.Bits+y*(int)data.Pitch,pixels,y*w*4,w*4);return pixels;}
  finally {cpu.Unmap();}
 }
 using(var input=Input("ABCDE")) {
  var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  using var format=factory.CreateTextFormat("Yu Gothic",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,40);
  using var layout=factory.CreateTextLayout("ABCDE",format,1000,500);
  using(var spaced=layout.QueryInterface<IDWriteTextLayout1>()) spaced.SetCharacterSpacing(0,(400-layout.Metrics.WidthIncludingTrailingWhitespace)/4,0,new TextRange(0,4));
  using var reference=dc.CreateCommandList();using var brush=dc.CreateSolidColorBrush(new Color4(1,1,1,1));
  dc.Target=reference;dc.BeginDraw();dc.DrawTextLayout(Vector2.Zero,layout,brush);dc.EndDraw().CheckError();dc.Target=null;reference.Close().CheckError();
  Check(Pixels(reference).SequenceEqual(Pixels(processor.Output)),"pixels equal independent DirectWrite character-spacing reference");
 }
 foreach(var sample in new[]{"ABCDE\nAB","今日は晴れです\n海。","e\u0301AB\nか\u3099空","AB\r\n\r\nCD","A", ""}) {
  using var input=Input(sample);var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  var before=dc.GetImageLocalBounds(input);var after=dc.GetImageLocalBounds(processor.Output);
  Check(!effect.Label.Contains("未適用"),"glyph input accepted "+sample.Replace("\n","/"));
  Check(before.Equals(after) || (Math.Abs(before.Top-after.Top)<.01 && Math.Abs(before.Bottom-after.Bottom)<.01),"font size and line height unchanged");
  if(sample.StartsWith("ABCDE")) Check(after.Right>395 && after.Right<405,"fixed width 400 without glyph scaling");
 }
 using(var input=Input("ABCDE\nAB")) {
  var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);
  using var target=dc.CreateCommandList();dc.Target=target;dc.Transform=Matrix3x2.CreateTranslation(7,9);dc.AntialiasMode=AntialiasMode.Aliased;dc.SetTags(12,34);
  processor.Update(description);
  using(var restored=dc.Target) Check(restored?.NativePointer==target.NativePointer && dc.Transform==Matrix3x2.CreateTranslation(7,9) && dc.AntialiasMode==AntialiasMode.Aliased,"borrowed context target/transform/AA restored");
  dc.GetTags(out var t1,out var t2);Check(t1==12 && t2==34,"context tags restored");dc.Target=null;dc.Transform=Matrix3x2.Identity;
  var old=processor.Output.NativePointer;
  effect.Width.SetFirstValue(double.NaN);
  try {processor.Update(description);throw new Exception("NaN accepted");} catch(ArgumentException){}
  Check(processor.Output.NativePointer==old,"invalid width retains previous output");
  effect.Width.SetFirstValue(450);processor.Update(description);Check(dc.GetImageLocalBounds(processor.Output).Right>445,"redraw after failure");
  effect.Mode=Mode.Normal;processor.Update(description);Check(processor.Output.NativePointer==input.NativePointer,"normal mode is identity pass-through");
  effect.Mode=Mode.LongestLine;processor.Update(description);Check(dc.GetImageLocalBounds(processor.Output).Right<140,"longest line uses measured advances");
  effect.Mode=Mode.FirstLine;processor.Update(description);Check(dc.GetImageLocalBounds(processor.Output).Right<140,"first line mode");
  effect.Mode=Mode.FixedWidth;effect.MaxSpacing.SetFirstValue(0);processor.Update(description);Check(dc.GetImageLocalBounds(processor.Output).Equals(dc.GetImageLocalBounds(input)),"zero spacing limit preserves original bounds");
  processor.Dispose();processor.Dispose();Check(dc.GetImageLocalBounds(input).Right>0,"double disposal keeps borrowed input alive");
  try {processor.Update(description);throw new Exception("disposed update accepted");}catch(ObjectDisposedException){Console.WriteLine("PASS disposed update rejected");passed++;}
 }
 foreach(bool underline in new[]{false,true}) {
  using var input=Input("ABC",underline:underline,colored:!underline);var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  Check(underline ? processor.Output.NativePointer==input.NativePointer && effect.Label.Contains("未適用") : dc.GetImageLocalBounds(processor.Output).Right>395,underline?"unsupported underline keeps complete input":"mixed font and color runs reflow");
 }
 using(var input=Input("ABCD、EF。")) {
  var effect=Settings();effect.KeepPunctuation=true;using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  Check(effect.Label.Contains("適用済み") && dc.GetImageLocalBounds(processor.Output).Right>350,"punctuation spacing option renders");
 }
 using(var input=Input("AB")) using(var nested=dc.CreateCommandList()) {
  dc.Target=nested;dc.BeginDraw();dc.DrawImage(input);dc.EndDraw().CheckError();dc.Target=null;nested.Close().CheckError();
  var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(nested);processor.Update(description);
  Check(processor.Output.NativePointer==nested.NativePointer && effect.Label.Contains("未適用"),"nested image is unchanged, never guessed from pixels");
 }
 foreach(var font in new[]{"Yu Gothic","Arial","MS Mincho"}) {
  using var input=Input("ABC",font);var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  var a=dc.GetImageLocalBounds(input);var b=dc.GetImageLocalBounds(processor.Output);
  Check(a.Top==b.Top && a.Bottom==b.Bottom,"font change preserves each font's original size "+font);
 }
 var saved=Settings();saved.KeepPunctuation=true;saved.JustifyLast=false;saved.Mode=Mode.FirstLine;
 var api=typeof(TextJustificationEffect).BaseType!.Assembly.GetType("YukkuriMovieMaker.Json.Json")!;
 var encode=api.GetMethods().Single(m=>m.Name=="GetJsonText"&&m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationEffect));
 var decode=api.GetMethods().Single(m=>m.Name=="LoadFromText"&&m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationEffect));
 var restoredEffect=(TextJustificationEffect)decode.Invoke(null,[encode.Invoke(null,[saved,null])])!;
 Check(restoredEffect.Mode==saved.Mode && restoredEffect.KeepPunctuation && !restoredEffect.JustifyLast && restoredEffect.Width.GetFirstValue()==400,"public SDK synthetic JSON effect roundtrip");
 var shape=new JustificationParameter{KeepPunctuation=true,SegmentData=SegmentLayout.Read("","保存テスト").Save()};
 var shapeEncode=api.GetMethods().Single(m=>m.Name=="GetJsonText"&&m.IsGenericMethodDefinition).MakeGenericMethod(typeof(JustificationParameter));
 var shapeDecode=api.GetMethods().Single(m=>m.Name=="LoadFromText"&&m.IsGenericMethodDefinition).MakeGenericMethod(typeof(JustificationParameter));
 var shapeRestored=(JustificationParameter)shapeDecode.Invoke(null,[shapeEncode.Invoke(null,[shape,null])])!;
 Check(shapeRestored.KeepPunctuation && shapeRestored.SegmentData==shape.SegmentData,"shape JSON keeps new option and hidden group data");
 using(var input=Input("ABC")) {var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);for(int i=0;i<100;i++){effect.Width.SetFirstValue(300+i);processor.Update(description);} Check(dc.GetImageLocalBounds(processor.Output).Right>390,"100 updates keep context usable");processor.ClearInput();}
 using(var good=Input("ABC")) using(var foreignDevice=D2D1CreateDevice(dxgi,null)) using(var foreignBasic=foreignDevice.CreateDeviceContext())
 using(var foreign=foreignBasic.QueryInterface<ID2D1DeviceContext6>()) using(var bad=foreign.CreateCommandList())
 using(var format=factory.CreateTextFormat("Arial",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,40))
 using(var layout=factory.CreateTextLayout("ABC",format,500,200)) using(var brush=foreign.CreateSolidColorBrush(new Color4(1,1,1,1))) {
  foreign.Target=bad;foreign.BeginDraw();foreign.DrawTextLayout(Vector2.Zero,layout,brush);foreign.EndDraw().CheckError();foreign.Target=null;bad.Close().CheckError();
  var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(good);processor.Update(description);var old=processor.Output.NativePointer;
  using var sentinel=dc.CreateCommandList();dc.Target=sentinel;processor.SetInput(bad);
  bool failed=false;
  try {processor.Update(description);}catch(SharpGen.Runtime.SharpGenException ex){failed=true;Console.WriteLine($"OBS real EndDraw cross-resource-domain HRESULT=0x{ex.HResult:X8}");}
  using(var restored=dc.Target) Check(failed && old==processor.Output.NativePointer && restored?.NativePointer==sentinel.NativePointer,"real render failure retains old output and restores borrowed target");
  dc.Target=null;processor.SetInput(good);processor.Update(description);Check(effect.Label.Contains("適用済み"),"redraw after real Direct2D failure");
 }
 using(var fonts=factory.GetSystemFontCollection(false)) {
  if(!fonts.FindFamilyName("Arial",out int familyIndex)) throw new Exception("Arial missing");
  using var family=fonts.GetFontFamily(familyIndex);using var font=family.GetFirstMatchingFont(FontWeight.Normal,FontStretch.Normal,FontStyle.Normal);
  using var face=font.CreateFontFace();using var input=dc.CreateCommandList();using var brush=dc.CreateSolidColorBrush(new Color4(1,1,1,1));
  var map=System.Runtime.InteropServices.Marshal.AllocHGlobal(4);
  try {
   System.Runtime.InteropServices.Marshal.Copy(new short[]{0,1},0,map,2);
   var glyphs=new GlyphRun{FontFace=face,FontEmSize=40,Indices=face.GetGlyphIndices([65,66]),Advances=[30,30],Offsets=new GlyphOffset[2]};
   var text=new GlyphRunDescription{LocaleName="en-us",Text="AB",TextPosition=0,ClusterMap=map};
   dc.Target=input;dc.BeginDraw();dc.DrawGlyphRun(new(0,40),glyphs,text,brush,Vortice.DCommon.MeasuringMode.Natural);dc.EndDraw().CheckError();dc.Target=null;input.Close().CheckError();
   var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
   var before=face.AddRef();face.Release();
   for(int i=0;i<100;i++)processor.Update(description);
   var after=face.AddRef();face.Release();
   Check(before==after,$"callback font-face COM reference count stable after 100 updates ({before}->{after})");
  }finally {System.Runtime.InteropServices.Marshal.FreeHGlobal(map);}
 }
 if(evidenceDirectory is not null) {
  Directory.CreateDirectory(evidenceDirectory);
  using var input=Input("今日はとてもいい天気です\n春は桜、夏は海。\n秋には紅葉、冬には雪。");
  var effect=Settings();effect.Width.SetFirstValue(560);effect.KeepPunctuation=true;
  using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  void Save(string name,ID2D1Image image) {
   var bytes=Pixels(image);for(int i=3;i<bytes.Length;i+=4) bytes[i]=255;
   var bitmap=System.Windows.Media.Imaging.BitmapSource.Create(640,300,96,96,System.Windows.Media.PixelFormats.Bgra32,null,bytes,640*4);
   var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
   using var file=new FileStream(Path.Combine(evidenceDirectory,name),FileMode.CreateNew);encoder.Save(file);
  }
  Save("before.png",input);Save("justified-punctuation.png",processor.Output);
 }
 Console.WriteLine($"TOTAL {passed} passed 0 failed; YMM4 host acceptance NOT_RUN");
 }
}
sealed class TestDevices(ID2D1DeviceContext6 context) : IGraphicsDevicesAndContext {
 public ID2D1DeviceContext6 DeviceContext=>context;
 public D3DDevices D3D=>throw new NotSupportedException(); public DXGIDevices DXGI=>throw new NotSupportedException(); public D2DDevices D2D=>throw new NotSupportedException(); public MFDevices MF=>throw new NotSupportedException(); public CacheProvider CacheProvider=>throw new NotSupportedException(); public IGraphicsDevicesAndContext CreateContext()=>throw new NotSupportedException(); public void Dispose(){}
}
