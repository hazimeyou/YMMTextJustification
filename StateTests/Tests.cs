using YMMTextJustification;
using YMMTextJustification.Layout;
using System.Text.Json;

static class Tests
{
 public static int Run() {
  int ok=0, failed=0;
  void Test(string name, Action action) { try {action(); Console.WriteLine("PASS " + name); ok++;} catch(Exception e) {Console.WriteLine("FAIL " + name + " " + e.GetType().Name + ": " + e.Message); failed++;} }
  void Assert(bool x) {if (!x) throw new Exception("assertion failed");}
  Test("instance independence", () => {var a=new TextJustificationShapeParameter(); var b=new TextJustificationShapeParameter(); a.Text="変更\n段落"; a.Font="Arial"; a.Mode=Mode.FixedWidth; a.FontSize.SetFirstValue(60); Assert(b.Text!="変更\n段落" && b.Font!="Arial" && b.Mode==Mode.LongestLine && b.FontSize.GetFirstValue()!=60);});
  Test("shared data restore and copy", () => {var a=new TextJustificationShapeParameter {Text="一行\n二行\n\n三行",Font="Arial",Mode=Mode.FixedWidth,JustifyLast=true}; a.FontSize.SetFirstValue(73); a.Width.SetFirstValue(456); a.MaxSpacing.SetFirstValue(22); var store=a.GetSharedData(); a.Text="後変更"; a.FontSize.SetFirstValue(11); var restored=new TextJustificationShapeParameter(store); Assert(restored.Text=="一行\n二行\n\n三行" && restored.Font=="Arial" && restored.Mode==Mode.FixedWidth && restored.JustifyLast && restored.FontSize.GetFirstValue()==73 && restored.Width.GetFirstValue()==456 && restored.MaxSpacing.GetFirstValue()==22); });
  Test("separate stores", () => {var a=new TextJustificationShapeParameter {Text="A", Font="Arial"}; var b=new TextJustificationShapeParameter {Text="B", Font="Yu Gothic"}; var ar=new TextJustificationShapeParameter(a.GetSharedData()); var br=new TextJustificationShapeParameter(b.GetSharedData()); ar.Text="changed"; Assert(br.Text=="B" && br.Font=="Yu Gothic" && a.Text=="A"); });
  Test("property notifications", () => {var p=new TextJustificationShapeParameter(); var names=new List<string>(); p.PropertyChanged += (_,e) => names.Add(e.PropertyName ?? ""); p.Text="new"; p.Font="Arial"; p.Mode=Mode.FixedWidth; p.JustifyLast=true; Assert(new[]{"Text","Font","Mode","JustifyLast"}.All(names.Contains)); });
  Test("unknown enum rejected by calculator", () => {try { TextJustificationCalculator.Calculate([], (Mode)999, null,false,1); throw new Exception("accepted"); } catch(ArgumentException) {}});
  Test("animation first-value snapshot", () => { var a=new TextJustificationShapeParameter(); a.FontSize.SetFirstValue(44); a.Width.SetFirstValue(300); var restored=new TextJustificationShapeParameter(a.GetSharedData()); Console.WriteLine($"OBS animation first={a.FontSize.GetFirstValue()} restored={restored.FontSize.GetFirstValue()} fontDeep={a.FontSize.DeepEquals(restored.FontSize)} widthDeep={a.Width.DeepEquals(restored.Width)}"); a.FontSize.SetFirstValue(12); Console.WriteLine($"OBS after original={a.FontSize.GetFirstValue()} restored={restored.FontSize.GetFirstValue()} deep={a.FontSize.DeepEquals(restored.FontSize)}"); Assert(restored.FontSize.GetFirstValue()==44 && restored.Width.GetFirstValue()==300 && a.FontSize.GetFirstValue()==12); });
  Test("repeated independent updates", () => {var a=new TextJustificationShapeParameter(); var b=new TextJustificationShapeParameter(); for(int i=0;i<1000;i++) {a.Text="sample"+i; a.Mode=i%2==0 ? Mode.FixedWidth:Mode.LongestLine; a.FontSize.SetFirstValue(30+i%20); if(i<100) b.Text="other"+i;} Assert(a.Text=="sample999" && b.Text=="other99" && a.Mode==Mode.LongestLine); });
  Test("defaults", () => { var a=new TextJustificationShapeParameter(); Assert(a.Text=="日本語の文章\n短い行" && a.Font=="Yu Gothic" && a.Mode==Mode.LongestLine && !a.JustifyLast && a.FontSize.GetFirstValue()==48 && a.Width.GetFirstValue()==400 && a.MaxSpacing.GetFirstValue()==100); });
  Test("independent serialized contract", () => { var text="日本語\n\n\"特殊\\文字"; var state=new PlainSettings(text,"Arial",48,Mode.FixedWidth,250,20,false); var json=JsonSerializer.Serialize(state); var copy=JsonSerializer.Deserialize<PlainSettings>(json); Assert(copy==state); });
  Console.WriteLine($"TOTAL {ok} passed {failed} failed"); return failed==0?0:1;
 }
 private sealed record PlainSettings(string Text,string Font,double FontSize,Mode Mode,double Width,double MaxSpacing,bool JustifyLast);
}
