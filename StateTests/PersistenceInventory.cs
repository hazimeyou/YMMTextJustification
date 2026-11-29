using System.Reflection;
using YMMTextJustification;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Shape;
using YukkuriMovieMaker.Project;

static class PersistenceInventory
{
 public static void Run()
 {
  Type[] types=[typeof(IShapePlugin),typeof(IShapeParameter),typeof(IShapeSource),typeof(ShapeParameterBase),typeof(SharedDataStore),typeof(Animation),typeof(KeyFrames),typeof(TextJustificationShapeParameter),typeof(IShapeParameter).Assembly.GetType("YukkuriMovieMaker.Json.Json")!,typeof(IShapeParameter).Assembly.GetType("YukkuriMovieMaker.Json.AnimationJsonConverter")!];
  foreach(var t in types) {
   Console.WriteLine($"TYPE {t.FullName} assembly={t.Assembly.GetName().Name} version={t.Assembly.GetName().Version} public={t.IsPublic}");
   foreach(var attr in CustomAttributeData.GetCustomAttributes(t)) Console.WriteLine(" TYPE_ATTRIBUTE "+attr.AttributeType.FullName);
   foreach(var p in t.GetProperties(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly).OrderBy(p=>p.Name)) {
    Console.WriteLine($" PROPERTY {p.PropertyType.FullName} {p.Name} get={p.GetMethod?.IsPublic} set={p.SetMethod?.IsPublic}");
    foreach(var attr in CustomAttributeData.GetCustomAttributes(p)) Console.WriteLine("  ATTRIBUTE "+attr.AttributeType.FullName+" args="+string.Join(",",attr.ConstructorArguments.Select(a=>a.Value)));
   }
   foreach(var method in t.GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Where(m=>!m.IsSpecialName)) Console.WriteLine(" METHOD "+method);
  }
  var a=typeof(IShapeParameter).Assembly;
  foreach(var t in a.GetExportedTypes().Where(t=>t.FullName is not null && (t.Name.Contains("Serializ",StringComparison.OrdinalIgnoreCase) || t.Name.Contains("Json",StringComparison.OrdinalIgnoreCase)))) Console.WriteLine(" SERIALIZATION_CANDIDATE "+t.FullName);
 }
}
