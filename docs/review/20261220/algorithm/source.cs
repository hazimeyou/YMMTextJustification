using System.IO;
using System.Numerics;
using System.Text.Json;
using YMMTextJustification;
using YMMTextJustification.Layout;

// Presegmented synthetic shaping fixtures. Never use product measurements to compute expected values.
const int seed = 20261220, caseCount = 12500;
var random = new Random(seed);
string[] tokens = [
    "あ","カ","春","秋","A","z","0","9","Ａ","９","、","。","，","．","！","？","!","?","：",":","；",";",
    "「","」","(",")","©","→"," ","　","\t","e\u0301","か\u3099","𠮷","😀","👩‍💻","葛\U000E0100",
    "ｶﾞ","你","안","한","fi","ffi","☕\uFE0F","ع","ش"
];
decimal[] caps = [0, .125m, 1.7m, 5, 17.5m, 100, 1000];
decimal[] widths = [0, 1, 33.3m, 96, 250, 400, 900.75m, 1920, 3840, 10000];
decimal[] percents = [0, 1, 25, 33.3m, 50, 75, 99, 100];
T Pick<T>(T[] values) => values[random.Next(values.Length)];
bool Coin() => random.Next(2)==1;
var counts = new SortedDictionary<string,int>();
void Count(string key,int amount=1) => counts[key]=counts.GetValueOrDefault(key)+amount;
var seen = new HashSet<string>();
double maxPositionError=0, maxEndError=0, maxDoubleError=0;
const double planTolerance=.01, layoutTolerance=1e-8;
var differences = new List<object>();
for (int n=0;n<caseCount;n++)
{
    Mode mode=(Mode)(n%5);
    decimal width=Pick(widths), cap=Pick(caps);
    bool keep=Coin(), last=Coin(), exceptions=Coin();
    decimal align=Pick(new decimal[]{0,.5m,1}), common=random.Next(-1000,1001);
    int rowCount=random.Next(1,7);
    string marker=Pick(new[]{"：","春","👩‍💻","e\u0301","©",":"});
    int occurrence=random.Next(4);
    decimal before=Pick(caps), after=Pick(caps), percent=Pick(percents);
    SideSpacing left=(SideSpacing)random.Next(2), right=(SideSpacing)random.Next(2);
    RowPlacement missing=(RowPlacement)random.Next(5);
    RowPlacement byNumber=(RowPlacement)random.Next(5), byText=(RowPlacement)random.Next(5);
    var numberSpec = Pick(new (string text,int[] included)[]{
        ("1,3-4,3",[1,3,4]),("2", [2]),("2-2147483647",[2,3,4,5,6]),
        ("-3,0,9-2,5,bad",[5]),("1-2,4,1-3",[1,2,3,4]),("",[])
    });
    var kind=(MatchKind)random.Next(3);
    var rows=new List<Piece[]>();
    for (int i=0;i<rowCount;i++)
    {
        int length=random.Next(1,26);
        decimal size=Pick(new decimal[]{8,16,24,32,48,80});
        var pieces=new Piece[length];
        for (int j=0;j<length;j++)
        {
            string token=mode==Mode.Anchor && random.Next(5)==0 ? marker : Pick(tokens);
            if (j==0 && random.Next(5)==0) token="春";
            seen.Add(token);
            decimal advance=random.Next(40)==0 ? 0 : size*random.Next(2,13)/8m+random.Next(5)/8m;
            pieces[j]=new(token,advance,(token is "👩‍💻" or "か\u3099" or "ｶﾞ") && Coin());
        }
        rows.Add(pieces);
    }
    var natural=rows.Select(row=>row.Sum(p=>p.Width)).ToArray();
    // Equal widths and single rows do not identify the alignment. The documented default is left.
    if(natural.Distinct().Count()==1) align=0;
    decimal target=mode switch {
        Mode.FixedWidth or Mode.Anchor => width, Mode.FirstLine=>natural[0], _=>natural.Max()
    };
    Count("mode_"+mode);
    Count("align_"+align.ToString(System.Globalization.CultureInfo.InvariantCulture));
    Count("cases");
    var runs=new List<GlyphRunMetrics>();
    var groups=new List<DisplayLine>();
    var allGlyphs=new List<(int row,int index,decimal within)>();
    var markerIndex=new int[rowCount];
    var requests=new RowPlacement?[rowCount];
    decimal min=0, available=target;
    var settings=mode==Mode.Anchor || exceptions ? new RowSettings(
        mode==Mode.Anchor ? new(marker,(double)percent,occurrence,left,right,(double)before,(double)after,missing):null,
        exceptions ? new(numberSpec.text,kind,"春"):null,byNumber,byText) : null;
    for (int i=0;i<rows.Count;i++)
    {
        var row=rows[i];
        string text=string.Concat(row.Select(t=>t.Token));
        bool contains=kind switch {
            MatchKind.Exact=>text=="春",MatchKind.Contains=>text.Contains('春'),_=>text[0]=='春'
        };
        RowPlacement? forced=!exceptions ? null : numberSpec.included.Contains(i+1) ? byNumber : contains ? byText : null;
        if (forced!=null) Count("rows_forced");
        if (forced==null && !last && i==rows.Count-1) forced=RowPlacement.Preserve;
        int[] occurrences=Enumerable.Range(0,row.Length).Where(j=>row[j].Token==marker).ToArray();
        int index=markerIndex[i]=mode!=Mode.Anchor || forced!=null || occurrences.Length==0 || occurrence>occurrences.Length ?
            -1 : occurrences[occurrence==0 ? ^1 : new Index(occurrence-1)];
        if(index!=-1)
        {
            Count("rows_with_marker");
            decimal l=row[..index].Sum(p=>p.Width)+(index==0?0:before);
            decimal r=row[index..].Sum(p=>p.Width)+(index==row.Length-1?0:after);
            if(l>min)min=l;
            if(target-r<available)available=target-r;
        }
        requests[i]=forced ?? (mode==Mode.Anchor ? missing : mode==Mode.Normal ? RowPlacement.Preserve : RowPlacement.Justify);
        decimal x=common-natural[i]*align;
        // Feed the same measurement fixture to the production full-plan and double-precision layers separately.
        var line=new Line(text,row.Select(t=>new Cluster(t.Token,(double)t.Width)).ToArray(),BreakKind.Explicit);
        groups.Add(new(SpacingPolicy.Apply(line,keep),(double)common,settings?.ExceptionFor(i+1,text)));
        for(int start=0;start<row.Length;)
        {
            int end=Math.Min(start+random.Next(1,9),row.Length);
            var advances=new List<float>();
            var ends=new List<int>();
            var part="";
            for(int j=start;j<end;j++)
            {
                var p=row[j];
                part+=p.Token;
                allGlyphs.Add((i,j,0));
                if (p.Multi)
                {
                    allGlyphs.Add((i,j,p.Width/2));
                    advances.Add((float)(p.Width/2));
                    advances.Add((float)(p.Width/2));
                    Count("clusters_multi_glyph");
                }
                else advances.Add((float)p.Width);
                ends.Add(part.Length);
                ends.Add(advances.Count);
            }
            runs.Add(new(new((float)x,i*100),part,100,advances.ToArray(),ends.ToArray()));
            x+=row[start..end].Sum(p=>p.Width);
            start=end;
        }
    }
    var actual=GlyphSpacing.Plan(runs,mode,(double)width,(double)cap,last,keep,null,settings);
    var exact=RowLayout.Calculate(groups,(double)align,mode,(double)width,(double)cap,last,settings);
    var expected=new decimal[rowCount][];
    decimal origin=common-target*align;
    decimal column=origin+Math.Max(min,Math.Min(available,target*percent/100));
    for(int i=0;i<rows.Count;i++)
    {
        var row=rows[i];
        int m=markerIndex[i];
        if(m>=0)
        {
            var l=Reference(row[..m],column-before,1,left==SideSpacing.Justify ? column-before-origin:0,cap,keep);
            var r=Reference(row[(m+1)..],column+row[m].Width+after,0,right==SideSpacing.Justify?
                origin+target-column-row[m].Width-after:0,cap,keep);
            expected[i]=[..l,column,..r];
        }
        else
        {
            decimal? placement=requests[i] switch {
                RowPlacement.Left=>0, RowPlacement.Center=>.5m, RowPlacement.Right=>1, _=>null
            };
            expected[i]=Reference(row,placement==null?common:origin+placement.Value*target,
                placement??align,requests[i]==RowPlacement.Justify?target:0,cap,keep);
        }
        for(int j=0;j<row.Length;j++)
        {
            double diff=Math.Abs((double)expected[i][j]-exact[i][j]);
            maxDoubleError=Math.Max(diff,maxDoubleError);
            if(!(diff<=layoutTolerance)) differences.Add(new{n,i,j,layer="layout",diff});
        }
        Count("clusters",row.Length);
        Count("rows");
    }
    int k=0;
    if(runs.Count!=actual.Count) throw new Exception($"Run loss at {n}");
    for(int r=0;r<runs.Count;r++)
    {
        var input=runs[r];
        var result=actual[r];
        if(input.Advances.Length!=result.Advances.Length) throw new Exception($"Advance loss at {n}");
        double x=input.Origin.X+(double)result.Shift;
        for(int j=0;j<result.Advances.Length;j++)
        {
            var (row,index,within)=allGlyphs[k++];
            var shift=result.GlyphShifts?[j]??Vector2.Zero;
            var value=x+shift.X;
            double diff=Math.Abs(value-(double)(expected[row][index]+within));
            maxPositionError=Math.Max(maxPositionError,diff);
            if(!(diff<=planTolerance) || shift.Y!=0) differences.Add(new{n,row,index,layer="plan",diff});
            if(k==allGlyphs.Count || allGlyphs[k].row!=row)
            {
                double end=Math.Abs(value+result.Advances[j]-(double)(expected[row][index]+rows[row][index].Width));
                maxEndError=Math.Max(maxEndError,end);
                if(!(end<=planTolerance)) differences.Add(new{n,row,index,layer="end",end});
            }
            x+=result.Advances[j];
        }
    }
    if(k!=allGlyphs.Count) throw new Exception($"Glyph loss at {n}");
    Count("glyphs",k);
    Count("runs",runs.Count);
    var options=new WrapOptions(WrapBasis.FixedWidth,(double)width,0,Coin(),Coin(),Coin(),Coin(),Coin());
    foreach(var row in rows)
    {
        var data=row.Select(p=>new Cluster(p.Token,(double)p.Width)).ToArray();
        int at=0;
        foreach(var range in TextWrapping.Split(data,Math.Max(1,(double)width),options))
        {
            if(range.Start.Value!=at || range.End.Value<=at || range.End.Value>row.Length)
                throw new Exception($"Segment disorder at {n}");
            at=range.End.Value;
            Count("wrapped_segments");
        }
        if(at!=row.Length) throw new Exception($"Segment loss at {n}");
    }
}

