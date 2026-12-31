using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json.Nodes;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Plugin;
using YukkuriMovieMaker.Plugin.Update;

var dir = Environment.GetEnvironmentVariable("YMM4_DIR") ?? throw new InvalidOperationException("Set YMM4_DIR");
AssemblyLoadContext.Default.Resolving += (_, name) => {
    var path = Path.Combine(dir, name.Name + ".dll");
    return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
};
return Run(args);

[MethodImpl(MethodImplOptions.NoInlining)]
static int Run(string[] args)
{
    int passed = 0, failed = 0;
    void Test(string name, Action action) {
        try { action(); Console.WriteLine("PASS " + name); passed++; }
        catch (Exception ex) { Console.WriteLine("FAIL " + name + ": " + ex); failed++; }
    }
    void Check(bool condition) { if (!condition) throw new Exception("Assertion failed"); }
    var type = typeof(TextJustificationEffect);
    var api = type.BaseType!.Assembly.GetType("YukkuriMovieMaker.Json.Json")!;
    var encode = api.GetMethods().Single(m => m.Name == "GetJsonText" && m.IsGenericMethodDefinition).MakeGenericMethod(type);
    var decode = api.GetMethods().Single(m => m.Name == "LoadFromText" && m.IsGenericMethodDefinition).MakeGenericMethod(type);
    string Save(TextJustificationEffect effect) => (string)encode.Invoke(null, [effect, null])!;
    TextJustificationEffect Load(string json) => (TextJustificationEffect)decode.Invoke(null, [json])!;

    LocalizationTests.Run(Test, Save, Load, args is ["--without-english"]);
    if (args is ["--without-english"] or ["--localized-package"])
        return failed == 0 ? 0 : 1;

    Test("REV-035 SDK plugin and updater construction (offline)", () => {
        IPlugin plugin = new YMMTextJustificationPlugin();
#pragma warning disable CS0618 // Exercise the same pinned beta SDK contract as the plugin.
        Check(plugin.Name == "YMMTextJustification" &&
            plugin.Updater is GitHubReleasesPluginUpdater<YMMTextJustificationPlugin>);
#pragma warning restore CS0618
        Check(type.CustomAttributes.Any(a => a.AttributeType.Name == "VideoEffectAttribute"));
    });
    Test("REV-035 native command sink IID and 25 slots in Windows SDK order", () => {
        var sink = type.Assembly.GetType("YMMTextJustification.INativeTextCommandSink", true)!;
        Check(sink.GUID == new Guid("54d7898a-a061-40a7-bec7-e465bcba2c4f"));
        // ID2D1CommandSink in d2d1_1.h, after IUnknown. Also exercise marshaling in TextEffectTests.
        string[] slots = ["BeginDraw", "EndDraw", "SetAntialiasMode", "SetTags", "SetTextAntialiasMode",
            "SetTextRenderingParams", "SetTransform", "SetPrimitiveBlend", "SetUnitMode", "Clear", "DrawGlyphRun",
            "DrawLine", "DrawGeometry", "DrawRectangle", "DrawBitmap", "DrawImage", "DrawGdiMetafile", "FillMesh",
            "FillOpacityMask", "FillGeometry", "FillRectangle", "PushAxisAlignedClip", "PushLayer", "PopAxisAlignedClip", "PopLayer"];
        var methods = sink.GetMethods().OrderBy(m => m.MetadataToken).ToArray();
        Check(methods.Select(m => m.Name).SequenceEqual(slots));
        Check(methods.All(m => m.ReturnType == typeof(int) && m.MethodImplementationFlags.HasFlag(MethodImplAttributes.PreserveSig)));
        Check(methods[15].GetParameters().Select(p => p.ParameterType)
            .SequenceEqual([typeof(IntPtr), typeof(IntPtr), typeof(IntPtr), typeof(uint), typeof(uint)]));
    });
    Test("only the video effect is exported as a plugin", () => {
        Check(!type.Assembly.GetTypes().Any(t => t.GetInterfaces().Any(i => i.FullName == "YukkuriMovieMaker.Plugin.Shape.IShapePlugin")));
        Check(!type.Assembly.GetTypes().Any(t => t.Name is "TextJustificationShapeParameter" or "SegmentEditorWindow"));
        Check(type.GetCustomAttributesData().Any(a => a.AttributeType.Name == "VideoEffectAttribute"));
    });
    string[] advanced = ["IncludeSymbols", "Marker", "MarkerPosition", "Occurrence", "LeftSpacing", "RightSpacing",
        "BeforeMarker", "AfterMarker", "MissingPlacement", "UseExceptions", "ExceptionNumbers", "ExceptionMatch",
        "ExceptionText", "NumberPlacement", "TextPlacement"];
    Test("effect identity and settings remain available", () => {
        Check(type.FullName == "YMMTextJustification.TextJustificationEffect");
        Check(type.GetProperties(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance)
            .Select(p => p.Name).Order().SequenceEqual(new[] { "Label", "Mode", "Width", "MaxSpacing", "JustifyLast", "KeepPunctuation",
                "WrapBasis", "WrapWidth", "WrapMargin", "AvoidLineStart", "AvoidLineEnd", "KeepWords", "BreakAfterPunctuation", "HangPunctuation" }.Concat(advanced).Order()));
        Check((int)Mode.Normal == 0 && (int)Mode.LongestLine == 1 && (int)Mode.FixedWidth == 2 && (int)Mode.FirstLine == 3);
    });
    Test("effect defaults", () => {
        var p = new TextJustificationEffect();
        Check(p.Mode == Mode.LongestLine && p.JustifyLast && !p.KeepPunctuation && p.Width.GetFirstValue() == 400 && p.MaxSpacing.GetFirstValue() == 100);
        Check(p.WrapBasis == WrapBasis.None && p.WrapWidth.GetFirstValue() == 960 && p.WrapMargin.GetFirstValue() == 0);
        Check(p.AvoidLineStart && p.AvoidLineEnd && p.KeepWords && !p.BreakAfterPunctuation && !p.HangPunctuation);
    });
    Test("v0.2.0 SDK fixture preserves old settings, new options disabled", () => {
        var q = Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "v020.json")));
        Check(q.Mode == Mode.FixedWidth && !q.JustifyLast && q.KeepPunctuation && q.Width.GetFirstValue() == 576);
        Check(q.WrapBasis == WrapBasis.ShortestLine && q.WrapMargin.GetFirstValue() == 5);
        Check(!q.UseExceptions && !q.IncludeSymbols && q.Marker == "：" && q.MarkerPosition.GetFirstValue() == 50);
        Check(q.LeftSpacing == SideSpacing.Justify && q.RightSpacing == SideSpacing.Natural && q.Occurrence == 1);
        Check(q.MissingPlacement == RowPlacement.Preserve && q.NumberPlacement == RowPlacement.Preserve && q.TextPlacement == RowPlacement.Preserve);
    });
    Test("advanced settings and independent SDK JSON copies", () => {
        var p = new TextJustificationEffect { Mode = Mode.Anchor, Marker = "©", Occurrence = 0,
            LeftSpacing = SideSpacing.Natural, RightSpacing = SideSpacing.Justify, BeforeMarker = 3, AfterMarker = 7.5,
            MissingPlacement = RowPlacement.Center, UseExceptions = true, ExceptionNumbers = "1,3-6",
            ExceptionMatch = MatchKind.StartsWith, ExceptionText = "場所", NumberPlacement = RowPlacement.Right, TextPlacement = RowPlacement.Left,
            IncludeSymbols = true };
        p.MarkerPosition.SetFirstValue(37.5);
        var q = Load(Save(p));
        Check(q.Mode == Mode.Anchor && q.Marker == "©" && q.MarkerPosition.GetFirstValue() == 37.5 && q.Occurrence == 0);
        Check(q.LeftSpacing == SideSpacing.Natural && q.RightSpacing == SideSpacing.Justify);
        Check(q.BeforeMarker == 3 && q.AfterMarker == 7.5 && q.MissingPlacement == RowPlacement.Center);
        Check(q.UseExceptions && q.ExceptionNumbers == "1,3-6" && q.ExceptionMatch == MatchKind.StartsWith);
        Check(q.ExceptionText == "場所" && q.NumberPlacement == RowPlacement.Right && q.TextPlacement == RowPlacement.Left && q.IncludeSymbols);
        p.MarkerPosition.SetFirstValue(50);
        Check(q.MarkerPosition.GetFirstValue() == 37.5);
        foreach (var name in advanced)
        {
            var attributes = type.GetProperty(name)!.GetCustomAttributes().Select(a => a.GetType().Name).ToList();
            Check(attributes.Contains("DisplayAttribute"));
            Check(attributes.Any(a => a is "AnimationSliderAttribute" or "TextBoxSliderAttribute" or "TextEditorAttribute" or "EnumComboBoxAttribute" or "ToggleSliderAttribute"));
            if (name is not ("IncludeSymbols" or "UseExceptions")) Check(attributes.Contains("ShowPropertyEditorWhenAttribute"));
        }
    });
    Test("instance independence", () => {
        var p = new TextJustificationEffect(); var q = new TextJustificationEffect();
        p.Mode = Mode.FixedWidth; p.Width.SetFirstValue(723); p.KeepPunctuation = true;
        Check(q.Mode == Mode.LongestLine && q.Width.GetFirstValue() == 400 && !q.KeepPunctuation);
    });
    foreach (var mode in Enum.GetValues<Mode>()) Test("SDK synthetic JSON all settings: " + mode, () => {
        var p = new TextJustificationEffect { Mode = mode, KeepPunctuation = true, JustifyLast = false };
        p.Width.SetFirstValue(723); p.MaxSpacing.SetFirstValue(37);
        var q = Load(Save(p));
        Check(q.Mode == mode && q.KeepPunctuation && !q.JustifyLast && q.Width.GetFirstValue() == 723 && q.MaxSpacing.GetFirstValue() == 37);
        p.Width.SetFirstValue(200); Check(q.Width.GetFirstValue() == 723);
    });
    Test("missing and unknown settings retain SDK defaults", () => {
        var node = JsonNode.Parse(Save(new TextJustificationEffect()))!.AsObject();
        node.Remove("Width"); node.Remove("Mode"); node.Remove("KeepPunctuation"); node["UnknownSetting"] = 42;
        foreach (string property in new[] { "WrapBasis", "WrapWidth", "WrapMargin", "AvoidLineStart", "AvoidLineEnd",
            "KeepWords", "BreakAfterPunctuation", "HangPunctuation" })
            node.Remove(property);
        var q = Load(node.ToJsonString());
        Check(q.Width.GetFirstValue() == 400 && q.Mode == Mode.LongestLine && !q.KeepPunctuation);
        Check(q.WrapBasis == WrapBasis.None && q.WrapWidth.GetFirstValue() == 960 && q.WrapMargin.GetFirstValue() == 0);
        Check(q.AvoidLineStart && q.AvoidLineEnd && q.KeepWords && !q.BreakAfterPunctuation && !q.HangPunctuation);
    });
    Test("SDK JSON preserves wrapping settings", () => {
        var p = new TextJustificationEffect { WrapBasis = WrapBasis.FixedWidth, AvoidLineStart = false,
            AvoidLineEnd = false, KeepWords = false, BreakAfterPunctuation = true, HangPunctuation = true };
        p.WrapWidth.SetFirstValue(723);
        p.WrapMargin.SetFirstValue(20);
        var q = Load(Save(p));
        Check(q.WrapBasis == p.WrapBasis && q.WrapWidth.GetFirstValue() == 723 && q.WrapMargin.GetFirstValue() == 20);
        Check(!q.AvoidLineStart && !q.AvoidLineEnd && !q.KeepWords && q.BreakAfterPunctuation && q.HangPunctuation);
    });
    Test("malformed JSON is rejected without changing original", () => {
        var p = new TextJustificationEffect(); var original = Save(p); bool rejected = false;
        try { Load("{"); } catch (TargetInvocationException) { rejected = true; }
        Check(rejected && Save(p) == original);
    });
    Test("enum values survive synthetic roundtrip without mutation", () => {
        var p = new TextJustificationEffect { Mode = (Mode)999 }; var q = Load(Save(p));
        Check((int)q.Mode == 999); // The renderer/calculator validates undefined modes separately.
    });
    Test("repeated independent restores", () => {
        var p = new TextJustificationEffect(); p.Width.SetFirstValue(456); p.MaxSpacing.SetFirstValue(22);
        for (int i = 0; i < 10; i++) p = Load(Save(p));
        Check(p.Width.GetFirstValue() == 456 && p.MaxSpacing.GetFirstValue() == 22);
    });
    foreach (var kind in new[] { AnimationType.直線移動, AnimationType.加減速移動 }) Test("SDK JSON Animation and manual context reconnect: " + kind, () => {
        var p = new TextJustificationEffect();
        var keys = new KeyFrames();
        p.SetKeyFrames(keys);
        foreach (int frame in new[] { 20, 60, 100 }) keys.Insert(frame);
        p.SetAnimationParameters(120, 30);
        p.BeginEdit();
        p.Width.AnimationType = kind; p.MaxSpacing.AnimationType = kind; p.MarkerPosition.AnimationType = kind;
        p.EndEditAsync().GetAwaiter().GetResult();
        for (int i = 0; i < p.Width.Values.Count; i++) p.Width.Values[i].Value = 200 + 100 * i;
        for (int i = 0; i < p.MaxSpacing.Values.Count; i++) p.MaxSpacing.Values[i].Value = 10 + 10 * i;
        for (int i = 0; i < p.MarkerPosition.Values.Count; i++) p.MarkerPosition.Values[i].Value = 10 + 10 * i;
        var q = Load(Save(p));
        q.SetKeyFrames(keys); q.SetAnimationParameters(120, 30);
        foreach (var pair in new[] { (p.Width, q.Width), (p.MaxSpacing, q.MaxSpacing), (p.MarkerPosition, q.MarkerPosition) }) {
            Check(pair.Item1.AnimationType == pair.Item2.AnimationType && pair.Item1.Values.Select(v => v.Value).SequenceEqual(pair.Item2.Values.Select(v => v.Value)));
            var samples = new List<double>();
            foreach (int frame in new[] { 0, 15, 30, 60, 90, 119 }) {
                double original = pair.Item1.GetValue(frame, 120, 30), restored = pair.Item2.GetValue(frame, 120, 30);
                Check(double.IsFinite(original) && double.IsFinite(restored) && Math.Abs(original - restored) < 1e-9);
                samples.Add(original);
            }
            Check(samples.Distinct().Count() > 1);
        }
    });
    Console.WriteLine($"TOTAL {passed} passed {failed} failed; synthetic SDK contract only; YMM4 save/reload NOT_RUN");
    return failed == 0 ? 0 : 1;
}
