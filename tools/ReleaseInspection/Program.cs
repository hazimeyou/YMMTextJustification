using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;

if (args.Length is not (2 or 3 or 4) || args[1] is not ("release" or "test")) throw new ArgumentException("Usage: ReleaseInspection <dll> <release|test> [expected-version [expected-source-head]]");
using var stream = File.OpenRead(args[0]);
using var pe = new PEReader(stream);
var md = pe.GetMetadataReader();
if (args.Length >= 3)
{
    string expected = args[2];
    if (!System.Text.RegularExpressions.Regex.IsMatch(expected, @"^[0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$")) throw new ArgumentException("Invalid expected version");
    string AttributeValue(string attributeName)
    {
        foreach (var handle in md.GetAssemblyDefinition().GetCustomAttributes())
        {
            var attribute = md.GetCustomAttribute(handle);
            if (attribute.Constructor.Kind != HandleKind.MemberReference) continue;
            var member = md.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
            if (member.Parent.Kind != HandleKind.TypeReference || md.GetString(md.GetTypeReference((TypeReferenceHandle)member.Parent).Name) != attributeName) continue;
            var value = md.GetBlobReader(attribute.Value);
            if (value.ReadUInt16() != 1) throw new BadImageFormatException("Invalid assembly attribute");
            return value.ReadSerializedString() ?? "";
        }
        return "";
    }
    string fileVersion = AttributeValue("AssemblyFileVersionAttribute");
    string infoVersion = AttributeValue("AssemblyInformationalVersionAttribute");
    string numeric = expected.Split('-')[0];
    if (md.GetAssemblyDefinition().Version != new Version(1, 0, 0, 0) || fileVersion != numeric + ".0" ||
        !(infoVersion == expected || infoVersion.StartsWith(expected + "+", StringComparison.Ordinal)))
        throw new Exception($"Version mismatch assembly={md.GetAssemblyDefinition().Version} file={fileVersion} info={infoVersion}");
    if (args.Length == 4 &&
        (!System.Text.RegularExpressions.Regex.IsMatch(args[3], "^[0-9a-f]{40}$") || infoVersion != expected + "+" + args[3]))
        throw new Exception("Binary informational version does not match the expected source commit");
    if (AttributeValue("AssemblyTitleAttribute") != "YMMTextJustification" || AttributeValue("AssemblyProductAttribute") != "YMMTextJustification")
        throw new Exception("Assembly title and product must use YMMTextJustification");
    Console.WriteLine($"PASS version product={expected} assembly={md.GetAssemblyDefinition().Version} file={fileVersion} info={infoVersion}");
}
var names = md.TypeDefinitions.Select(h => md.GetTypeDefinition(h)).ToArray();
if (md.GetString(md.GetAssemblyDefinition().Name) != "YMMTextJustification" ||
    names.Any(t => md.GetString(t.Namespace) is "JustificationShape" or "Prototype") ||
    names.Any(t => md.GetString(t.Name) is "JustificationPlugin" or "JustificationParameter" or "JustificationSource") ||
    md.AssemblyReferences.Any(h => md.GetString(md.GetAssemblyReference(h).Name) is "ShapePrototype" or "Prototype"))
    throw new Exception("Legacy product identity found in assembly metadata");
Console.WriteLine("PASS product identity YMMTextJustification; no legacy product types or assembly references");
if (names.Any(t => md.GetString(t.Name).StartsWith("TextJustificationShape", StringComparison.Ordinal)) ||
    md.TypeReferences.Any(h => md.GetString(md.GetTypeReference(h).Namespace) == "YukkuriMovieMaker.Plugin.Shape"))
    throw new Exception("Shape plugin code must not ship in the effect-only assembly");
var source = names.Single(t => md.GetString(t.Name) == "TextJustificationProcessor");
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
// Both build configurations must exclude all removed shape code and test hooks.
if (hooks || friend || strings || !names.Any(t => md.GetString(t.Name) == "TextJustificationEffect")) throw new Exception($"inspection failed hooks={hooks} friend={friend} strings={strings}");
Console.WriteLine($"PASS {args[1]} hooks={hooks} friend={friend} injected-user-strings={strings} constructor-parameters={string.Join(",",parameters)}");

