using System.ComponentModel.DataAnnotations;
using System.Reflection;
using JustificationShape;
using Prototype;
using YukkuriMovieMaker.Project;

static class ConfigurationTests
{
 public static int Run()
 {
  int pass=0, fail=0;
  void Test(string name, Action action) {try {action(); Console.WriteLine("PASS R12 "+name);pass++;} catch(Exception e) {Console.WriteLine("FAIL R12 "+name+" "+e.GetType().Name+": "+e.Message);fail++;}}
  void Check(bool value, string message) {if(!value) throw new Exception(message);}
  Test("SDK editor metadata",()=>{
   var names=new Dictionary<string,(string,string)> { ["Text"]=("テキスト","TextEditorAttribute"),["Font"]=("フォント","FontComboBoxAttribute"),["FontSize"]=("サイズ","AnimationSliderAttribute"),["Mode"]=("配置基準","EnumComboBoxAttribute"),["Width"]=("指定幅","AnimationSliderAttribute"),["MaxSpacing"]=("最大間隔","AnimationSliderAttribute"),["JustifyLast"]=("段落最終行も均等配置","ToggleSliderAttribute") };
   foreach(var (name,expected) in names) {var p=typeof(JustificationParameter).GetProperty(name)!; var attrs=p.GetCustomAttributes().ToArray(); Check(p.GetCustomAttribute<DisplayAttribute>()?.Name==expected.Item1,name+" display");Check(attrs.Any(a=>a.GetType().Name==expected.Item2),name+" editor"); Console.WriteLine($"META {name} type={p.PropertyType.Name} display={expected.Item1} editor={expected.Item2}");}
  });
  Test("existing enum values",()=>{Check((int)Mode.Normal==0 && (int)Mode.LongestLine==1 && (int)Mode.FixedWidth==2,"enum ordinals");});
  Test("same value notification",()=>{var p=new JustificationParameter();int count=0;p.PropertyChanged+=(_,e)=>{if(e.PropertyName=="Text")count++;};p.Text=p.Text;Console.WriteLine("OBS same Text notifications="+count);Check(count==0,"same value notified");});
  Test("store snapshot all settings",()=>{var p=new JustificationParameter {Text="abc\n日本語\n\n末尾",Font="Arial",Mode=Mode.FixedWidth,JustifyLast=true};p.FontSize.SetFirstValue(39);p.Width.SetFirstValue(260);p.MaxSpacing.SetFirstValue(17);var store=p.GetSharedData();var q=new JustificationParameter(store);p.Text="changed";q.Width.SetFirstValue(40);var r=new JustificationParameter(store);Check(r.Text=="abc\n日本語\n\n末尾" && r.Font=="Arial" && r.Mode==Mode.FixedWidth && r.JustifyLast && r.FontSize.GetFirstValue()==39 && r.Width.GetFirstValue()==260 && r.MaxSpacing.GetFirstValue()==17,"snapshot independence");});
  Test("empty unrelated store defaults",()=>{var store=new SharedDataStore();store.Save("test-other-type"); var p=new JustificationParameter(store);Check(p.Mode==Mode.LongestLine && p.Width.GetFirstValue()==400 && !p.JustifyLast,"missing snapshot default");});
  Test("fixed width zero and invalid",()=>{var line=new Line("ab",[new Cluster("a",2),new Cluster("b",2)],BreakKind.ParagraphEnd);var zero=Justification.Calculate([line],Mode.FixedWidth,0,true,10);Check(zero.Lines[0].Diagnostic=="overflow: compression disabled","zero overflow");foreach(double v in new[]{-1d,double.NaN,double.PositiveInfinity,double.NegativeInfinity}) {bool rejected=false;try {Justification.Calculate([line],Mode.FixedWidth,v,true,10);}catch(ArgumentException){rejected=true;}Check(rejected,"invalid width accepted");} });
  Test("undefined mode",()=>{bool rejected=false;try {Justification.Calculate([], (Mode)999,0,true,1);}catch(ArgumentException){rejected=true;}Check(rejected,"undefined accepted");});
  Test("null text preserved in snapshot",()=>{var p=new JustificationParameter();p.Text=null!;var q=new JustificationParameter(p.GetSharedData());Check(q.Text is null,"null not preserved");});
  Test("animation range observations",()=>{foreach(double v in new[]{-1d,0d,10001d,double.NaN,double.PositiveInfinity,double.NegativeInfinity}) {var p=new JustificationParameter(); try {p.Width.SetFirstValue(v);Console.WriteLine($"OBS width input={v} stored={p.Width.GetFirstValue()}");}catch(Exception e){Console.WriteLine($"OBS width input={v} exception={e.GetType().Name}");}}});
  Console.WriteLine($"R12 TOTAL {pass} passed {fail} failed");return fail==0 ? 0 : 1;
 }
}
