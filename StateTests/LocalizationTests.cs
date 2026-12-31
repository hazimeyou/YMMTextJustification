using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Nodes;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Plugin;
using YukkuriMovieMaker.Plugin.Effects;

internal static class LocalizationTests
{
    static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    internal static void Run(Action<string, Action> test, Func<TextJustificationEffect, string> save,
        Func<string, TextJustificationEffect> load, bool withoutEnglish)
    {
        var effect = typeof(TextJustificationEffect);
        var plugin = effect.Assembly.ExportedTypes.Single(t => typeof(ILocalizePlugin).IsAssignableFrom(t));
        var localizer = (ILocalizePlugin)Activator.CreateInstance(plugin)!;
        var old = Texts.Culture;
        var video = effect.GetCustomAttribute<VideoEffectAttribute>()!;
        var settings = effect.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(p => p.Name != nameof(TextJustificationEffect.Label)).ToArray();
        var choices = settings.Select(p => p.PropertyType).Where(t => t.IsEnum).Distinct()
            .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public)).ToArray();
        // Read the same cached metadata before and after switches, including back to Japanese.
        var displays = settings.Cast<MemberInfo>().Concat(choices)
            .Select(m => (Member: m, Display: m.GetCustomAttribute<DisplayAttribute>()!)).ToArray();
        try
        {
            if (!withoutEnglish) test("Localization: complete resources, same build and assembly identity", () =>
            {
                var en = CultureInfo.GetCultureInfo("en");
                var satellite = effect.Assembly.GetSatelliteAssembly(en);
                string? Info(Assembly a) => a.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
                Require(satellite.GetName().CultureName == "en" && satellite.GetName().Version == effect.Assembly.GetName().Version &&
                    Info(satellite) is { Length: > 0 } version && version == Info(effect.Assembly), "English satellite version");
                Require(satellite.GetManifestResourceNames().SequenceEqual(["YMMTextJustification.Texts.en.resources"])
                    && satellite.GetTypes().Length == 0, "Unexpected satellite content");
                var keys = plugin.GetProperties(BindingFlags.Public | BindingFlags.Static)
                    .Where(p => p.PropertyType == typeof(string)).Select(p => p.Name).ToHashSet();
                foreach (var culture in new[] { CultureInfo.InvariantCulture, en })
                {
                    var raw = Texts.ResourceManager.GetResourceSet(culture, true, false)!;
                    var values = raw.Cast<DictionaryEntry>().ToDictionary(d => (string)d.Key, d => (string?)d.Value);
                    Require(keys.Count == 81 && keys.SetEquals(values.Keys), "Resource keys in " + culture.Name);
                    foreach (var (key, value) in values)
                        Require(!string.IsNullOrWhiteSpace(value) && value != key, "Untranslated key " + key);
                }
            });

            foreach (string language in withoutEnglish ? new[] { "en-US" } : ["ja-JP", "en-US", "en-GB", "en", "fr-FR", "ja-JP"])
            {
                bool english = !withoutEnglish && language.StartsWith("en", StringComparison.Ordinal);
                string Select(string ja, string en) => english ? en : ja;
                test($"Localization: {language} -> {Select("ja", "en")} effect, search, 28 settings, 19 options, 14 tips, 3 groups", () =>
                {
                    localizer.SetCulture(CultureInfo.GetCultureInfo(language));
                    Require(Texts.CurrentCulture == Select("ja-jp", "en-us"), "Language selection");
                    Require(localizer.Name == Select("YMMTextJustification（多言語対応）", "YMMTextJustification (Localization)"), "Localizer name");
                    Require(video.GetName() == Select("YMMTextJustification（文字の均等配置）", "YMMTextJustification (Text Justification)")
                        && video.GetCategories().SequenceEqual([Select("テキスト", "Text")]), "Effect list");
                    var keywords = video.GetKeywords();
                    Require(keywords.Contains(Select("均等割付", "Justify")) && keywords.Contains(Select("字間", "Letter spacing")), "Search");
                    Require(settings.Length == 28 && choices.Length == 19, "Missing settings or enum values");
                    foreach (var (member, d) in displays)
                    {
                        string key = member is FieldInfo ? member.DeclaringType!.Name + member.Name : member.Name + "Name";
                        Require(d.ResourceType == plugin && d.Name == key && d.GetName() == Texts.GetString(key), key);
                        if (d.Description != null)
                            Require(d.Description == member.Name + "Description" && !string.IsNullOrWhiteSpace(d.GetDescription()), member.Name);
                    }
                    Require(displays.Count(x => x.Display.GetDescription() != null) == 14, "Descriptions");
                    var groups = displays.Select(x => x.Display.GetGroupName()).OfType<string>().ToHashSet();
                    Require(groups.SetEquals([Select("基準文字配置", "Marker alignment"), Select("例外行", "Line exceptions"),
                        Select("テキスト折り返し", "Text wrapping")]), "Setting groups");
                    string Label(string key) => displays.Single(x => x.Display.Name == key).Display.GetName()!;
                    Require(Label("ModeName") == Select("配置基準", "Alignment mode") &&
                        Label("ModeAnchor") == Select("基準文字に合わせる", "Align to marker") &&
                        Label("WrapBasisNone") == Select("折り返さない", "No wrapping"), "Main settings");
                    Require(Texts.ExceptionNumbersDescription.Contains("1-3,5,8-10"), "CSV examples");
                    CheckUnit(Select("番目", "occ."));
                    CheckLayoutErrors(Select);
                });
            }
            if (!withoutEnglish) test("Localization: SDK JSON is independent of the UI language", () =>
            {
                var item = new TextJustificationEffect { Mode = Mode.Anchor, Marker = "：", UseExceptions = true,
                    ExceptionMatch = MatchKind.StartsWith, ExceptionText = "例外 ABC", WrapBasis = WrapBasis.FixedWidth };
                localizer.SetCulture(CultureInfo.GetCultureInfo("ja-JP"));
                string original = save(item);
                localizer.SetCulture(CultureInfo.GetCultureInfo("en-US"));
                var restored = load(original);
                Require(restored.Marker == "：" && restored.ExceptionText == "例外 ABC" && restored.Mode == Mode.Anchor &&
                    restored.Label == "YMMTextJustification", "User content or type changed");
                Require(JsonNode.DeepEquals(JsonNode.Parse(original), JsonNode.Parse(save(restored))), "SDK JSON changed");
            });
        }
        finally { Texts.Culture = old; }
    }

    static void CheckLayoutErrors(Func<string, string, string> select)
    {
        void Reject(Mode mode, Line[] lines, string ja, string en, string? parameter = null)
        {
            try { TextJustificationCalculator.Calculate(lines, mode, double.NaN, true, 10); }
            catch (ArgumentException e)
            {
                Require(e.ParamName == parameter && e.Message.StartsWith(select(ja, en), StringComparison.Ordinal), e.Message);
                return;
            }
            throw new InvalidOperationException("Unexpectedly accepted input: " + en);
        }
        Reject(Mode.FixedWidth, [], "指定幅が無効です。", "Invalid fixed width");
        Reject(Mode.Anchor, [], "基準文字に合わせるには基準文字の設定が必要です。", "Anchor mode requires marker settings", "mode");
        Reject((Mode)999, [], "配置基準または追加間隔の上限が無効です。", "Invalid mode or spacing limit");
        Reject(Mode.Normal, [new("A", [new("B", 1)], BreakKind.Explicit)],
            "計測した文字のまとまりが無効です。", "Invalid measured clusters");
        Reject(Mode.Normal, [new("e\u0301", [new("e", 1), new("\u0301", 0)], BreakKind.Explicit)],
            "計測の区切りが文字の途中にあります。", "Cluster splits a text element");
        Reject(Mode.Normal, [new("AB", [new("A", double.MaxValue), new("B", double.MaxValue)], BreakKind.Explicit)],
            "計測した行幅が対応範囲を超えています。", "Measured line width exceeds the supported numeric range", "lines");
    }

    // SetBindings resolves the resource. UnitText alone is only the key. No window or host is started.
    static void CheckUnit(string expected)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var item = new TextJustificationEffect();
                var property = item.GetType().GetProperty(nameof(item.Occurrence))!;
                var editor = property.GetCustomAttribute<TextBoxSliderAttribute>()!;
                var control = (TextBoxSlider)editor.Create();
                try
                {
                    editor.SetBindings(control, item, item, property);
                    Require(control.Unit == expected, $"Unit: {control.Unit}, expected {expected}");
                }
                finally { editor.ClearBindings(control); }
            }
            catch (Exception e) { failure = e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure != null) throw new InvalidOperationException("Occurrence editor", failure);
    }
}
