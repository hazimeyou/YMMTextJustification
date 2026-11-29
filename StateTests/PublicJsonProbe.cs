using System.Reflection;
using System.Text.Json.Nodes;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Plugin.Shape;

static class PublicJsonProbe
{
 public static int Run()
 {
  int pass=0,fail=0;
  void Test(string name,Action action) {try{action();Console.WriteLine("PASS R12A "+name);pass++;}catch(Exception e){Console.WriteLine("FAIL R12A "+name+" "+e);fail++;}}
  void Check(bool v,string reason){if(!v)throw new Exception(reason);}
  var t=typeof(IShapeParameter).Assembly.GetType("YukkuriMovieMaker.Json.Json")!;
  var write=t.GetMethods(BindingFlags.Public|BindingFlags.Static).Single(m=>m.Name=="GetJsonText" && m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationShapeParameter));
  var read=t.GetMethods(BindingFlags.Public|BindingFlags.Static).Single(m=>m.Name=="LoadFromText" && m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationShapeParameter));
  string Encode(TextJustificationShapeParameter p)=>(string)write.Invoke(null,[p,null])!;
  TextJustificationShapeParameter Decode(string text)=>(TextJustificationShapeParameter)read.Invoke(null,[text])!;
  Test("SDK public JSON all seven settings",()=>{
   var p=new TextJustificationShapeParameter {Text="試験\n二行\n\n段落",Font="Arial",Mode=Mode.FixedWidth,JustifyLast=true};p.FontSize.SetFirstValue(73);p.Width.SetFirstValue(456);p.MaxSpacing.SetFirstValue(22);
   var json=Encode(p);var q=Decode(json); Console.WriteLine("SYNTHETIC_JSON "+json);
   Check(q.Text==p.Text && q.Font==p.Font && q.Mode==p.Mode && q.JustifyLast && q.FontSize.GetFirstValue()==73 && q.Width.GetFirstValue()==456 && q.MaxSpacing.GetFirstValue()==22,"settings lost");
   Console.WriteLine($"JSON_ANIMATION widthDeep={p.Width.DeepEquals(q.Width)} keyNull={q.Width.KeyFrames is null} length={q.Width.Length}");
  });
  Test("missing and unknown properties current synthetic text",()=>{
   var p=new TextJustificationShapeParameter {Text="sample",Font="Arial"};var node=JsonNode.Parse(Encode(p))!.AsObject();node.Remove("Font");node["UnknownR12A"]=42;var q=Decode(node.ToJsonString());Check(q.Text=="sample" && q.Font=="Yu Gothic","missing defaults or unknown property");
  });
  Test("SDK public JSON multi-point animation",()=>{
   var p=new TextJustificationShapeParameter();var keys=new KeyFrames();p.SetKeyFrames(keys);foreach(int frame in new[]{20,60,100}) keys.Insert(frame);p.SetAnimationParameters(120,30);p.BeginEdit();p.FontSize.AnimationType=AnimationType.直線移動;p.EndEditAsync().GetAwaiter().GetResult();for(int i=0;i<p.FontSize.Values.Count;i++)p.FontSize.Values[i].Value=20+10*i;
   var q=Decode(Encode(p));Console.WriteLine($"MULTI_JSON beforeReconnect originalCount={p.FontSize.Values.Count} restoredCount={q.FontSize.Values.Count} keyNull={q.FontSize.KeyFrames is null} length={q.FontSize.Length} type={q.FontSize.AnimationType}");
   Check(q.FontSize.Values.Select(v=>v.Value).SequenceEqual(p.FontSize.Values.Select(v=>v.Value)) && q.FontSize.AnimationType==p.FontSize.AnimationType,"values or mode lost");
   q.SetKeyFrames(keys);q.SetAnimationParameters(120,30);
   foreach(var f in new[]{0,20,40,60,80,100,120}) {double a=p.FontSize.GetValue(f,120,30), b=q.FontSize.GetValue(f,120,30);Console.WriteLine($"MULTI_JSON frame={f} source={a:R} restored={b:R}");Check(Math.Abs(a-b)<1e-9,"frame mismatch");}
  });
  try {
   var p=new TextJustificationShapeParameter { Text="interface synthetic" };
   var interfaceType=typeof(IShapeParameter);
   var writer=write.GetGenericMethodDefinition().MakeGenericMethod(interfaceType);
   var reader=read.GetGenericMethodDefinition().MakeGenericMethod(interfaceType);
   var data=(string)writer.Invoke(null,[p,null])!;
   Console.WriteLine("INTERFACE_JSON hasType="+data.Contains("$type")+" payload="+data);
   var value=reader.Invoke(null,[data]);Console.WriteLine("INTERFACE_JSON restoredType="+value?.GetType().FullName);
  } catch(TargetInvocationException e) {Console.WriteLine("INTERFACE_JSON OBSERVED_FAILURE type="+e.InnerException?.GetType().Name+" message="+e.InnerException?.Message);}
  Console.WriteLine($"R12A PUBLIC JSON TOTAL {pass} passed {fail} failed; synthetic parameter only, host project format unverified");return fail==0?0:1;
 }
}
