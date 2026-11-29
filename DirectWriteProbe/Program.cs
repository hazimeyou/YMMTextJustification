using System.Globalization;
using YMMTextJustification.Layout;
using Vortice.DirectWrite;
using static Vortice.DirectWrite.DWrite;

using var factory = DWriteCreateFactory<IDWriteFactory>();
if (args.Contains("--invalid-font-inputs"))
{
 foreach (string? font in new string?[] { null, "", " ", "Yu Gothic", "not-installed-synthetic-font", "bad\0font" })
 foreach (float size in new[] { 48f, 0f, -1f, float.NaN, float.PositiveInfinity })
 {
  try { using var format = factory.CreateTextFormat(font!, FontWeight.Normal, FontStyle.Normal, FontStretch.Normal, size);
   Console.WriteLine($"FONT_INPUT font={(font is null ? "null" : font.Length == 0 ? "empty" : font == " " ? "space" : font.Contains('\0') ? "nul" : "named")} size={size} result=OK"); }
  catch (SharpGen.Runtime.SharpGenException e) { Console.WriteLine($"FONT_INPUT font={(font is null ? "null" : font.Length == 0 ? "empty" : font == " " ? "space" : font.Contains('\0') ? "nul" : "named")} size={size} HRESULT=0x{e.HResult:X8}"); }
 }
 return;
}
foreach(var font in new[]{"Yu Gothic", "Arial"}) foreach(float size in new[]{24f, 48f}) {
 using var format = factory.CreateTextFormat(font, FontWeight.Normal, FontStyle.Normal, FontStretch.Normal, size);
 format.WordWrapping = WordWrapping.NoWrap;
 foreach(string text in new[]{"日本語、句読点。", "AV office", "ＡA ｱあ", "e\u0301 👩‍💻😀", "ABC   "}) {
  using var layout=factory.CreateTextLayout(text,format,10000,1000);
  var metrics=layout.ClusterMetrics; int offset=0; var clusters=new List<Cluster>(); double individual=0;
  foreach(var m in metrics) { var part=text.Substring(offset,m.Length); offset+=m.Length; using var isolated=factory.CreateTextLayout(part,format,10000,1000); individual+=isolated.Metrics.WidthIncludingTrailingWhitespace; clusters.Add(new(part,m.Width)); }
  if(offset!=text.Length) throw new Exception("cluster coverage");
  double original=layout.Metrics.WidthIncludingTrailingWhitespace; double sum=clusters.Sum(c=>c.Advance);
  var boundaries=StringInfo.ParseCombiningCharacters(text).Append(text.Length).ToHashSet(); int pos=0; bool safe=clusters.All(c=> {pos+=c.Text.Length; return boundaries.Contains(pos);});
  Console.WriteLine($"MEASURE font={font} size={size} text={text} clusters={metrics.Length} shaped={original:F3} cluster_sum={sum:F3} isolated_sum={individual:F3} difference={individual-original:F3} grapheme_safe={safe} rtl={metrics.Any(m=>m.IsRightToLeft)}");
  if(Math.Abs(sum-original)>0.05) throw new Exception("cluster width mismatch");
  if(safe && !metrics.Any(m=>m.IsRightToLeft) && clusters.Count>1) {
   var result=TextJustificationCalculator.Calculate([new Line(text,clusters,BreakKind.ParagraphEnd)],Mode.FixedWidth,original+20,true,100).Lines[0];
   using var layout1=layout.QueryInterface<IDWriteTextLayout1>(); int i=0; foreach(var m in metrics.Take(metrics.Length-1)) {layout1.SetCharacterSpacing(0,(float)result.Adjustment,0,new TextRange(i,m.Length)); i+=m.Length;}
   double actual=layout.Metrics.WidthIncludingTrailingWhitespace; if (Math.Abs(actual - original - 20) > 0.05) throw new Exception("spacing measurement mismatch"); Console.WriteLine($"JUSTIFY target={original+20:F3} actual={actual:F3} delta={actual-original-20:F3}");
  }
 }
}
using (var format = factory.CreateTextFormat("Yu Gothic", FontWeight.Normal, FontStyle.Normal, FontStretch.Normal, 24)) {
 using var kern=factory.CreateTextLayout("AV",format,1000,100); using var kern1=kern.QueryInterface<IDWriteTextLayout1>();
 float on=kern.Metrics.WidthIncludingTrailingWhitespace; kern1.SetPairKerning(false,new TextRange(0,2)); float off=kern.Metrics.WidthIncludingTrailingWhitespace;
 Console.WriteLine($"KERN font=Yu Gothic 24 enabled={on:F3} disabled={off:F3} diff={off-on:F3}");
 using var lig=factory.CreateTextLayout("office",format,1000,100); Console.WriteLine("LIGATURE office utf16=6 clusters="+lig.ClusterMetrics.Length);
 using var wrap=factory.CreateTextLayout("日本語の文章を折り返す",format,60,1000); Console.WriteLine("WRAP lines="+wrap.LineMetrics.Length+" metrics="+string.Join(",",wrap.LineMetrics.Select(x=>$"length:{x.Length}/newline:{x.NewlineLength}")));
 if (wrap.LineMetrics.Length < 2) throw new Exception("wrap test failed");
}
var sw=System.Diagnostics.Stopwatch.StartNew(); const int iterations=100; for(int i=0;i<iterations;i++){using var f=factory.CreateTextFormat("Yu Gothic",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,24); using var l=factory.CreateTextLayout("日本語 AV office",f,1000,100); _=l.ClusterMetrics; } sw.Stop(); Console.WriteLine($"BENCH DirectWrite create/measure mean_ms={sw.Elapsed.TotalMilliseconds/iterations:F4} iterations={iterations}");
Console.WriteLine("PASS DirectWrite measurement probe completed");