// Independent closed form: cumulative original advances plus fractional share of total available stretch.
static decimal[] Reference(Piece[] row,decimal pivot,decimal fraction,decimal goal,decimal cap,bool keep)
{
    static bool Punct(Piece p)=>p.Token is "、" or "。" or "，" or "．" or "！" or "？" or "!" or "?" or "：" or ":" or "；" or ";";
    int[] boundaries=Enumerable.Range(1,Math.Max(0,row.Length-1))
        .Where(i=>!keep || (!Punct(row[i-1]) && !Punct(row[i]))).ToArray();
    decimal natural=row.Sum(t=>t.Width);
    decimal add=Math.Clamp(goal-natural,0,boundaries.Length*cap);
    return Enumerable.Range(0,row.Length).Select(j=>pivot-fraction*(natural+add)+row[..j].Sum(t=>t.Width)+
        add*boundaries.Count(b=>b<=j)/Math.Max(1,boundaries.Length)).ToArray();
}

var boundaryChecks=new List<string>();
void Require(string label,bool success)
{
    if(!success) throw new Exception(label);
    boundaryChecks.Add(label);
}
void Reject<T>(string label,Action action) where T : Exception
{
    try { action(); } catch(T) { boundaryChecks.Add(label+" -> "+typeof(T).Name); return; }
    throw new Exception("Accepted "+label);
}
LayoutResult Single(Line item,double width=1000,double cap=100,Mode mode=Mode.FixedWidth)
    =>TextJustificationCalculator.Calculate([item],mode,width,true,cap);
