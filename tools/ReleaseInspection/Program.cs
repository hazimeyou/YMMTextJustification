using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;

if (args.Length != 2 || args[1] is not ("release" or "test")) throw new ArgumentException("Usage: ReleaseInspection <dll> <release|test>");
using var stream = File.OpenRead(args[0]);
using var pe = new PEReader(stream);
var md = pe.GetMetadataReader();
var names = md.TypeDefinitions.Select(h => md.GetTypeDefinition(h)).ToArray();
var source = names.Single(t => md.GetString(t.Name) == "JustificationSource");
var fields = source.GetFields().Select(h => md.GetString(md.GetFieldDefinition(h).Name)).ToArray();
var ctors = source.GetMethods().Select(h => md.GetMethodDefinition(h)).Where(m => md.GetString(m.Name) == ".ctor").ToArray();
var parameters = ctors.Single().GetParameters().Select(h => md.GetParameter(h)).Where(p => p.SequenceNumber != 0).Select(p => md.GetString(p.Name)).ToArray();
bool friend = md.GetAssemblyDefinition().GetCustomAttributes().Select(h => md.GetCustomAttribute(h)).Any(a => {
    if (a.Constructor.Kind != HandleKind.MemberReference) return false;
    var member = md.GetMemberReference((MemberReferenceHandle)a.Constructor);
    return member.Parent.Kind == HandleKind.TypeReference && md.GetString(md.GetTypeReference((TypeReferenceHandle)member.Parent).Name) == "InternalsVisibleToAttribute";
});
var allBytes = File.ReadAllBytes(args[0]);
bool strings = new[] { "before-target-restore", "before-output-commit", "layout1-use", "source-before-dispose" }.Any(s => allBytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(s)) >= 0);
bool hooks = parameters.Any(x => x is "afterBegin" or "testHook" or "cleanupHook") || fields.Any(x => x.Contains("Hook") || x.Contains("afterBegin"));
bool test = args[1] == "test";
if (hooks != test || friend != test || strings != test || !names.Any(t => md.GetString(t.Name) == "JustificationPlugin")) throw new Exception($"inspection failed hooks={hooks} friend={friend} strings={strings}");
Console.WriteLine($"PASS {args[1]} hooks={hooks} friend={friend} injected-user-strings={strings} constructor-parameters={string.Join(",",parameters)}");
