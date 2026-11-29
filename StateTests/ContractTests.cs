using YMMTextJustification;
using YukkuriMovieMaker.Commons;

static class ContractTests
{
 public static int Run() {
  int pass=0, fail=0;
  void Test(string name, Action action) { try {action();Console.WriteLine("PASS " + name);pass++;} catch(Exception e) {Console.WriteLine("FAIL " + name + " " + e.GetType().Name + ": " + e.Message);fail++;} }
  void Check(bool value,string message) { if (!value) throw new Exception(message); }
  Test("shape propagation",()=>{var p=new TextJustificationShapeParameter();var keys=new KeyFrames();p.SetKeyFrames(keys);p.SetAnimationParameters(120,30);foreach(int frame in new[]{0,30,60,90,120}) {keys.Insert(frame);Console.WriteLine($"INSERT frame={frame} frames={string.Join(',',keys.Frames)} count={p.FontSize.Values.Count} widthValues={p.Width.Values.Count}");} Console.WriteLine($"PROPAGATION framesSame={ReferenceEquals(keys,p.FontSize.KeyFrames)} length={p.FontSize.Length} widthSame={ReferenceEquals(keys,p.Width.KeyFrames)} widthLength={p.Width.Length}");Check(ReferenceEquals(keys,p.FontSize.KeyFrames)&&ReferenceEquals(keys,p.Width.KeyFrames)&&p.FontSize.Length==120&&p.Width.Length==120,"context not propagated");});
  Test("parameter edit lifecycle observation",()=>{var p=new TextJustificationShapeParameter();var keys=new KeyFrames();p.SetKeyFrames(keys);foreach(int f in new[]{0,30,60,90,120}) keys.Insert(f);p.SetAnimationParameters(120,30);p.BeginEdit();p.FontSize.AnimationType=AnimationType.直線移動;p.EndEditAsync().GetAwaiter().GetResult();Console.WriteLine($"EDIT frames={keys.Count} values={p.FontSize.Values.Count} type={p.FontSize.AnimationType}");Check(ReferenceEquals(keys,p.FontSize.KeyFrames),"key frame context lost");});
  foreach(var scenario in new[]{(Name:"three", Frames:new[]{20,60,100}, Type:AnimationType.直線移動), (Name:"five", Frames:new[]{10,25,50,80,110}, Type:AnimationType.加減速移動)}) Test("multi control values "+scenario.Name,()=>{
   var p=new TextJustificationShapeParameter();var k=new KeyFrames();p.SetKeyFrames(k);foreach(int frame in scenario.Frames)k.Insert(frame);p.SetAnimationParameters(120,30);p.BeginEdit();p.FontSize.AnimationType=scenario.Type;p.EndEditAsync().GetAwaiter().GetResult();
   for(int i=0;i<p.FontSize.Values.Count;i++) p.FontSize.Values[i].Value=20+10*i;
   var q=new TextJustificationShapeParameter(p.GetSharedData());q.SetKeyFrames(k);q.SetAnimationParameters(120,30);
   Console.WriteLine($"MULTI {scenario.Name} frames={string.Join(',',k.Frames)} originalValues={string.Join(',',p.FontSize.Values.Select(v=>v.Value))} restoredValues={string.Join(',',q.FontSize.Values.Select(v=>v.Value))} types={p.FontSize.AnimationType}/{q.FontSize.AnimationType}");
   Check(p.FontSize.Values.Count>=3 && p.FontSize.Values.Select(v=>v.Value).SequenceEqual(q.FontSize.Values.Select(v=>v.Value)) && p.FontSize.AnimationType==q.FontSize.AnimationType,"control values mismatch");
   foreach(int frame in new[]{0,15,20,25,30,50,60,80,90,100,110,119,120}) {double a=p.FontSize.GetValue(frame,120,30),b=q.FontSize.GetValue(frame,120,30);Console.WriteLine($"MULTI_EVAL {scenario.Name} frame={frame} source={a:R} restored={b:R}");Check(double.IsFinite(a)&&double.IsFinite(b)&&Math.Abs(a-b)<=1e-9,"evaluation mismatch");}
   p.FontSize.Values[0].Value=21;Check(q.FontSize.Values[0].Value==20,"state not independent");
  });
  Test("post restore parameter propagation",()=>{var p=new TextJustificationShapeParameter();p.FontSize.SetFirstValue(44);var keys=new KeyFrames();keys.Insert(30);p.SetKeyFrames(keys);p.SetAnimationParameters(120,30);var q=new TextJustificationShapeParameter(p.GetSharedData());Console.WriteLine($"RESTORE before keyNull={q.FontSize.KeyFrames is null} length={q.FontSize.Length}");q.SetKeyFrames(keys);q.SetAnimationParameters(120,30);Console.WriteLine($"RESTORE after sameKey={ReferenceEquals(keys,q.FontSize.KeyFrames)} length={q.FontSize.Length} widthLength={q.Width.Length}");Check(ReferenceEquals(keys,q.FontSize.KeyFrames)&&q.FontSize.Length==120&&q.Width.Length==120,"restore context not propagated");});
  Test("copy repeated deterministic",()=>{for(int i=0;i<3;i++){var p=new TextJustificationShapeParameter();p.FontSize.SetFirstValue(44);var q=new TextJustificationShapeParameter(p.GetSharedData());Console.WriteLine($"REPEAT {i} deep={p.FontSize.DeepEquals(q.FontSize)} value={q.FontSize.GetFirstValue()}");Check(q.FontSize.GetFirstValue()==44 && !p.FontSize.DeepEquals(q.FontSize),"unexpected observation");}});
  Console.WriteLine($"R7 TOTAL {pass} passed {fail} failed");return fail==0?0:1;
 }
}
