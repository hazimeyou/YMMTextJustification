using System.Globalization;
using System.Diagnostics;
using YMMTextJustification.Layout;

int failed = 0, passed = 0;
void Test(string name, Action test) { try { test(); Console.WriteLine($"PASS {name}"); passed++; } catch (Exception e) { Console.WriteLine($"FAIL {name}: {e.Message}"); failed++; } }
void Check(bool ok) { if (!ok) throw new Exception("assertion failed"); }
Line L(string s, BreakKind b = BreakKind.ParagraphEnd) => new(s, StringInfo.GetTextElementEnumerator(s).AsElements().Select(x => new Cluster(x, x == "W" ? 2 : 1)).ToArray(), b);
LayoutResult Calc(Line[] l, Mode mode = Mode.LongestLine, bool last = true, double? width = null, double max = 100) => TextJustificationCalculator.Calculate(l, mode, width, last, max);
Test("T01 one line", () => Check(Calc([L("abc")]).Target == 3));
Test("T02 equal", () => Check(Calc([L("ab"), L("cd")]).Lines[0].Adjustment == 0));
Test("T03 short long", () => Check(Calc([L("ab"), L("abcd")]).Lines[0].FinalWidth == 4));
Test("T04 three lines", () => Check(Calc([L("ab"), L("abc"), L("abcd")]).Lines.All(x => x.FinalWidth == 4)));
Test("T05 empty", () => Check(Calc([L(""), L("abc")]).Lines[0].Diagnostic != null));
Test("T06 blank", () => Check(Calc([L("")]).Target == 0));
Test("T07 single", () => Check(Calc([L("a"), L("abc")]).Lines[0].Diagnostic != null));
Test("T08 punctuation", () => Check(L("日本、語。").Clusters.Count == 5));
Test("T09 mixed", () => Check(L("日本abc").Clusters.Count == 5));
Test("T10 proportional simulated advances", () => Check(Calc([L("Wi"), L("iii")]).Lines[0].Width == 3));
Test("T11 full half", () => Check(L("ＡA").Clusters.Count == 2));
Test("T12 emoji ZWJ", () => Check(L("👩‍💻😀").Clusters.Count == 2));
Test("T13 combining", () => Check(L("e\u0301x").Clusters.Count == 2));
Test("T14 explicit newline", () => Check(TextJustificationCalculator.SplitLines("a\r\nb")[0].Break == BreakKind.Explicit));
Test("T15 trailing spaces", () => Check(L("a  ").Clusters.Count == 3));
Test("T16 fixed", () => Check(Calc([L("ab")], Mode.FixedWidth, width: 6).Lines[0].FinalWidth == 6));
Test("T17 longest", () => Check(Calc([L("ab"), L("abc")]).Target == 3));
Test("T18 last excluded", () => Check(Calc([L("ab", BreakKind.Explicit), L("ab"), L("abcd")], last:false).Lines[0].FinalWidth == 4 && Calc([L("ab", BreakKind.Explicit), L("ab"), L("abcd")], last:false).Lines[1].FinalWidth == 2));
Test("T19 limit", () => Check(Calc([L("ab")], Mode.FixedWidth, width: 20, max: 2).Lines[0].Diagnostic == "spacing limit reached"));
Test("T20 negative", () => Check(Calc([L("abcd")], Mode.FixedWidth, width: 2).Lines[0].Diagnostic!.StartsWith("overflow")));
Test("T22 repeated", () => Check(Calc([L("ab")], Mode.FixedWidth, width: 5).Lines[0].FinalWidth == Calc([L("ab")], Mode.FixedWidth, width: 5).Lines[0].FinalWidth));
Test("T23 changed", () => Check(Calc([L("abc")]).Target != Calc([L("ab")]).Target));
Test("paragraph blank separator", () => { var p = TextJustificationCalculator.SplitLines("a\nb\n\nc\nd"); Check(p[0].Break == BreakKind.Explicit && p[1].Break == BreakKind.ParagraphEnd && p[3].Break == BreakKind.Explicit && p[4].Break == BreakKind.ParagraphEnd); });
Test("soft wrap intermediate", () => Check(Calc([L("ab", BreakKind.SoftWrap), L("abc")], last:false).Lines[0].FinalWidth == 3));
Test("single-line paragraph", () => Check(Calc([L("ab"), L("abcd")], last:false).Lines[0].FinalWidth == 2));
Test("reject broken grapheme", () => { try { Calc([new Line("e\u0301", [new("e", 1), new("\u0301", 1)], BreakKind.ParagraphEnd)]); throw new Exception("accepted"); } catch (ArgumentException) { } });
Test("normal", () => Check(Calc([L("ab")], Mode.Normal).Lines[0].FinalWidth == 2));
Test("R10 overflow finite advances", () => { try { Calc([new Line("ab", [new("a", double.MaxValue),new("b",double.MaxValue)], BreakKind.ParagraphEnd)]); throw new Exception("overflow accepted"); } catch (ArgumentException) { } });
Test("R10 explicit LF and CRLF", () => { var a=TextJustificationCalculator.SplitLines("a\nb"); var b=TextJustificationCalculator.SplitLines("a\r\nb"); Check(a.SequenceEqual(b) && a[0].Break==BreakKind.Explicit); });
Test("R10 final newline and blank paragraphs", () => {var p=TextJustificationCalculator.SplitLines("a\n\nb\n"); Check(p.Count==4 && p[0].Break==BreakKind.ParagraphEnd && p[2].Break==BreakKind.ParagraphEnd && p[3].Text=="");});
Test("R10 original spaces preserved", () => {var x="  日本 A　 ";var l=L(x);Check(string.Concat(l.Clusters.Select(c=>c.Text))==x);});
Test("R10 ZWJ and combining not split", () => {var l=L("👩‍💻e\u0301😀");Check(l.Clusters.Count==3 && string.Concat(l.Clusters.Select(c=>c.Text))==l.Text);});
Test("R10 fixed width overflow no compression", () => {var r=Calc([L("abcd")],Mode.FixedWidth,width:1);Check(r.Lines[0].FinalWidth==4 && r.Lines[0].Adjustment==0 && r.Lines[0].Diagnostic=="overflow: compression disabled");});
Test("R10 empty line target and last-line", () => {var r=Calc([L("ab",BreakKind.Explicit),L(""),L("abc")],last:false); Check(r.Target==3 && r.Lines[0].FinalWidth==3 && r.Lines[1].FinalWidth==0);});
Test("R10 single line excluded", () => {var r=Calc([L("ab")],Mode.FixedWidth,last:false,width:10);Check(r.Target==10 && r.Lines[0].FinalWidth==2);});
Test("R10 ineligible boundaries", () => {var line=new Line("abc",[new("a",1,false),new("b",1,true),new("c",1)],BreakKind.Explicit);var r=Calc([line],Mode.FixedWidth,width:5);Check(r.Lines[0].Adjustment==2 && r.Lines[0].Positions.SequenceEqual(new double[]{0,1,4}));});
Test("R10 invalid spacing", () => {try {Calc([L("ab")],Mode.FixedWidth,width:5,max:double.PositiveInfinity);throw new Exception("invalid accepted");}catch(ArgumentException){}});
Test("R10 long input", () => {var t=new string('あ',10000);var line=L(t);var r=Calc([line]);Check(line.Clusters.Count==10000 && r.Lines[0].Width==10000 && r.Lines[0].Positions.Length==10000);});
Test("R10 finite fixed target rejected", () => {try {Calc([L("ab")],Mode.FixedWidth,width:double.NaN);throw new Exception("invalid accepted");}catch(ArgumentException){}});
var wrap = new WrapOptions(WrapBasis.FixedWidth, 4, 0, true, true, true, false, false);
string[] Wrap(string text, double width, WrapOptions options)
{
    var clusters = L(text).Clusters;
    return TextWrapping.Split(clusters, width, options)
        .Select(range => string.Concat(clusters.Skip(range.Start.Value).Take(range.End.Value - range.Start.Value).Select(c => c.Text)))
        .ToArray();
}
Test("wrapping uses width basis and subtracts both margins", () => {
    var lines = new[] { L("abcd  "), L("abcdefgh"), L("abcde　"), L("  ") };
    Check(TextWrapping.GetWidth(lines, wrap with { Basis = WrapBasis.LongestLine, Margin = 1 }) == 6);
    Check(TextWrapping.GetWidth(lines, wrap with { Basis = WrapBasis.ShortestLine, Margin = .5 }) == 3);
    Check(TextWrapping.GetWidth(lines, wrap with { Width = 9, Margin = 2 }) == 5);
});
Test("wrapping avoids typographic breaks and keeps English words when they fit", () => {
    Check(Wrap("あ「いう", 2, wrap).SequenceEqual(new[] { "あ", "「い", "う" }));
    Check(Wrap("あいABCえ", 4, wrap).SequenceEqual(new[] { "あい", "ABCえ" }));
    Check(Wrap("あいABCえ", 4, wrap with { KeepWords = false }).SequenceEqual(new[] { "あいAB", "Cえ" }));
    Check(Wrap("あ、いうえお", 4, wrap with { BreakAfterPunctuation = true }).SequenceEqual(new[] { "あ、", "いうえお" }));
});
Test("wrapping keeps oversized clusters and whitespace without losing text", () => {
    Check(Wrap("👩‍💻e\u0301 あ", 1, wrap).SequenceEqual(new[] { "👩‍💻", "e\u0301 ", "あ" }));
    Check(Wrap("WW", 1, wrap).SequenceEqual(new[] { "W", "W" }));
});
Test("exceptions use one-based numbers and inclusive ranges", () => {
    int[] Rows(string numbers) {
        var rule = new LineExceptions(numbers, MatchKind.Exact, "");
        return Enumerable.Range(0, 12).Where(i => rule.MatchesNumber(i)).ToArray();
    }
    Check(Rows("1").SequenceEqual([1]));
    Check(Rows("1,3,5").SequenceEqual([1, 3, 5]));
    Check(Rows("1-3").SequenceEqual([1, 2, 3]));
    Check(Rows("1-3,5,8-10").SequenceEqual([1, 2, 3, 5, 8, 9, 10]));
    Check(Rows(" 8 - 10 , 3,3,1-4,3-5,9,9-9,20").SequenceEqual([1, 2, 3, 4, 5, 8, 9, 10]));
    Check(Rows("0,-1,5-2,1-2-3,7-,+3,1.2,5b,6\0,1-2147483648,１２,,4").SequenceEqual([4]));
});
Test("exceptions bound parsing and never expand large ranges", () => {
    var rule = new LineExceptions("3-2147483647," + new string('9', 50000), MatchKind.Exact, null);
    Check(!rule.MatchesNumber(2) && rule.MatchesNumber(3) && rule.MatchesNumber(int.MaxValue));
    rule = new("1," + new string('9', 100000), MatchKind.Exact, "見出し");
    Check(!rule.MatchesNumber(1) && rule.MatchesText("見出し"));
});
Test("exceptions ignore blank conditions and unknown comparison modes", () => {
    foreach (var value in new string?[] { null, "", "  " })
        Check(!new LineExceptions(value, MatchKind.Contains, value).MatchesText("a  b"));
    var unknown = new LineExceptions("2", (MatchKind)999, "a");
    Check(!unknown.MatchesText("a") && unknown.MatchesNumber(2));
});
Test("exception numbers and text can match independently or together", () => {
    var rule = new LineExceptions("2,3", MatchKind.Exact, "Sensor Status");
    Check(rule.MatchesText("Sensor Status") && rule.MatchesNumber(2) && rule.MatchesNumber(3));
    Check(!rule.MatchesText("sensor status") && !rule.MatchesText("Sensor Status "));
    var prefix = new LineExceptions(null, MatchKind.StartsWith, "©");
    Check(prefix.MatchesText("© 2026 テスト") && !prefix.MatchesText("Copyright © 2026"));
    var contains = new LineExceptions("", MatchKind.Contains, "©");
    Check(contains.MatchesText("Copyright © 2026") && !contains.MatchesText(""));
});
Test("text exceptions follow insertions and deletions including empty and trailing lines", () => {
    var rule = new LineExceptions(null, MatchKind.Exact, "気象情報");
    foreach (var text in new[] { "気象情報\n本文", "追加\n\n気象情報\n本文\n", "本文\n気象情報\n" })
    {
        var lines = TextJustificationCalculator.SplitLines(text);
        Check(lines.Where(line => rule.MatchesText(line.Text)).Single().Text == "気象情報");
    }
});
foreach (string mark in new[] { "。\uFE00", "，\uFE01", "！\uFE0F", "、\U000E0100" })
{
    Test($"REV-001 punctuation U+{(int)mark[0]:X4} + U+{char.ConvertToUtf32(mark, 1):X4}", () => {
        var line = L("春" + mark + "秋冬");
        var kept = YMMTextJustification.SpacingPolicy.Apply(line, true);
        Check(kept.Clusters.Select(c => c.EligibleAfter).SequenceEqual([false, false, true, true]));
        Check(kept.Clusters[1].Text == mark && YMMTextJustification.SpacingPolicy.Apply(line, false).Clusters.All(c => c.EligibleAfter));
    });
}
Test("REV-001 preferred break follows punctuation with a selector", () =>
    Check(Wrap("春。\uFE00秋冬", 3, wrap with { BreakAfterPunctuation = true }).SequenceEqual(["春。\uFE00", "秋冬"])));
