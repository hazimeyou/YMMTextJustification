using System.Globalization;
using System.IO;
using System.Numerics;
using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using YMMTextJustification.Layout;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.WIC;
using static Vortice.DirectWrite.DWrite;
using static Vortice.Direct2D1.D2D1;
using Color = Vortice.Mathematics.Color4;

var cases = new[] {
 ("normal", "日本語の長い文章\n短い行", Mode.Normal, false, 0d),
 ("longest", "日本語の長い文章\n短い行", Mode.LongestLine, true, 0d),
 ("fixed", "日本語の長い文章\n短い行", Mode.FixedWidth, true, 360d),
 ("paragraph", "日本語の長い文章\n短い行\n\n次の段落の文章\n最終行", Mode.LongestLine, false, 0d),
 ("punctuation", "「日本語、句読点。」\n短い、文。", Mode.LongestLine, true, 0d),
 ("mixed", "日本語 ABC、半角 ｱ\nAV office", Mode.LongestLine, true, 0d),
 ("arial", "日本語 ABC、半角 ｱ\nAV office", Mode.LongestLine, true, 0d),
 ("fallback", "日本語 emoji 😀 👩‍💻\nA é", Mode.LongestLine, true, 0d),
 ("long", new string('あ', 100) + "\n" + new string('A', 80), Mode.LongestLine, true, 0d),
 ("trailing", "ABC   \nABC", Mode.Normal, false, 0d)
};
string outputDir=args.Length>0 ? args[0] : ".ci/renders";
Directory.CreateDirectory(outputDir);
using var writeFactory=DWriteCreateFactory<IDWriteFactory>();
using var wic=new IWICImagingFactory();
using var d2d=D2D1CreateFactory<ID2D1Factory>(Vortice.Direct2D1.FactoryType.SingleThreaded, DebugLevel.None);
foreach (var sample in cases)
{
 const float size=32; const int canvasWidth=4096, canvasHeight=300; string font = sample.Item1 == "arial" || sample.Item1 == "fallback" ? "Arial" : "Yu Gothic";
 var watch=Stopwatch.StartNew();
 using var format=writeFactory.CreateTextFormat(font,FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,size);
 format.WordWrapping=WordWrapping.NoWrap;
 var parts=TextJustificationCalculator.SplitLines(sample.Item2); var layouts=new List<IDWriteTextLayout>(); var lines=new List<Line>();
 try {
  foreach(var part in parts) {
   var layout=writeFactory.CreateTextLayout(part.Text,format,10000,100); layouts.Add(layout);
   var clusters=new List<Cluster>(); int pos=0; var boundaries=StringInfo.ParseCombiningCharacters(part.Text).Append(part.Text.Length).ToHashSet();
   foreach(var c in layout.ClusterMetrics) {if(c.IsRightToLeft) throw new NotSupportedException("RTL"); int end=pos+c.Length; if(!boundaries.Contains(end)) throw new NotSupportedException("Split grapheme"); clusters.Add(new(part.Text.Substring(pos,c.Length),c.Width)); pos=end;}
   if(pos!=part.Text.Length) throw new Exception("Incomplete cluster coverage");
   lines.Add(new(part.Text,clusters,part.Break));
  }
  var result=TextJustificationCalculator.Calculate(lines,sample.Item3,sample.Item5,sample.Item4,100);
  for(int i=0;i<lines.Count;i++) if(result.Lines[i].Adjustment>0) {using var layout1=layouts[i].QueryInterface<IDWriteTextLayout1>(); int start=0; foreach(var c in lines[i].Clusters.Take(Math.Max(0,lines[i].Clusters.Count-1))) { layout1.SetCharacterSpacing(0,(float)result.Lines[i].Adjustment,0,new TextRange(start,c.Text.Length)); start+=c.Text.Length; }}
    if (sample.Item1 == "normal" && result.Lines.Any(x => x.Adjustment != 0)) throw new Exception("Normal mode changed spacing");
  if (sample.Item1 == "longest" && Math.Abs(result.Lines[1].FinalWidth-result.Target)>0.05) throw new Exception("Longest mode failed");
  if (sample.Item1 == "fixed" && (Math.Abs(result.Lines[0].FinalWidth-360)>0.05 || result.Lines[1].Diagnostic != "spacing limit reached")) throw new Exception("Fixed mode failed");
  if (sample.Item1 == "paragraph" && (result.Lines[1].Adjustment != 0 || result.Lines[3].Adjustment <= 0 || result.Lines[4].Adjustment != 0)) throw new Exception("Paragraph policy failed");
  var layoutMs=watch.Elapsed.TotalMilliseconds;
  using var bitmap=wic.CreateBitmap(canvasWidth,canvasHeight,Vortice.WIC.PixelFormat.Format32bppPBGRA,BitmapCreateCacheOption.CacheOnLoad);
  using var target=d2d.CreateWicBitmapRenderTarget(bitmap,new RenderTargetProperties());
  using var brush=target.CreateSolidColorBrush(new Color(1,1,1,1));
  watch.Restart(); target.BeginDraw(); target.Clear(new Color(0.08f,0.08f,0.08f,1));
  for(int i=0;i<layouts.Count;i++) target.DrawTextLayout(new Vector2(20,20+i*42),layouts[i],brush);
  target.EndDraw().CheckError(); var renderMs=watch.Elapsed.TotalMilliseconds;
  byte[] pixels=new byte[canvasWidth*canvasHeight*4]; bitmap.CopyPixels(canvasWidth*4,pixels);
  var image=BitmapSource.Create(canvasWidth,canvasHeight,96,96,PixelFormats.Pbgra32,null,pixels,canvasWidth*4);
  var encoder=new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(image)); using(var stream=File.Create(Path.Combine(outputDir,sample.Item1+".png"))) encoder.Save(stream);
  Console.WriteLine($"CASE {sample.Item1} font={font} size={size} target={result.Target:F3} layout_ms={layoutMs:F3} render_ms={renderMs:F3}");
    for(int lineIndex=0;lineIndex<lines.Count;lineIndex++) {
   int left=canvasWidth, right=-1, inkTop=canvasHeight, inkBottom=-1, top=20+lineIndex*42, bottom=Math.Min(canvasHeight,top+42);
   byte background=pixels[0];
   for(int y=top;y<bottom;y++) for(int x=0;x<canvasWidth;x++) {int at=(y*canvasWidth+x)*4; if(pixels[at]!=background || pixels[at+1]!=background || pixels[at+2]!=background) {left=Math.Min(left,x);right=Math.Max(right,x);inkTop=Math.Min(inkTop,y);inkBottom=Math.Max(inkBottom,y);}}
   if (!string.IsNullOrWhiteSpace(lines[lineIndex].Text) && right < 0) throw new Exception("nonempty line rendered no ink");
   if (right == canvasWidth-1 || left == 0 || inkTop == 0 || inkBottom == canvasHeight-1) throw new Exception("ink touches bitmap boundary");
   Console.WriteLine($" ink_line={lineIndex+1} left={(right<0 ? -1 : left)} right={right} top={(right<0 ? -1 : inkTop)} bottom={inkBottom} ink_width={(right<0 ? 0 : right-left+1)} advance={layouts[lineIndex].Metrics.WidthIncludingTrailingWhitespace:F3} clipped={(right==canvasWidth-1)}");
  }
  for(int i=0;i<lines.Count;i++) {double actual=layouts[i].Metrics.WidthIncludingTrailingWhitespace; Console.WriteLine($" line={i+1} break={lines[i].Break} original={result.Lines[i].Width:F3} expected={result.Lines[i].FinalWidth:F3} actual={actual:F3} calculation_error={actual-result.Lines[i].FinalWidth:F3} target_difference={actual-result.Target:F3} diagnostic={result.Lines[i].Diagnostic ?? "none"}"); if(Math.Abs(actual-result.Lines[i].FinalWidth)>0.05) throw new Exception("layout width mismatch"); }
 } finally { foreach(var l in layouts) l.Dispose(); }
}
using(var format=writeFactory.CreateTextFormat("Yu Gothic",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,32)) {
 const int count=100; string longText=new string('あ',1000);
 using(var warm=writeFactory.CreateTextLayout(longText,format,50000,100)) { _=warm.ClusterMetrics; }
 long alloc=GC.GetAllocatedBytesForCurrentThread(); long nativeBefore=Process.GetCurrentProcess().PrivateMemorySize64; var timer=Stopwatch.StartNew();
 for(int i=0;i<count;i++) { using var layout=writeFactory.CreateTextLayout(longText,format,50000,100); _=layout.ClusterMetrics; }
 timer.Stop(); long nativeAfter=Process.GetCurrentProcess().PrivateMemorySize64;
 Console.WriteLine($"RECALC chars=1000 iterations={count} mean_ms={timer.Elapsed.TotalMilliseconds/count:F3} managed_bytes_per_call={(GC.GetAllocatedBytesForCurrentThread()-alloc)/count} private_bytes_delta={nativeAfter-nativeBefore}");
 using var reused=writeFactory.CreateTextLayout(longText,format,50000,100); _=reused.ClusterMetrics; timer.Restart();
 for(int i=0;i<count;i++) { _=reused.ClusterMetrics; }
 timer.Stop(); Console.WriteLine($"REUSE_METRICS chars=1000 iterations={count} mean_ms={timer.Elapsed.TotalMilliseconds/count:F3} note=not_shape_cache");
}
try { TextJustificationCalculator.Calculate([],Mode.FixedWidth,-1,true,2); throw new Exception("invalid width accepted"); } catch(ArgumentException) { Console.WriteLine("PASS invalid negative width rejected"); }
try { TextJustificationCalculator.Calculate([new Line("x",[new Cluster("x",double.NaN)],BreakKind.ParagraphEnd)],Mode.Normal,null,false,2); throw new Exception("NaN accepted"); } catch(ArgumentException) { Console.WriteLine("PASS invalid NaN advance rejected"); }
Console.WriteLine("PASS independent Direct2D/DirectWrite rendering");