var basic=new Line("春秋",[new("春",24),new("秋",24)],BreakKind.Explicit);
Require("Empty line",Single(new("",[],BreakKind.Explicit)).Lines.Single().FinalWidth==0);
Require("Single cluster",Single(new("春",[new("春",24)],BreakKind.Explicit)).Lines.Single().FinalWidth==24);
Require("Empty plan",GlyphSpacing.Plan([],Mode.FixedWidth,0,0,true,true,null).Count==0);
Require("LF and CRLF",TextJustificationCalculator.SplitLines("a\r\n\r\nb\n").Select(t=>t.Text).SequenceEqual(["a","","b",""]));
Require("CR",TextJustificationCalculator.SplitLines("a\rb").Select(t=>t.Text).SequenceEqual(["a","b"]));
Require("Spacing epsilon <= 1e-9",Single(basic,48+5e-10).Lines[0].Adjustment==0);
Require("Spacing epsilon > 1e-9",Single(basic,48+2e-9).Lines[0].Adjustment>0);
Require("Spacing cap",Single(basic,500,5).Lines[0].FinalWidth==53);
Require("No compression",Single(basic,0,0).Lines[0].FinalWidth==48);
Require("Invalid exception number ignored",!new LineExceptions("3-2,１,-1,1-2-3,1\0",MatchKind.Exact,null).MatchesNumber(1));
Require("100000 exception inputs",new LineExceptions(null,MatchKind.Exact,new string('春',100000)).MatchesText(new string('春',100000)));
Require("100001 exception inputs",!new LineExceptions(null,MatchKind.Exact,new string('春',100001)).MatchesText(new string('春',100001)));
Require("Null exception inputs",!new LineExceptions(null,MatchKind.Exact,null).MatchesText("春"));
foreach(var bad in new[]{ -1,double.NaN,double.PositiveInfinity,double.NegativeInfinity })
{
    Reject<ArgumentException>($"width {bad}",()=>Single(basic,bad));
    Reject<ArgumentException>($"cap {bad}",()=>Single(basic,100,bad));
    Reject<ArgumentException>($"advance {bad}",()=>Single(new("春",[new("春",bad)],BreakKind.Explicit)));
}
Reject<ArgumentException>("unknown mode",()=>Single(basic,mode:(Mode)999));
Reject<ArgumentException>("invalid grapheme",()=>Single(new("e\u0301",[new("e",1),new("\u0301",0)],BreakKind.Explicit)));
Reject<ArgumentException>("sum overflow",()=>Single(new("AB",[new("A",double.MaxValue),new("B",double.MaxValue)],BreakKind.Explicit)));
Reject<NotSupportedException>("cross-font mark",()=>GlyphSpacing.Plan([
    new(new(0,0),"e",24,[12],[1,1]),new(new(12,0),"\u0301",24,[0],[1,1])],Mode.FixedWidth,100,100,true,true,null));