Test("REV-003 decomposed word is kept intact unless disabled", () => {
    const string word = "Ae\u0301B";
    Check(Wrap("春" + word, 3, wrap).SequenceEqual(["春", word]));
    Check(Wrap("春" + word, 3, wrap with { KeepWords = false }).SequenceEqual(["春Ae\u0301", "B"]));
    Check(Wrap("春AéB", 3, wrap).SequenceEqual(["春", "AéB"]));
});
Test("REV-003 trailing marks on a multi-character cluster use the last base", () => {
    var groups = new Cluster[] { new("秋", 1), new("春e\u0301\u0323", 2), new("B", 1) };
    Check(TextWrapping.Split(groups, 3, wrap).SequenceEqual(new Range[] { 0..1, 1..3 }));
});
Test("OPT cluster walk agrees with Unicode boundaries at every possible split", () => {
    foreach (string value in new[] { "fi春e\u0301秋", "A👩‍💻B", "日\U000E0100本\uFE00", "🇯🇵🇰🇷🇨🇳", "ｶﾞ\r\n나한", "e\u0301\u0323!" })
    {
        var valid = StringInfo.ParseCombiningCharacters(value);
        for (int i = 1; i < value.Length; i++)
        {
            var split = new Line(value, [new Cluster(value[..i], 1), new Cluster(value[i..], 2)], BreakKind.Explicit);
            bool accepted;
            try { accepted = Calc([split]).Target == 3; }
            catch (ArgumentException) { accepted = false; }
            Check(accepted == valid.Contains(i));
        }
    }
});
Console.WriteLine($"TOTAL {passed} passed {failed} failed");
foreach (int n in new[] { 10, 100, 1000, 10000 }) { var line = L(new string('あ', n)); var input = new[] { line }; for (int i=0;i<10;i++) Calc(input, Mode.FixedWidth, width:n*1.5); const int count=100; GC.Collect(); long before=GC.GetAllocatedBytesForCurrentThread(); var sw=Stopwatch.StartNew(); for(int i=0;i<count;i++) Calc(input, Mode.FixedWidth, width:n*1.5); sw.Stop(); Console.WriteLine($"BENCH n={n} mean_ms={sw.Elapsed.TotalMilliseconds/count:F4} bytes_per_call={(GC.GetAllocatedBytesForCurrentThread()-before)/count}"); }
return failed == 0 ? 0 : 1;
static class Elements { public static IEnumerable<string> AsElements(this TextElementEnumerator e) { while(e.MoveNext()) yield return e.GetTextElement(); } }
