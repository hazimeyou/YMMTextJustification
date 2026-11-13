using System.Globalization;
using System.IO;
using System.Numerics;
using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Prototype;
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
 ("mixed", "日本語 ABC、半角 ｱ\nAV office", Mode.LongestLine, true, 0d)
};
string outputDir=args.Length>0 ? args[0] : "artifacts/feasibility/r3";
Directory.CreateDirectory(outputDir);
using var writeFactory=DWriteCreateFactory<IDWriteFactory>();
using var wic=new IWICImagingFactory();
using var d2d=D2D1CreateFactory<ID2D1Factory>(Vortice.Direct2D1.FactoryType.SingleThreaded, DebugLevel.None);
foreach (var sample in cases)
{
 const float size=32; const int canvasWidth=800, canvasHeight=300;
 var watch=Stopwatch.StartNew();
 using var format=writeFactory.CreateTextFormat("Yu Gothic",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,size);
 format.WordWrapping=WordWrapping.NoWrap;
 var parts=Justification.SplitLines(sample.Item2); var layouts=new List<IDWriteTextLayout>(); var lines=new List<Line>();
 try {
  foreach(var part in parts) {
   var layout=writeFactory.CreateTextLayout(part.Text,format,10000,100); layouts.Add(layout);
   var clusters=new List<Cluster>(); int pos=0; var boundaries=StringInfo.ParseCombiningCharacters(part.Text).Append(part.Text.Length).ToHashSet();
   foreach(var c in layout.ClusterMetrics) {if(c.IsRightToLeft) throw new NotSupportedException("RTL"); int end=pos+c.Length; if(!boundaries.Contains(end)) throw new NotSupportedException("Split grapheme"); clusters.Add(new(part.Text.Substring(pos,c.Length),c.Width)); pos=end;}
   if(pos!=part.Text.Length) throw new Exception("Incomplete cluster coverage");
   lines.Add(new(part.Text,clusters,part.Break));
  }
  var result=Justification.Calculate(lines,sample.Item3,sample.Item5,sample.Item4,100);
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
  Console.WriteLine($"CASE {sample.Item1} font=Yu Gothic size={size} target={result.Target:F3} layout_ms={layoutMs:F3} render_ms={renderMs:F3}");
  for(int i=0;i<lines.Count;i++) {double actual=layouts[i].Metrics.WidthIncludingTrailingWhitespace; Console.WriteLine($" line={i+1} break={lines[i].Break} original={result.Lines[i].Width:F3} expected={result.Lines[i].FinalWidth:F3} actual={actual:F3} calculation_error={actual-result.Lines[i].FinalWidth:F3} target_difference={actual-result.Target:F3} diagnostic={result.Lines[i].Diagnostic ?? "none"}"); if(Math.Abs(actual-result.Lines[i].FinalWidth)>0.05) throw new Exception("layout width mismatch"); }
 } finally { foreach(var l in layouts) l.Dispose(); }
}
Console.WriteLine("PASS independent Direct2D/DirectWrite rendering");