var splitOptions=new WrapOptions(WrapBasis.FixedWidth,24,0,true,true,true,false,false);
Require("Wrap epsilon < .001",TextWrapping.Split(basic.Clusters,47.9995,splitOptions).Count()==1);
Require("Wrap epsilon > .001",TextWrapping.Split(basic.Clusters,47.998,splitOptions).Count()==2);
Require("Margin floor",TextWrapping.GetWidth([basic],splitOptions with { Margin=500 })==1);
Require("Negative margin",TextWrapping.GetWidth([basic],splitOptions with { Margin=-5 })==34);
Require("Existing advance",Single(new("春秋",[new("春",25.5),new("秋",24)],BreakKind.Explicit),70,10)
    .Lines[0].Positions.SequenceEqual([0d,35.5]));
var drift=new List<object>();
foreach(int length in new[]{100,500,1000,5000,10000,50000})
{
    foreach(int parts in new[]{1,5})
    {
        var lines=new List<GlyphRunMetrics>();
        int segment=length/parts;
        GlyphRunMetrics Block(int count,int advance,int x,int y)=>new(new(x,y),new string('春',count),40,
            Enumerable.Repeat((float)advance,count).ToArray(),Enumerable.Range(1,count).SelectMany(j=>new[]{j,j}).ToArray());
        lines.Add(Block(length,25,0,0));
        for(int j=0;j<parts;j++) lines.Add(Block(segment,8,segment*8*j,40));
        var plan=GlyphSpacing.Plan(lines,Mode.LongestLine,0,100,true,false,null);
        double actualEnd=lines[^1].Origin.X+(double)plan[^1].Shift+plan[^1].Advances.Sum(x=>(double)x);
        double largestDiscontinuity=0;
        for (int i=1;i<parts;i++)
            largestDiscontinuity=Math.Max(largestDiscontinuity,Math.Abs(lines[i].Origin.X+(double)plan[i].Shift+
                plan[i].Advances.Sum(x=>(double)x)-lines[i+1].Origin.X-plan[i+1].Shift));
        drift.Add(new{length,parts,expected=length*25,actualEnd,error=actualEnd-length*25,largestDiscontinuity});
    }
}
var summary=new {
    seed,caseCount,counts,tokenCoverage=seen.Count,tokenCount=tokens.Length,
    maxPositionError,maxEndError,maxDoubleError,planTolerance,layoutTolerance,
    mismatches=differences.Count,examples=differences.Take(5),boundaryChecks,drift
};
var report=JsonSerializer.Serialize(summary,new JsonSerializerOptions {WriteIndented=true});
File.WriteAllText(Path.Combine(args[0],"source.json"),report);
Console.WriteLine(report);
return differences.Count==0 ? 0 : 1;

record Piece(string Token,decimal Width,bool Multi);
