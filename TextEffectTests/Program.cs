using YukkuriMovieMaker.Plugin;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using YMMTextJustification;
using YMMTextJustification.Layout;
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
 string Status(TextJustificationEffect effect)=>(string)typeof(TextJustificationEffect).GetField("Status",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(effect)!;
 int passed=0;
 int skippedGroups = 0, skippedChecks = 0;
 void Skip(string group, int count) {
  skippedGroups++;
  skippedChecks += count;
  Console.WriteLine($"SKIP optional {group}: font unavailable, checks={count}");
 }
 void Check(bool condition,string name) {if(!condition) throw new Exception(name); Console.WriteLine("PASS "+name);passed++;}
 ID2D1CommandList Input(string value,string font="Yu Gothic",bool underline=false,bool colored=false,bool metadataFree=false,float fontSize=40,FontWeight weight=FontWeight.Normal,FontStyle style=FontStyle.Normal) {
  using var format=factory.CreateTextFormat(font,weight,style,FontStretch.Normal,fontSize);
  format.WordWrapping=WordWrapping.NoWrap;
  using var layout=factory.CreateTextLayout(value,format,1000,500);
  if(underline) layout.SetUnderline(true,new TextRange(0,value.Length));
  using var white=dc.CreateSolidColorBrush(new Color4(1,1,1,1));
  using var red=dc.CreateSolidColorBrush(new Color4(1,0,0,1));
  if(colored && value.Length>1) {layout.SetDrawingEffect(red,new TextRange(1,1));layout.SetFontFamilyName("Arial",new TextRange(1,1));}
  var image=dc.CreateCommandList(); using var previous=dc.Target;var transform=dc.Transform;
  try {dc.Target=image;dc.Transform=Matrix3x2.Identity;dc.BeginDraw();if(metadataFree){using var renderer=new MetadataFreeRenderer(dc,white);layout.Draw(IntPtr.Zero,renderer,0,0);using var transparent=dc.CreateSolidColorBrush(new Color4(0,0,0,0));dc.FillRectangle(new Vortice.RawRectF(0,0,layout.Metrics.WidthIncludingTrailingWhitespace,layout.Metrics.Height),transparent);}else dc.DrawTextLayout(Vector2.Zero,layout,white);dc.EndDraw().CheckError();image.Close().CheckError();return image;}
  catch {image.Dispose();throw;} finally {dc.Target=previous;dc.Transform=transform;}
 }
 ID2D1CommandList DecoratedInput(string value,DecorationKind kind,float extra=0,bool separateLayers=true,string font="Meiryo",float size=34,TextAlignment alignment=TextAlignment.Leading,float layoutWidth=1000,float? referenceWidth=null,bool referencePunctuation=false,float? firstGap=null) {
  using var format=factory.CreateTextFormat(font,FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,size);format.WordWrapping=WordWrapping.NoWrap;
  format.TextAlignment=alignment;
  using var layout=factory.CreateTextLayout(value,format,layoutWidth,500);
  if(referenceWidth is float target) {
   int offset=0;
   foreach(var line in value.Split('\n')) {
    using var natural=factory.CreateTextLayout(line,format,layoutWidth,500);
    var boundaries=Enumerable.Range(0,Math.Max(0,line.Length-1)).Where(i=>!referencePunctuation || (!"、。，．！？!?：:；;".Contains(line[i]) && !"、。，．！？!?：:；;".Contains(line[i+1]))).ToArray();
    if(boundaries.Length>0 && target>natural.Metrics.WidthIncludingTrailingWhitespace) {
     using var spacing=layout.QueryInterface<IDWriteTextLayout1>();
     foreach(var boundary in boundaries)spacing.SetCharacterSpacing(0,(target-natural.Metrics.WidthIncludingTrailingWhitespace)/boundaries.Length,0,new TextRange(offset+boundary,1));
    }
    offset+=line.Length+1;
   }
  }
  if(firstGap is float gap) {using var spacing=layout.QueryInterface<IDWriteTextLayout1>();spacing.SetCharacterSpacing(0,gap,0,new TextRange(0,1));}
  if(extra!=0) {using var spacing=layout.QueryInterface<IDWriteTextLayout1>();spacing.SetCharacterSpacing(0,extra,0,new TextRange(0,value.Length-1));}
  using var geometryFactory=dc.Factory;using var foreground=dc.CreateSolidColorBrush(new Color4(1,1,1,1));
  bool thin=kind is DecorationKind.RoundThin or DecorationKind.SquareThin or DecorationKind.ShadowThin;
  using var border=dc.CreateSolidColorBrush(new Color4(.7f,.1f,.2f,thin?.4f:1));
  var image=dc.CreateCommandList();using var previous=dc.Target;var originalTransform=dc.Transform;
  using var background=dc.CreateCommandList();using var front=dc.CreateCommandList();
  try {
   if(separateLayers) {
    dc.Target=background;dc.Transform=Matrix3x2.Identity;dc.BeginDraw();using(var renderer=new DecoratedTextRenderer(dc,geometryFactory,foreground,border,kind,true,false))layout.Draw(IntPtr.Zero,renderer,10,10);dc.EndDraw().CheckError();background.Close().CheckError();
    dc.Target=front;dc.BeginDraw();using(var renderer=new DecoratedTextRenderer(dc,geometryFactory,foreground,border,kind,false,true))layout.Draw(IntPtr.Zero,renderer,10,10);dc.EndDraw().CheckError();front.Close().CheckError();
    dc.Target=image;dc.BeginDraw();dc.DrawImage(background);dc.DrawImage(front);dc.EndDraw().CheckError();
   } else {
    dc.Target=image;dc.Transform=Matrix3x2.Identity;dc.BeginDraw();using(var renderer=new DecoratedTextRenderer(dc,geometryFactory,foreground,border,kind,true,true))layout.Draw(IntPtr.Zero,renderer,10,10);dc.EndDraw().CheckError();
   }
   image.Close().CheckError();return image;
  }
  catch {image.Dispose();throw;}finally {dc.Target=previous;dc.Transform=originalTransform;}
 }
 TextJustificationEffect Settings() {var e=new TextJustificationEffect{Mode=Mode.FixedWidth};e.Width.SetFirstValue(400);e.MaxSpacing.SetFirstValue(500);return e;}
 byte[] Pixels(ID2D1Image image) => Raster(image, 300);
 byte[] Raster(ID2D1Image image, int h) {
  const int w=640;
  using var target=dc.CreateBitmap(new SizeI(w,h),IntPtr.Zero,0,new BitmapProperties1(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm,Vortice.DCommon.AlphaMode.Premultiplied),96,96,BitmapOptions.Target));
  using var previous=dc.Target;var transform=dc.Transform;
  try {dc.Target=target;dc.Transform=Matrix3x2.Identity;dc.BeginDraw();dc.Clear(null);dc.DrawImage(image);dc.EndDraw().CheckError();}
  finally {dc.Target=previous;dc.Transform=transform;}
  using var cpu=dc.CreateBitmap(new SizeI(w,h),IntPtr.Zero,0,new BitmapProperties1(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm,Vortice.DCommon.AlphaMode.Premultiplied),96,96,BitmapOptions.CpuRead|BitmapOptions.CannotDraw));
  cpu.CopyFromBitmap(target).CheckError();var data=cpu.Map(MapOptions.Read);
  try {var pixels=new byte[w*h*4];for(int y=0;y<h;y++)System.Runtime.InteropServices.Marshal.Copy(data.Bits+y*(int)data.Pitch,pixels,y*w*4,w*4);return pixels;}
  finally {cpu.Unmap();}
 }
 if (evidenceDirectory == "--profile" || evidenceDirectory?.StartsWith("--profile=", StringComparison.Ordinal) == true) {
  UpdateProfile.Run(evidenceDirectory.Split('=', 2).ElementAtOrDefault(1), dc, factory, description, Settings, Status,
      (text, font, omit) => Input(text, font, metadataFree: omit, fontSize: 24),
      (text, kind) => DecoratedInput(text, kind, size: 24), image => Raster(image, 760));
  return;
 }
 // Exercise the public processor with the host's locale, including failure paths.
 var oldCulture = Texts.Culture;
 try {
  ILocalizePlugin localizer = new Texts();
  using var source = Input("見出し AB\n例。");
  byte[]? baseline = null;
  foreach (var language in new[] { "ja-JP", "en-US" }) {
   localizer.SetCulture(System.Globalization.CultureInfo.GetCultureInfo(language));
   var effect = Settings();
   using var processor = effect.CreateVideoEffect(new TestDevices(dc));
   try { processor.Update(description); throw new Exception("Accepted missing input"); }
   catch (InvalidOperationException ex) {
    Check(ex.Message == (language == "ja-JP" ? "入力画像がありません。" : "No input image is available."),
        "localized missing input " + language);
   }
   processor.SetInput(source);
   processor.Update(description);
   var pixels = Pixels(processor.Output);
   baseline ??= pixels;
   Check(Status(effect).StartsWith("適用済み") && pixels.Any(p => p != 0) && pixels.SequenceEqual(baseline),
       "localized UI preserves justified pixels " + language);
   effect.WrapBasis = WrapBasis.FixedWidth;
   effect.WrapMargin.SetFirstValue(double.NaN);
   try { processor.Update(description); throw new Exception("Accepted NaN wrap margin"); }
   catch (ArgumentException ex) {
    Check(ex.Message == (language == "ja-JP" ? "折り返し幅または余白が無効です。" : "Invalid wrap width or margin.")
        && Pixels(processor.Output).SequenceEqual(baseline), "localized wrap error retains output " + language);
   }
  }
 } finally { Texts.Culture = oldCulture; }
 float Measure(string value, string font) {
  using var format = factory.CreateTextFormat(font, FontWeight.Normal, FontStyle.Normal, FontStretch.Normal, 40);
  using var layout = factory.CreateTextLayout(value, format, 1000, 500);
  return layout.Metrics.WidthIncludingTrailingWhitespace;
 }
 void CheckWrap(ID2D1CommandList original, ID2D1CommandList manual, TextJustificationEffect effect, string name) {
  var unwrapped = effect.WrapBasis;
  using var processor = effect.CreateVideoEffect(new TestDevices(dc));
  processor.SetInput(original);
  processor.Update(description);
  var actual = Pixels(processor.Output);
  var status = Status(effect);
  effect.WrapBasis = WrapBasis.None;
  processor.SetInput(manual);
  processor.Update(description);
  var expected = Pixels(processor.Output);
  // Moving existing glyphs can change subpixel antialiasing relative to reshaping with explicit newlines.
  long signal = 0, difference = 0;
  for (int i = 0; i < actual.Length; i++) {
   signal += expected[i];
   difference += Math.Abs(actual[i] - expected[i]);
  }
  double relativeDifference = (double)difference / signal;
  Check(status.Contains("適用済み") && relativeDifference < .12, $"{name}: {status}, relative pixel difference {relativeDifference:F4}");
  effect.WrapBasis = unwrapped;
 }
 foreach (var kind in Enum.GetValues<DecorationKind>()) {
  const string sample = "天気：くもり";
  using var raw = DecoratedInput(sample, kind, size:24);
  using var reference = DecoratedInput(sample, kind, size:24, firstGap:72);
  var anchor = AnchorTests.Sample();
  anchor.Width.SetFirstValue(400);
  using var test = anchor.CreateVideoEffect(new TestDevices(dc));
  test.SetInput(raw);
  test.Update(description);
  Check(Status(anchor).Contains("適用済み") && Pixels(reference).SequenceEqual(Pixels(test.Output)), "marker and decoration match DirectWrite spacing " + kind);
 }
 // The coordinate fixtures use full-em Japanese advances. A missing family can silently
 // resolve to a proportional fallback. Also exercise that original input without assuming em widths.
 string anchorFont;
 using (var fonts = factory.GetSystemFontCollection(false)) {
  anchorFont = fonts.FindFamilyName("Meiryo", out _) ? "Meiryo" : "Yu Gothic";
  if (!fonts.FindFamilyName(anchorFont, out _)) throw new Exception("No Japanese font for fixed-coordinate fixtures");
 }
 Console.WriteLine($"OBS full-em anchor fixture font={anchorFont}");
 foreach (var font in new[] { "Meiryo", "Arial" }) {
  using var raw = Input("あ、い：う。え", font, metadataFree: true, fontSize: 24);
  var natural = GlyphProbe.Read(raw);
  var anchor = Settings();
  anchor.Mode = Mode.Anchor;
  anchor.KeepPunctuation = true;
  anchor.RightSpacing = SideSpacing.Justify;
  using var test = anchor.CreateVideoEffect(new TestDevices(dc));
  test.SetInput(raw);
  test.Update(description);
  var actual = GlyphProbe.Read(test.Output);
  Console.WriteLine($"OBS punctuation requested={font} original X={string.Join(",", natural.Select(g => g.X))} output X={string.Join(",", actual.Select(g => g.X))}");
  Check(Status(anchor).Contains("適用済み") && natural.Length == 7 && actual.Length == 7 &&
      Math.Abs(actual[3].X - 200) <= .01 && actual.Zip(natural).All(pair =>
          pair.First.Id == pair.Second.Id && Math.Abs((pair.First.X - actual[3].X) - (pair.Second.X - natural[3].X)) <= .01),
      $"punctuation preserves every original relative position for {font}");
 }
 AnchorTests.Run(dc, description, (text, free, size) => Input(text, anchorFont, metadataFree: free, fontSize: size), Status, Check);
 SymbolTests.Run(dc, factory, description, (text, font, free) => Input(text, font, metadataFree: free, fontSize: 24),
     (text, font) => DecoratedInput(text, DecorationKind.Round, font: font, size: 24), Pixels, Status, Check, Skip);
 CacheTests.Run(dc, factory, description, Settings, Status,
     (text, font, bold) => Input(text, font, metadataFree: true, fontSize: 24,
         weight: bold ? FontWeight.Bold : FontWeight.Normal),
     kind => DecoratedInput("春夏秋冬", kind, size: 24), Pixels, Check);
 foreach (var metadataFree in new[] { false, true }) {
  using var input = Input("ABCDEFGHIJ\nXY", "Consolas", metadataFree: metadataFree);
  using var manual = Input("ABCD\nEFGH\nIJ\nXY", "Consolas", metadataFree: metadataFree);
  var effect = Settings();
  effect.Mode = Mode.Normal;
  effect.WrapBasis = WrapBasis.FixedWidth;
  effect.KeepWords = false;
  effect.WrapWidth.SetFirstValue(Measure("ABCD", "Consolas") + 1);
  CheckWrap(input, manual, effect, $"fixed-width wrapping preserves glyphs and moves the existing second line, metadataFree={metadataFree}");
  effect.Mode = Mode.FixedWidth;
  effect.Width.SetFirstValue(150);
  effect.JustifyLast = false;
  CheckWrap(input, manual, effect, $"wrapping precedes justification, metadataFree={metadataFree}");
 }
 using (var input = Input("あい、うえ", "Yu Gothic", metadataFree: true))
 using (var manual = Input("あ\nい、\nうえ", "Yu Gothic", metadataFree: true))
 using (var hanging = Input("あい、\nうえ", "Yu Gothic", metadataFree: true)) {
  var effect = Settings();
  effect.Mode = Mode.Normal;
  effect.WrapBasis = WrapBasis.FixedWidth;
  effect.WrapWidth.SetFirstValue(Measure("あい", "Yu Gothic") + 1);
  CheckWrap(input, manual, effect, "line-start kinsoku keeps the comma with the previous glyph");
  effect.HangPunctuation = true;
  CheckWrap(input, hanging, effect, "hanging punctuation stays at the end of the first line");
 }
 foreach (var kind in new[] { DecorationKind.Round, DecorationKind.Shadow }) {
  using var input = DecoratedInput("ABCDEFGHIJ", kind, font: "Consolas", size: 40);
  using var manual = DecoratedInput("ABCD\nEFGH\nIJ", kind, font: "Consolas", size: 40);
  var effect = Settings();
  effect.Mode = Mode.Normal;
  effect.WrapBasis = WrapBasis.FixedWidth;
  effect.KeepWords = false;
  effect.WrapWidth.SetFirstValue(Measure("ABCD", "Consolas") + 1);
  CheckWrap(input, manual, effect, $"wrapping relocates both foreground and {kind} decoration");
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
  Check(!Status(effect).Contains("未適用"),"glyph input accepted "+sample.Replace("\n","/"));
  Check(before.Equals(after) || (Math.Abs(before.Top-after.Top)<.01 && Math.Abs(before.Bottom-after.Bottom)<.01),
      $"font size and line height unchanged: {System.Text.Json.JsonSerializer.Serialize(sample)}");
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
 foreach(var kind in Enum.GetValues<DecorationKind>()) foreach(bool layers in new[]{false,true}) {
  const string value="ABCDE";
  using var input=DecoratedInput(value,kind,separateLayers:layers);
  var effect=Settings();effect.MaxSpacing.SetFirstValue(0);using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  Console.WriteLine("OBS decorated input "+kind+" layers="+layers+" status="+Status(effect));
  Check(Status(effect).Contains("適用済み") && Pixels(input).SequenceEqual(Pixels(processor.Output)),"decorated zero-spacing pixels unchanged "+kind+" layers="+layers);
  using var format=factory.CreateTextFormat("Meiryo",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,34);
  using var layout=factory.CreateTextLayout(value,format,1000,500);
  float extra=(400-layout.Metrics.WidthIncludingTrailingWhitespace)/(value.Length-1);
  using var reference=DecoratedInput(value,kind,extra,layers);
  effect.MaxSpacing.SetFirstValue(500);processor.Update(description);
  Check(Status(effect).Contains("適用済み") && Pixels(reference).SequenceEqual(Pixels(processor.Output)),"outline/shadow stays with independently spaced glyphs "+kind+" layers="+layers);
 }
 foreach(var alignment in new[]{TextAlignment.Center,TextAlignment.Trailing}) foreach(var mode in new[]{Mode.LongestLine,Mode.FixedWidth}) foreach(var kind in new[]{DecorationKind.Round,DecorationKind.Shadow}) {
  using var input=DecoratedInput("ABCDE\nAB",kind,alignment:alignment,layoutWidth:500);
  using var format=factory.CreateTextFormat("Meiryo",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,34);
  using var longest=factory.CreateTextLayout("ABCDE",format,1000,500);
  float target=mode==Mode.FixedWidth?400:longest.Metrics.WidthIncludingTrailingWhitespace;
  using var reference=DecoratedInput("ABCDE\nAB",kind,alignment:alignment,layoutWidth:500,referenceWidth:target);
  var effect=Settings();effect.Mode=mode;using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  Check(Pixels(reference).SequenceEqual(Pixels(processor.Output)),"decorated row anchor matches independent aligned layout "+alignment+" "+mode+" "+kind);
 }
 const string reportedTitle="このプラグインは映像エフェクトなので、\nテキストアイテムやボイスアイテムに付与できます";
 foreach(var alignment in new[]{TextAlignment.Leading,TextAlignment.Center,TextAlignment.Trailing}) foreach(var mode in new[]{Mode.LongestLine,Mode.FixedWidth}) {
  using var format=factory.CreateTextFormat("Noto Sans JP",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,70.8f);
  float naturalWidth=reportedTitle.Split('\n').Select(line=>{using var layout=factory.CreateTextLayout(line,format,2400,500);return layout.Metrics.WidthIncludingTrailingWhitespace;}).Max();
  float target=mode==Mode.FixedWidth?2000:naturalWidth;
  using var original=DecoratedInput(reportedTitle,DecorationKind.Round,font:"Noto Sans JP",size:70.8f,alignment:alignment,layoutWidth:2400);
  using var reference=DecoratedInput(reportedTitle,DecorationKind.Round,font:"Noto Sans JP",size:70.8f,alignment:alignment,layoutWidth:2400,referenceWidth:target,referencePunctuation:true);
  ID2D1CommandList PreviewScale(ID2D1Image image) {
   var list=dc.CreateCommandList();dc.Target=list;dc.BeginDraw();dc.Transform=Matrix3x2.CreateScale(.25f);dc.DrawImage(image);dc.EndDraw().CheckError();dc.Target=null;dc.Transform=Matrix3x2.Identity;list.Close().CheckError();return list;
  }
  using var scaled=PreviewScale(original);using var scaledReference=PreviewScale(reference);
  var effect=Settings();effect.Mode=mode;effect.Width.SetFirstValue(500);effect.MaxSpacing.SetFirstValue(200);effect.KeepPunctuation=true;
  using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(scaled);processor.Update(description);
  var expected=Pixels(scaledReference);var actual=Pixels(processor.Output);
  int maxDifference=expected.Zip(actual).Max(pair=>Math.Abs(pair.First-pair.Second));
  Console.WriteLine("OBS reported Noto 70.8px "+alignment+" "+mode+" maxChannelDifference="+maxDifference+" status="+Status(effect));
  Check(Status(effect).Contains("適用済み") && expected.SequenceEqual(actual),"reported title aligned with outline and punctuation "+alignment+" "+mode);
 }
 foreach(var font in new[]{"Meiryo","Noto Sans JP","Noto Serif JP"}) foreach(var kind in Enum.GetValues<DecorationKind>()) {
  using var input=DecoratedInput("今日は晴れです\n海。fi山",kind,font:font);
  var effect=Settings();effect.KeepPunctuation=true;effect.MaxSpacing.SetFirstValue(0);
  using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  Check(Status(effect).Contains("適用済み") && Pixels(input).SequenceEqual(Pixels(processor.Output)),"Japanese/ligature decoration pixel identity "+font+" "+kind);
  effect.MaxSpacing.SetFirstValue(500);processor.Update(description);
  Check(Status(effect).Contains("適用済み") && !Pixels(input).SequenceEqual(Pixels(processor.Output)),"Japanese/ligature decorated punctuation reflow "+font+" "+kind);
 }
 foreach(var kind in new[]{DecorationKind.Round,DecorationKind.SquareThin,DecorationKind.Shadow}) {
  using var input=DecoratedInput("ABCDE",kind);using var scaled=dc.CreateCommandList();
  dc.Target=scaled;dc.BeginDraw();dc.Transform=Matrix3x2.CreateScale(.75f,1.25f)*Matrix3x2.CreateTranslation(20,5);dc.DrawImage(input);dc.EndDraw().CheckError();dc.Target=null;dc.Transform=Matrix3x2.Identity;scaled.Close().CheckError();
  var effect=Settings();effect.MaxSpacing.SetFirstValue(0);using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(scaled);processor.Update(description);
  Check(Status(effect).Contains("適用済み") && Pixels(scaled).SequenceEqual(Pixels(processor.Output)),"scaled decorated input preserves zero-spacing pixels "+kind);
  effect.MaxSpacing.SetFirstValue(500);processor.Update(description);
  Check(Status(effect).Contains("適用済み") && !Pixels(scaled).SequenceEqual(Pixels(processor.Output)),"scaled decoration follows reflow "+kind);
  using var referenceFormat=factory.CreateTextFormat("Meiryo",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,34);
  using var referenceLayout=factory.CreateTextLayout("ABCDE",referenceFormat,1000,500);
  float localExtra=(400/.75f-referenceLayout.Metrics.WidthIncludingTrailingWhitespace)/4;
  using var localReference=DecoratedInput("ABCDE",kind,localExtra);using var scaledReference=dc.CreateCommandList();
  dc.Target=scaledReference;dc.BeginDraw();dc.Transform=Matrix3x2.CreateScale(.75f,1.25f)*Matrix3x2.CreateTranslation(20,5);dc.DrawImage(localReference);dc.EndDraw().CheckError();dc.Target=null;dc.Transform=Matrix3x2.Identity;scaledReference.Close().CheckError();
  Check(Pixels(scaledReference).SequenceEqual(Pixels(processor.Output)),"scaled outline/shadow pixels match independent spacing reference "+kind);
  for(int i=0;i<100;i++){effect.Width.SetFirstValue(350+i);processor.Update(description);}
  using(var target=dc.Target)Check(target is null && Status(effect).Contains("適用済み"),"100 decorated redraws keep borrowed context usable "+kind);
 }
 {
  using var fonts=factory.GetSystemFontCollection(false);fonts.FindFamilyName("Arial",out int index);using var family=fonts.GetFontFamily(index);using var font=family.GetFirstMatchingFont(FontWeight.Normal,FontStretch.Normal,FontStyle.Normal);using var face=font.CreateFontFace();
  using var format=factory.CreateTextFormat("Arial",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,34);using var layout=factory.CreateTextLayout("A",format,1000,200);
  float advance=layout.Metrics.WidthIncludingTrailingWhitespace;
  var run=new GlyphRun{FontFace=face,FontEmSize=34,Indices=face.GetGlyphIndices(new[]{65}),Advances=new[]{advance},Offsets=new GlyphOffset[1]};
  using var geometryFactory=dc.Factory;using var path=geometryFactory.CreatePathGeometry();using(var sink=path.Open()){face.GetGlyphRunOutline(34,run.Indices,run.Advances,run.Offsets,false,false,sink);sink.Close();}
  using var input=dc.CreateCommandList();using var white=dc.CreateSolidColorBrush(new Color4(1,1,1,1));
  using var ambiguous=geometryFactory.CreateTransformedGeometry(path,Matrix3x2.CreateTranslation(10+advance/2,50));
  dc.Target=input;dc.BeginDraw();dc.DrawGeometry(ambiguous,white,3);dc.DrawGlyphRun(new Vector2(10,50),run,white);dc.DrawGlyphRun(new Vector2(10+advance,50),run,white);dc.EndDraw().CheckError();dc.Target=null;input.Close().CheckError();
  var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  Check(processor.Output.NativePointer==input.NativePointer && Status(effect).Contains("曖昧"),"equidistant identical glyph paths are not assigned to the wrong character");
 }
 foreach(bool underline in new[]{false,true}) {
  using var input=Input("ABC",underline:underline,colored:!underline);var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  Check(underline ? processor.Output.NativePointer==input.NativePointer && Status(effect).Contains("未適用") : dc.GetImageLocalBounds(processor.Output).Right>395,underline?"unsupported underline keeps complete input":"mixed font and color runs reflow");
 }
 using(var input=Input("ABCD、EF。")) {
  var effect=Settings();effect.KeepPunctuation=true;using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  Check(Status(effect).Contains("適用済み") && dc.GetImageLocalBounds(processor.Output).Right>350,"punctuation spacing option renders");
 }
 using(var input=Input("AB")) using(var nested=dc.CreateCommandList()) {
  dc.Target=nested;dc.BeginDraw();dc.DrawImage(input);dc.EndDraw().CheckError();dc.Target=null;nested.Close().CheckError();
  var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(nested);processor.Update(description);
  Check(processor.Output.NativePointer!=nested.NativePointer && Status(effect).Contains("適用済み") && dc.GetImageLocalBounds(processor.Output).Right>395,"nested glyph command list is reflowed");
 }
 foreach(var value in new[]{"今日はとてもいい天気です\n短い行","春は桜、夏は海。\n秋には紅葉、冬には雪。","ASCII 123\nAB"}) {
  using var plain=Input(value,metadataFree:true);using var nested=dc.CreateCommandList();
  dc.Target=nested;dc.BeginDraw();dc.Clear(null);dc.DrawImage(plain,new Vector2(20,10));dc.EndDraw().CheckError();dc.Target=null;nested.Close().CheckError();
  var effect=Settings();effect.Width.SetFirstValue(600);effect.KeepPunctuation=true;using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(nested);processor.Update(description);
  var original=dc.GetImageLocalBounds(nested);var changed=dc.GetImageLocalBounds(processor.Output);
  Check(Status(effect).Contains("字形ベース") && changed.Right>590 && changed.Top==original.Top && changed.Bottom==original.Bottom,
      $"native-format nested glyphs without text metadata reflow, size unchanged: {value.Replace('\n','/')}");
 }
 using(var text=Input("今日はとてもいい天気です\n青い空に白い雲が浮かんでいます\n窓を開けると、涼しい風が入ってきました\n少し散歩に出かけよう",font:"Meiryo",metadataFree:true,fontSize:34))
 using(var empty=dc.CreateCommandList()) using(var composed=dc.CreateCommandList()) using(var transparent=dc.CreateSolidColorBrush(new Color4(0,0,0,0))) {
  dc.Target=empty;dc.BeginDraw();dc.Clear(null);dc.EndDraw().CheckError();dc.Target=null;empty.Close().CheckError();
  dc.Target=composed;dc.BeginDraw();dc.DrawImage(empty);dc.DrawImage(text);dc.FillRectangle(new Vortice.RawRectF(0,0,1000,250),transparent);dc.EndDraw().CheckError();dc.Target=null;composed.Close().CheckError();
  var effect=Settings();effect.Mode=Mode.LongestLine;effect.KeepPunctuation=true;using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(composed);processor.Update(description);
  Check(Status(effect).Contains("字形ベース") && !Pixels(composed).SequenceEqual(Pixels(processor.Output)),"reported Meiryo 34px plain text: composed lists, no text metadata, transparent bounds, longest-line spacing; status="+Status(effect));
 }
 using(var input=Input("ABC",metadataFree:true)) using(var nested=dc.CreateCommandList()) {
  dc.Target=nested;dc.BeginDraw();dc.DrawImage(input,new Vector2(15,5));dc.EndDraw().CheckError();dc.Target=null;nested.Close().CheckError();
  var effect=Settings();effect.MaxSpacing.SetFirstValue(0);using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(nested);processor.Update(description);
  Check(Pixels(nested).SequenceEqual(Pixels(processor.Output)),"flattened translated native-format image has identical pixels at zero spacing");
 }
 using(var first=Input("海。\n山、空",metadataFree:true)) using(var nested=dc.CreateCommandList()) {
  dc.Target=nested;dc.BeginDraw();dc.Transform=Matrix3x2.CreateScale(.75f)*Matrix3x2.CreateTranslation(10,15);dc.DrawImage(first);dc.EndDraw().CheckError();dc.Target=null;dc.Transform=Matrix3x2.Identity;nested.Close().CheckError();
  var effect=Settings();effect.MaxSpacing.SetFirstValue(0);using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(nested);processor.Update(description);
  Check(Status(effect).Contains("適用済み") && Pixels(nested).SequenceEqual(Pixels(processor.Output)),"nested scale and draw state preserved at zero spacing");
  effect.MaxSpacing.SetFirstValue(500);processor.Update(description);Check(dc.GetImageLocalBounds(processor.Output).Right>400,"fixed width accounts for nested scale");
 }
 const string reportedFilenameText="今後はバージョンをファイル名に付けず、\n`YMMTextJustification.ymme` に固定します。\n内部のバージョン情報は維持し、\n生成処理とCIを合わせます。";
 using(var input=Input(reportedFilenameText,"Meiryo",metadataFree:true,fontSize:34)) {
  var effect=Settings();effect.Mode=Mode.LongestLine;using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  Console.WriteLine("OBS exact reported Meiryo filename text status="+Status(effect));
  Check(Status(effect).Contains("適用済み"),"reported Meiryo 34px filename text without metadata");
 }
 foreach(var font in new[]{"Meiryo","Yu Gothic","Noto Sans JP","Noto Serif JP","Arial","Times New Roman"}) {
  foreach(var sample in new[]{reportedFilenameText,"office affinity file flower staff\nfi fl ff ffi ffl st \uFB00\uFB01\uFB02\uFB03\uFB04\uFB05\uFB06、。"}) {
   using var input=Input(sample,font,metadataFree:true,fontSize:34);
   using var metadata=Input(sample,font,fontSize:34);
   var effect=Settings();effect.Mode=Mode.LongestLine;effect.KeepPunctuation=true;
   var referenceEffect=Settings();referenceEffect.Mode=Mode.LongestLine;referenceEffect.KeepPunctuation=true;
   using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);
   using var referenceProcessor=referenceEffect.CreateVideoEffect(new TestDevices(dc));referenceProcessor.SetInput(metadata);
   effect.MaxSpacing.SetFirstValue(0);processor.Update(description);
   string fixture = sample == reportedFilenameText ? "filename" : "ligatures";
   Check(Status(effect).Contains("適用済み") && Pixels(input).SequenceEqual(Pixels(processor.Output)),$"metadata-free Latin ligatures preserve original pixels at zero spacing: {font} {fixture}");
   effect.MaxSpacing.SetFirstValue(500);processor.Update(description);referenceProcessor.Update(description);
   Check(Status(effect).Contains("適用済み") && Pixels(referenceProcessor.Output).SequenceEqual(Pixels(processor.Output)),$"metadata-free ligatures match native cluster metadata without splitting: {font} {fixture}");
  }
 }
 foreach(var font in new[]{"Noto Sans JP","Noto Serif JP","Meiryo","Yu Gothic"}) {
  using var input=Input("別に変えなくてもいい。\n変えられるっぽいから変えてみたけれど変えなくても別に良い。\nでも解説している種類ごとうまい具合に分けられたら\nちょっとだけ見栄えが良くなりそうだよね。",font,metadataFree:true);
  var effect=Settings();effect.Mode=Mode.LongestLine;using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  Console.WriteLine("OBS reported text font="+font+" status="+Status(effect));
  Check(Status(effect).Contains("適用済み"),"metadata-free reported Japanese text "+font);
 }
 const string screenshotFirstLine = "ゆっくりMovieMaker4とは、饅頭遣いさんが開発している、ゆっくり実況プレイ動画用の動画編集ソフトです。";
 using (var fonts = factory.GetSystemFontCollection(false))
 {
  foreach (string font in new[] { "Noto Sans JP", "DotGothic16", "RocknRoll One" })
  {
   if (!fonts.FindFamilyName(font, out _))
   {
    Skip($"screenshot text {font}", 4); // two wave characters, each with zero and nonzero spacing
    continue;
   }

   foreach (char wave in new[] { '～', '〜' })
   {
    var text = screenshotFirstLine + "\nあいうえお　あいうえお　あいうえお\nあああ" + new string(wave, 7) + "。";
    using var input = Input(text, font, metadataFree: true, fontSize: 18);
    using var reference = Input(text, font, fontSize: 18);
    var effect = Settings();
    effect.Mode = Mode.LongestLine;
    effect.KeepPunctuation = true;
    using var processor = effect.CreateVideoEffect(new TestDevices(dc));
    using var referenceProcessor = effect.CreateVideoEffect(new TestDevices(dc));
    processor.SetInput(input);
    effect.MaxSpacing.SetFirstValue(0);
    processor.Update(description);
    Check(Status(effect).Contains("字形ベース") && Pixels(input).SequenceEqual(Pixels(processor.Output)),
        $"{font} U+{(int)wave:X4} preserves glyphs at zero spacing: {Status(effect)}");
    effect.MaxSpacing.SetFirstValue(500);
    processor.Update(description);
    var status = Status(effect);
    referenceProcessor.SetInput(reference);
    referenceProcessor.Update(description);
    var output = Pixels(processor.Output);
    Check(status.Contains("字形ベース") && !Pixels(input).SequenceEqual(output) &&
        Pixels(referenceProcessor.Output).SequenceEqual(output),
        $"{font} U+{(int)wave:X4} matches text metadata after reflow: {status}");
   }
  }
 }
 foreach(var unsupported in new[]{"e\u0301","कर्म"}) {
  using var input=Input(unsupported,metadataFree:true);var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  Check(processor.Output.NativePointer==input.NativePointer && Status(effect).Contains("未適用"),$"unknown metadata-free glyphs are not split or guessed: {unsupported}");
 }
 using(var input=Input("ABC")) using(var cropped=dc.CreateCommandList()) {
  dc.Target=cropped;dc.BeginDraw();dc.DrawImage(input,Vector2.Zero,new Vortice.RawRectF(0,0,30,50),Vortice.Direct2D1.InterpolationMode.Linear,CompositeMode.SourceOver);dc.EndDraw().CheckError();dc.Target=null;cropped.Close().CheckError();
  var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(cropped);processor.Update(description);
  Check(processor.Output.NativePointer==cropped.NativePointer && Status(effect).Contains("未適用"),"explicit nonempty crop keeps original input");
 }
 using(var input=Input("ABC")) using(var cropped=dc.CreateCommandList()) {
  dc.Target=cropped;dc.BeginDraw();dc.DrawImage(input,Vector2.Zero,new Vortice.RawRectF(),Vortice.Direct2D1.InterpolationMode.Linear,CompositeMode.SourceOver);dc.EndDraw().CheckError();dc.Target=null;cropped.Close().CheckError();
  var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(cropped);processor.Update(description);
  Check(processor.Output.NativePointer==cropped.NativePointer,"empty clipped source never reveals hidden glyphs");
 }
 using(var input=Input("ABC")) {
  var lists=new List<ID2D1CommandList>();
  try {
   ID2D1Image current=input;
   for(int i=0;i<10;i++){var list=dc.CreateCommandList();lists.Add(list);dc.Target=list;dc.BeginDraw();dc.DrawImage(current);dc.EndDraw().CheckError();dc.Target=null;list.Close().CheckError();current=list;}
   var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(current);processor.Update(description);
   Check(processor.Output.NativePointer==current.NativePointer && Status(effect).Contains("上限"),"deep nested images stop at bounded traversal");
  }finally {foreach(var list in lists)list.Dispose();}
 }
 using(var visible=Input("VISIBLE")) using(var hidden=Input("HIDDEN")) using(var transparent=dc.CreateSolidColorBrush(new Color4(0,0,0,0)))
 using(var format=factory.CreateTextFormat("Arial",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,40)) using(var layout=factory.CreateTextLayout("VISIBLE",format,500,200))
 using(var white=dc.CreateSolidColorBrush(new Color4(1,1,1,1))) {
  foreach(var scenario in new[]{"mixed-zero-crop","parent-transparent-bounds","direct-parent","clear-only-sibling","multiple-visible-images","copy-erase"}) {
   using var composed=dc.CreateCommandList();using var empty=dc.CreateCommandList();
   dc.Target=empty;dc.BeginDraw();dc.Clear(null);dc.EndDraw().CheckError();dc.Target=null;empty.Close().CheckError();
   dc.Target=composed;dc.BeginDraw();
   if(scenario=="mixed-zero-crop"||scenario=="multiple-visible-images")dc.DrawImage(visible);
   if(scenario=="parent-transparent-bounds")dc.FillRectangle(new Vortice.RawRectF(0,0,500,250),transparent);
   if(scenario=="direct-parent"||scenario=="copy-erase")dc.DrawTextLayout(Vector2.Zero,layout,white);
   if(scenario=="clear-only-sibling")dc.DrawImage(empty);
   if(scenario=="multiple-visible-images")dc.DrawImage(hidden,new Vector2(0,100));
   else if(scenario=="copy-erase") {dc.PrimitiveBlend=PrimitiveBlend.Copy;dc.FillRectangle(new Vortice.RawRectF(-100,-100,1000,1000),transparent);dc.PrimitiveBlend=PrimitiveBlend.SourceOver;}
   else dc.DrawImage(hidden,new Vector2(0,100),new Vortice.RawRectF(),Vortice.Direct2D1.InterpolationMode.Linear,CompositeMode.SourceOver);
   dc.EndDraw().CheckError();dc.Target=null;composed.Close().CheckError();
   var effect=Settings();effect.MaxSpacing.SetFirstValue(0);using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(composed);processor.Update(description);
   bool visibleGlyphs=scenario is "multiple-visible-images" or "mixed-zero-crop" or "direct-parent";
   Check(Pixels(composed).SequenceEqual(Pixels(processor.Output)) && (visibleGlyphs ? Status(effect).Contains("適用済み") : processor.Output.NativePointer==composed.NativePointer),"preserve clipped or erased pixels: "+scenario);
   if(scenario=="mixed-zero-crop") {
    var referenceEffect=Settings();using var referenceProcessor=referenceEffect.CreateVideoEffect(new TestDevices(dc));referenceProcessor.SetInput(visible);referenceProcessor.Update(description);
    effect.MaxSpacing.SetFirstValue(500);processor.Update(description);
    Check(Status(effect).Contains("適用済み") && Pixels(referenceProcessor.Output).SequenceEqual(Pixels(processor.Output)),"empty cropped glyphs are excluded from layout while visible siblings reflow");
   }
  }
 }
 using(var first=Input("ABCDE",metadataFree:true)) using(var second=Input("AB",metadataFree:true)) using(var nested=dc.CreateCommandList()) using(var transparent=dc.CreateSolidColorBrush(new Color4(0,0,0,0))) {
  dc.Target=nested;dc.BeginDraw();dc.DrawImage(first);dc.DrawImage(second,new Vector2(0,100));dc.FillRectangle(new Vortice.RawRectF(0,0,500,180),transparent);dc.EndDraw().CheckError();dc.Target=null;nested.Close().CheckError();
  var effect=Settings();effect.MaxSpacing.SetFirstValue(0);using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(nested);processor.Update(description);
  Check(Status(effect).Contains("適用済み") && Pixels(nested).SequenceEqual(Pixels(processor.Output)),"native null image rectangles preserve multiple visible branches and parent transparent bounds");
  effect.MaxSpacing.SetFirstValue(500);processor.Update(description);
  Check(Status(effect).Contains("適用済み") && !Pixels(nested).SequenceEqual(Pixels(processor.Output)),"multiple visible branches reflow instead of unsupported nested composition");
 }
 foreach(var font in new[]{"Yu Gothic","Arial","MS Mincho"}) {
  using var input=Input("ABC",font);var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  var a=dc.GetImageLocalBounds(input);var b=dc.GetImageLocalBounds(processor.Output);
  Check(a.Top==b.Top && a.Bottom==b.Bottom,"font change preserves each font's original size "+font);
 }
 var changingFontEffect=Settings();
 using(var changingFontProcessor=changingFontEffect.CreateVideoEffect(new TestDevices(dc))) {
  foreach(var (font,weight,style) in new[]{("Arial",FontWeight.Normal,FontStyle.Normal),("Arial",FontWeight.Bold,FontStyle.Normal),("Arial",FontWeight.Normal,FontStyle.Italic),("Yu Gothic",FontWeight.Medium,FontStyle.Normal)}) {
   using var input=Input("ABCDE",font,metadataFree:true,weight:weight,style:style);
   changingFontProcessor.SetInput(input);changingFontEffect.MaxSpacing.SetFirstValue(0);changingFontProcessor.Update(description);
   Check(Status(changingFontEffect).Contains("適用済み") && Pixels(input).SequenceEqual(Pixels(changingFontProcessor.Output)),"same processor preserves newly selected font at zero spacing: "+font+" "+weight+" "+style);
   changingFontEffect.MaxSpacing.SetFirstValue(500);changingFontProcessor.Update(description);
   var before=dc.GetImageLocalBounds(input);var after=dc.GetImageLocalBounds(changingFontProcessor.Output);
   Check(Status(changingFontEffect).Contains("適用済み") && after.Right>before.Right+50 && before.Top==after.Top && before.Bottom==after.Bottom && !Pixels(input).SequenceEqual(Pixels(changingFontProcessor.Output)),"same processor reflows new font without replacing its face or size: "+font+" "+weight+" "+style);
  }
 }
 using(var drawingFactory=dc.Factory) using(var geometry=drawingFactory.CreateRectangleGeometry(new Vortice.RawRectF(0,0,30,20)))
 using(var brush=dc.CreateSolidColorBrush(new Color4(1,1,1,1))) using(var text=Input("ABC")) {
  foreach(var decoration in new[]{"line","rectangle","geometry","filled-geometry","clip"}) {
   using var image=dc.CreateCommandList();using var previous=dc.Target;
   try {
    dc.Target=image;dc.BeginDraw();dc.DrawImage(text);
    switch(decoration) {
     case "line": dc.DrawLine(new Vector2(0,55),new Vector2(90,55),brush,2);break;
     case "rectangle":dc.DrawRectangle(new Vortice.RawRectF(0,0,100,60),brush,2);break;
     case "geometry":dc.DrawGeometry(geometry,brush,2);break;
     case "filled-geometry":dc.FillGeometry(geometry,brush);break;
     case "clip":dc.PushAxisAlignedClip(new Vortice.RawRectF(0,0,100,60),AntialiasMode.Aliased);dc.PopAxisAlignedClip();break;
    }
    dc.EndDraw().CheckError();
   }finally{dc.Target=previous;}
   image.Close().CheckError();
   var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(image);processor.Update(description);
   Check(Status(effect).Contains("未適用") && processor.Output.NativePointer==image.NativePointer && Pixels(image).SequenceEqual(Pixels(processor.Output)),"native command ABI preserves unsupported input: "+decoration);
  }
 }
 var saved=Settings();saved.KeepPunctuation=true;saved.JustifyLast=false;saved.Mode=Mode.FirstLine;
 var api=typeof(TextJustificationEffect).BaseType!.Assembly.GetType("YukkuriMovieMaker.Json.Json")!;
 var encode=api.GetMethods().Single(m=>m.Name=="GetJsonText"&&m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationEffect));
 var decode=api.GetMethods().Single(m=>m.Name=="LoadFromText"&&m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationEffect));
 var restoredEffect=(TextJustificationEffect)decode.Invoke(null,[encode.Invoke(null,[saved,null])])!;
 Check(restoredEffect.Mode==saved.Mode && restoredEffect.KeepPunctuation && !restoredEffect.JustifyLast && restoredEffect.Width.GetFirstValue()==400,"public SDK synthetic JSON effect roundtrip");
 using(var input=Input("ABCDE\nAB\nABC")) {
  using var original=saved.CreateVideoEffect(new TestDevices(dc));using var restored=restoredEffect.CreateVideoEffect(new TestDevices(dc));
  original.SetInput(input);restored.SetInput(input);original.Update(description);restored.Update(description);
  Check(Pixels(original.Output).SequenceEqual(Pixels(restored.Output)),"SDK JSON restored effect produces identical rendered pixels");
 }
 {
  var moving=AnchorTests.Sample();
  moving.Mode=Mode.Anchor;
  var keys=new KeyFrames();
  moving.SetKeyFrames(keys);
  keys.Insert(60);
  moving.SetAnimationParameters(120,30);
  moving.BeginEdit();
  moving.MarkerPosition.AnimationType=AnimationType.直線移動;
  moving.EndEditAsync().GetAwaiter().GetResult();
  for(int i=0;i<moving.MarkerPosition.Values.Count;i++) moving.MarkerPosition.Values[i].Value=25+20*i;
  var restored=(TextJustificationEffect)decode.Invoke(null,[encode.Invoke(null,[moving,null])])!;
  restored.SetKeyFrames(keys);
  restored.SetAnimationParameters(120,30);
  using var input=Input("場所：東京","Meiryo",metadataFree:true,fontSize:24);
  using var processor=restored.CreateVideoEffect(new TestDevices(dc));
  processor.SetInput(input);
  var xs=new List<float>();
  foreach(var frame in new[]{0,90}) {
   var source=new TimelineItemSourceDescription(timeline,frame,120,0);
   var request=new EffectDescription(source,description.DrawDescription,0,1,0,1);
   processor.Update(request);
   var x=GlyphProbe.Read(processor.Output)[2].X;
   xs.Add(x);
   Check(Math.Abs(x-560*moving.MarkerPosition.GetValue(frame,120,30)/100)<=.01, $"restored marker animation frame {frame} X={x:F6}");
  }
  Check(xs[1]>xs[0]+20,"animated marker moves after SDK JSON restore");
 }
 {
  var animated=Settings();var keys=new KeyFrames();animated.SetKeyFrames(keys);foreach(var frame in new[]{20,60,100})keys.Insert(frame);animated.SetAnimationParameters(120,30);
  animated.BeginEdit();animated.Width.AnimationType=AnimationType.直線移動;animated.EndEditAsync().GetAwaiter().GetResult();
  for(int i=0;i<animated.Width.Values.Count;i++)animated.Width.Values[i].Value=300+100*i;
  var restored=(TextJustificationEffect)decode.Invoke(null,[encode.Invoke(null,[animated,null])])!;restored.SetKeyFrames(keys);restored.SetAnimationParameters(120,30);
  using var input=Input("ABC");using var processor=animated.CreateVideoEffect(new TestDevices(dc));using var restoredProcessor=restored.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);restoredProcessor.SetInput(input);
  var rights=new List<float>();
  foreach(var frame in new[]{0,90}) {
   var frameTimeline=new TimelineSourceDescription(new System.Drawing.Size(640,480),new YukkuriMovieMaker.Player.Video.FrameTime(frame,30),new YukkuriMovieMaker.Player.Video.FrameTime(120,30),30,default,Guid.Empty,Array.Empty<ISceneInfo>());
   var frameTime=new TimelineItemSourceDescription(frameTimeline,frame,120,0);
   var frameDescription=new EffectDescription(frameTime,description.DrawDescription,0,1,0,1);
   if(frameDescription.ItemPosition.Frame!=frame)throw new Exception("Test frame context mismatch");
   processor.Update(frameDescription);restoredProcessor.Update(frameDescription);
   Check(Pixels(processor.Output).SequenceEqual(Pixels(restoredProcessor.Output)),"restored Animation changes rendered width at frame "+frame);
   rights.Add(dc.GetImageLocalBounds(processor.Output).Right);
  }
  Check(rights[1]>rights[0]+50,"Animation evaluated frame affects actual glyph placement");
 }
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
  dc.Target=null;processor.SetInput(good);processor.Update(description);Check(Status(effect).Contains("適用済み"),"redraw after real Direct2D failure");
 }
 foreach(bool decorated in new[]{false,true}) foreach(bool withoutMetadata in new[]{false,true}) using(var fonts=factory.GetSystemFontCollection(false)) {
  if(!fonts.FindFamilyName("Arial",out int familyIndex)) throw new Exception("Arial missing");
  using var family=fonts.GetFontFamily(familyIndex);using var font=family.GetFirstMatchingFont(FontWeight.Normal,FontStretch.Normal,FontStyle.Normal);
  using var face=font.CreateFontFace();using var input=dc.CreateCommandList();using var brush=dc.CreateSolidColorBrush(new Color4(1,1,1,1));
  var map=System.Runtime.InteropServices.Marshal.AllocHGlobal(4);
  try {
   System.Runtime.InteropServices.Marshal.Copy(new short[]{0,1},0,map,2);
   var glyphs=new GlyphRun{FontFace=face,FontEmSize=40,Indices=face.GetGlyphIndices([65,66]),Advances=[30,30],Offsets=new GlyphOffset[2]};
   var text=new GlyphRunDescription{LocaleName="en-us",Text="AB",TextPosition=0,ClusterMap=map};
   using var geometryFactory=dc.Factory;using var outline=geometryFactory.CreatePathGeometry();
   using(var geometrySink=outline.Open()){face.GetGlyphRunOutline(40,glyphs.Indices,glyphs.Advances,glyphs.Offsets,false,false,geometrySink);geometrySink.Close();}
   using var placedOutline=geometryFactory.CreateTransformedGeometry(outline,Matrix3x2.CreateTranslation(0,40));
   dc.Target=input;dc.BeginDraw();if(decorated)dc.DrawGeometry(placedOutline,brush,2);if(withoutMetadata)dc.DrawGlyphRun(new(0,40),glyphs,brush,Vortice.DCommon.MeasuringMode.Natural);else dc.DrawGlyphRun(new(0,40),glyphs,text,brush,Vortice.DCommon.MeasuringMode.Natural);dc.EndDraw().CheckError();dc.Target=null;input.Close().CheckError();
   var effect=Settings();using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
   var before=face.AddRef();face.Release();
   for(int i=0;i<100;i++)processor.Update(description);
   var after=face.AddRef();face.Release();
   Check(before==after,$"callback font-face COM reference count stable after 100 updates ({before}->{after}) withoutMetadata={withoutMetadata} decorated={decorated}");
  }finally {System.Runtime.InteropServices.Marshal.FreeHGlobal(map);}
 }
 if(evidenceDirectory is not null) {
  Directory.CreateDirectory(evidenceDirectory);
  using var input=Input("今日はとてもいい天気です\n春は桜、夏は海。\n秋には紅葉、冬には雪。");
  var effect=Settings();effect.Width.SetFirstValue(560);effect.KeepPunctuation=true;
  using var processor=effect.CreateVideoEffect(new TestDevices(dc));processor.SetInput(input);processor.Update(description);
  void Save(string name,ID2D1Image image, int height=300) {
   var bytes=Raster(image,height);for(int i=3;i<bytes.Length;i+=4) bytes[i]=255;
   var bitmap=System.Windows.Media.Imaging.BitmapSource.Create(640,height,96,96,System.Windows.Media.PixelFormats.Bgra32,null,bytes,640*4);
   var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
   using var file=new FileStream(Path.Combine(evidenceDirectory,name),FileMode.CreateNew);encoder.Save(file);
  }
  using var sample = Input(AnchorTests.Measurements, anchorFont, metadataFree: true, fontSize: 24);
  var anchor = AnchorTests.Sample();
  using var aligned = anchor.CreateVideoEffect(new TestDevices(dc));
  aligned.SetInput(sample);
  aligned.Update(description);
  Save("measurements-before.png",sample,760);
  Save("measurements-aligned.png",aligned.Output,760);
  Save("before.png",input);Save("justified-punctuation.png",processor.Output);
  foreach(var kind in new[]{DecorationKind.Round,DecorationKind.Square,DecorationKind.Shadow}) {
   using var decorated=DecoratedInput("今日はとてもいい天気です\n春は桜、夏は海。\n秋には紅葉、冬には雪。",kind);
   var decorationEffect=Settings();decorationEffect.Width.SetFirstValue(560);decorationEffect.KeepPunctuation=true;
   using var decoratedProcessor=decorationEffect.CreateVideoEffect(new TestDevices(dc));decoratedProcessor.SetInput(decorated);decoratedProcessor.Update(description);
   Save("before-"+kind+".png",decorated);Save("after-"+kind+".png",decoratedProcessor.Output);
  }

 }
 int failures = StabilityTests.Run(dc, factory, description, anchorFont,
     (text, font, size) => Input(text, font, fontSize: size),
     text => DecoratedInput(text, DecorationKind.Round, font: anchorFont, size: 24),
     Pixels, Status, Check);
 if (failures != 0) Environment.ExitCode = 1;
 Console.WriteLine($"OPTIONAL skippedGroups={skippedGroups} skippedChecks={skippedChecks}");
 Console.WriteLine($"TOTAL {passed} passed {failures} failed; YMM4 host acceptance NOT_RUN");
 }
}
sealed class TestDevices(ID2D1DeviceContext6 context) : IGraphicsDevicesAndContext {
 public ID2D1DeviceContext6 DeviceContext=>context;
 public D3DDevices D3D=>throw new NotSupportedException(); public DXGIDevices DXGI=>throw new NotSupportedException(); public D2DDevices D2D=>throw new NotSupportedException(); public MFDevices MF=>throw new NotSupportedException(); public CacheProvider CacheProvider=>throw new NotSupportedException(); public IGraphicsDevicesAndContext CreateContext()=>throw new NotSupportedException(); public void Dispose(){}
}
sealed class MetadataFreeRenderer(ID2D1DeviceContext6 context,ID2D1Brush brush) : TextRendererBase {
 public override void DrawGlyphRun(IntPtr clientContext,float x,float y,Vortice.DCommon.MeasuringMode mode,GlyphRun glyphs,GlyphRunDescription description,SharpGen.Runtime.IUnknown effect) {
  try {if(glyphs.Indices is {Length:>0})context.DrawGlyphRun(new Vector2(x,y),glyphs,brush,mode);}
  finally {glyphs.Dispose();}
 }
}