// Decode the complete managed method bodies, including two-byte opcodes and switch tables.
var opcodes = typeof(System.Reflection.Emit.OpCodes).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
    .Where(f => f.FieldType == typeof(System.Reflection.Emit.OpCode))
    .Select(f => (System.Reflection.Emit.OpCode)f.GetValue(null)!)
    .ToDictionary(o => unchecked((ushort)o.Value));
var badNames = new HashSet<string>(StringComparer.Ordinal) { "afterBegin", "testHook", "cleanupHook" };
int bodyCount = 0, instructions = 0, references = 0;
foreach (var handle in md.MethodDefinitions) {
    var method = md.GetMethodDefinition(handle);
    if (method.RelativeVirtualAddress == 0) continue;
    bodyCount++;
    var il = pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes() ?? throw new BadImageFormatException("missing IL");
    int i = 0;
    while (i < il.Length) {
        ushort code = il[i++];
        if (code == 0xfe) { if (i >= il.Length) throw new BadImageFormatException("truncated opcode"); code = (ushort)(0xfe00 | il[i++]); }
        if (!opcodes.TryGetValue(code, out var op)) throw new BadImageFormatException($"unknown opcode {code:x}");
        instructions++;
        int len = op.OperandType switch {
            System.Reflection.Emit.OperandType.InlineNone => 0,
            System.Reflection.Emit.OperandType.ShortInlineBrTarget or System.Reflection.Emit.OperandType.ShortInlineI or System.Reflection.Emit.OperandType.ShortInlineVar => 1,
            System.Reflection.Emit.OperandType.InlineVar => 2,
            System.Reflection.Emit.OperandType.InlineI8 or System.Reflection.Emit.OperandType.InlineR => 8,
            System.Reflection.Emit.OperandType.InlineSwitch => i + 4 <= il.Length ? checked(4 + 4 * BitConverter.ToInt32(il, i)) : throw new BadImageFormatException("truncated switch"),
            System.Reflection.Emit.OperandType.InlineBrTarget or System.Reflection.Emit.OperandType.InlineField or System.Reflection.Emit.OperandType.InlineI or System.Reflection.Emit.OperandType.InlineMethod or System.Reflection.Emit.OperandType.InlineSig or System.Reflection.Emit.OperandType.InlineString or System.Reflection.Emit.OperandType.InlineTok or System.Reflection.Emit.OperandType.InlineType or System.Reflection.Emit.OperandType.ShortInlineR => 4,
            _ => throw new BadImageFormatException($"unsupported operand {op.OperandType}")
        };
        if (len < 0 || i + len > il.Length) throw new BadImageFormatException("truncated operand");
        if (op.OperandType is System.Reflection.Emit.OperandType.InlineMethod or System.Reflection.Emit.OperandType.InlineField or System.Reflection.Emit.OperandType.InlineTok) {
            int token = BitConverter.ToInt32(il, i);
            var h = System.Reflection.Metadata.Ecma335.MetadataTokens.EntityHandle(token);
            if (h.Kind == HandleKind.MethodSpecification) h = md.GetMethodSpecification((MethodSpecificationHandle)h).Method;
            string n = h.Kind switch {
                HandleKind.FieldDefinition => md.GetString(md.GetFieldDefinition((FieldDefinitionHandle)h).Name),
                HandleKind.MethodDefinition => md.GetString(md.GetMethodDefinition((MethodDefinitionHandle)h).Name),
                HandleKind.MemberReference => md.GetString(md.GetMemberReference((MemberReferenceHandle)h).Name),
                _ => null
            };
            if (n is not null && badNames.Any(name => n.Contains(name, StringComparison.Ordinal))) references++;
        }
        i += len;
    }
}
if (references != 0) throw new Exception($"Unexpected known hook IL references: {references}");
Console.WriteLine($"PASS {args[1]} IL: bodies={bodyCount} instructions={instructions} known-hook-references={references}; MethodSpec target names are inspected, signatures are not");
