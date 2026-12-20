using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using Vortice.Direct2D1;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DirectWrite;
using Vortice.DXGI;
using Vortice.Mathematics;
using YMMTextJustification;
using YMMTextJustification.Layout;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin;
using static Vortice.Direct3D11.D3D11;
using static Vortice.Direct2D1.D2D1;
using static Vortice.DirectWrite.DWrite;

var sdk = Environment.GetEnvironmentVariable("YMM4_DIR")!;
AssemblyLoadContext.Default.Resolving += (_,name) => File.Exists(Path.Combine(sdk,name.Name+".dll"))
    ? AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(sdk,name.Name+".dll")) : null;
RunProbe(args[0]);

[MethodImpl(MethodImplOptions.NoInlining)]
static void RunProbe(string dir)
{
    D3D11CreateDevice(IntPtr.Zero,DriverType.Warp,DeviceCreationFlags.BgraSupport,
        new[] { Vortice.Direct3D.FeatureLevel.Level_11_0 }, out ID3D11Device? d3d).CheckError();
    using var gpu = d3d!;
    using var dxgi = gpu.QueryInterface<IDXGIDevice>();
    using var device = D2D1CreateDevice(dxgi,null);
    using var basic = device.CreateDeviceContext();
    using var dc = basic.QueryInterface<ID2D1DeviceContext6>();
    using var factory = DWriteCreateFactory<IDWriteFactory>();
    using var white = dc.CreateSolidColorBrush(new Color4(1,1,1,1));
    var timeline = new TimelineSourceDescription(new System.Drawing.Size(640,480),new YukkuriMovieMaker.Player.Video.FrameTime(0,30),
        new YukkuriMovieMaker.Player.Video.FrameTime(120,30),30,default,Guid.Empty,Array.Empty<ISceneInfo>());
    var time = new TimelineItemSourceDescription(timeline,0,120,0);
    var description = new EffectDescription(time,new DrawDescription(Vector3.Zero,Vector2.Zero,Vector2.One,
        Vector3.Zero,Matrix4x4.Identity,Vortice.Direct2D1.InterpolationMode.Linear,1,false,[]),0,1,0,1);

    // Rasterise to an isolated 96-dpi WARP target. Each cell has 64px of room to the left.
    void Render(string name, ID2D1Image[] samples)
    {
        int w=352*samples.Length;
        const int h=164;
        using var target=dc.CreateBitmap(new SizeI(w,h),IntPtr.Zero,0,
            new BitmapProperties1(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm,
                Vortice.DCommon.AlphaMode.Premultiplied),96,96,BitmapOptions.Target));
        using var original=dc.Target;
        using var border=dc.CreateSolidColorBrush(new Color4(.28f,.34f,.4f,1));
        try
        {
            dc.Target=target;
            dc.BeginDraw();
            dc.Clear(new Color4(.05f,.06f,.08f,1));
            for(int j=0;j<samples.Length;j++)
            {
                if(j>0) dc.FillRectangle(new Vortice.RawRectF(j*352,0,j*352+1,h),border);
                dc.DrawImage(samples[j],new Vector2(j*352+64,10));
            }
            dc.EndDraw().CheckError();
        }
        finally { dc.Target=original; }
        using var cpu=dc.CreateBitmap(new SizeI(w,h),IntPtr.Zero,0,
            new BitmapProperties1(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm,
                Vortice.DCommon.AlphaMode.Premultiplied),96,96,BitmapOptions.CpuRead|BitmapOptions.CannotDraw));
        cpu.CopyFromBitmap(target).CheckError();
        var map=cpu.Map(MapOptions.Read);
        try
        {
            var bitmap=System.Windows.Media.Imaging.BitmapSource.Create(w,h,96,96,
                System.Windows.Media.PixelFormats.Pbgra32,null,map.Bits,checked((int)(map.Pitch*h)),checked((int)map.Pitch));
            var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            using var stream=File.Create(Path.Combine(dir,name+".png"));
            encoder.Save(stream);
        }
        finally { cpu.Unmap(); }
    }

    var cases = new List<object>();
    foreach (var family in new[] { "Yu Gothic", "Meiryo" })
    {
        using var fonts = factory.GetSystemFontCollection(false);
        if (!fonts.FindFamilyName(family,out _)) throw new Exception("Missing font: "+family);
        using var format = factory.CreateTextFormat(family,FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,24);
        format.WordWrapping = WordWrapping.NoWrap;
        foreach (var (kind, value, free) in new[] {
            ("punctuation","春。秋",false), ("punctuation","春。\uFE00秋",false),
            ("punctuation","春、\uFE00秋",false), ("punctuation","春、\uFE01秋",false),
            ("punctuation","春。\uFE00秋",true), ("punctuation","春!\uFE0F秋",false),
            ("words","春AéB",false), ("words","春Ae\u0301B",false),
            ("anchor","春：秋",false), ("anchor","春：秋",true),
            ("wrap","春夏秋冬",false), ("wrap","春夏秋冬",true),
            ("exception","春夏秋",false), ("exception","春夏秋",true),
            ("fixed","春夏秋冬",false), ("fixed","春夏秋冬",true)
        })
        {
            using var layout = factory.CreateTextLayout(value,format,1000,500);
            using var image = dc.CreateCommandList();
            dc.Target = image;
            dc.BeginDraw();
            if (free)
            {
                using var renderer = new NoDescription(dc,white);
                layout.Draw(IntPtr.Zero,renderer,0,0);
            }
            else dc.DrawTextLayout(Vector2.Zero,layout,white);
            dc.EndDraw().CheckError();
            dc.Target = null;
            image.Close().CheckError();
            var initial = GlyphProbe.Read(image);
            double wrapWidth = kind == "words" ? initial[^1].X + .125 : 49;
            TextJustificationEffect Effect()
            {
                var effect = new TextJustificationEffect {
                    Mode = kind switch { "anchor"=>Mode.Anchor, "words" or "wrap"=>Mode.Normal, _=>Mode.FixedWidth },
                    WrapBasis = kind is "words" or "wrap" ? WrapBasis.FixedWidth : WrapBasis.None,
                    KeepPunctuation = kind=="punctuation"
                };
                effect.Width.SetFirstValue(240);
                effect.WrapWidth.SetFirstValue(wrapWidth);
                return effect;
            }
            var first = Effect();
            var second = Effect();
            if(kind=="exception")
            {
                first.UseExceptions=second.UseExceptions=true;
                first.ExceptionNumbers=second.ExceptionNumbers="1";
                first.NumberPlacement=second.NumberPlacement=RowPlacement.Center;
            }
            using var devices = new ProbeDevices(dc);
            using var p1 = first.CreateVideoEffect(devices);
            using var p2 = second.CreateVideoEffect(devices);
            p1.SetInput(image);
            p1.Update(description);
            var once = GlyphProbe.Read(p1.Output);
            p2.SetInput(p1.Output);
            p2.Update(description);
            var twice = GlyphProbe.Read(p2.Output);
            if (!initial.Select(g=>g.Id).SequenceEqual(once.Select(g=>g.Id))
                || !initial.Select(g=>g.Id).SequenceEqual(twice.Select(g=>g.Id))) throw new Exception("Glyph ID change");
            object Data(GlyphProbe.Glyph[] glyphs) => new {
                x=glyphs.Select(g=>g.X), y=glyphs.Select(g=>g.Y), advances=glyphs.Select(g=>g.Advance)
            };
            string Status(TextJustificationEffect effect) => (string)typeof(TextJustificationEffect)
                .GetField("Status",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(effect)!;
            bool spacingPreserved=initial.Select(g=>g.X).SequenceEqual(once.Select(g=>g.X));
            bool wordKept=once[0].Y!=once[1].Y && once[1].Y==once[^1].Y;
            bool? matchesFirstExpectation=kind switch {
                "punctuation"=>spacingPreserved,
                "words"=>wordKept,
                "anchor"=>Math.Abs(once[1].X-120)<.01,
                "exception"=>Math.Abs((once[0].X+once[^1].X+once[^1].Advance)/2-120)<.01,
                "wrap"=>once[0].Y!=once[2].Y && Math.Abs(once[2].X)<.01,
                "fixed"=>Math.Abs(once[^1].X+once[^1].Advance-240)<.01,
                _=>null
            };
            bool sameOnRepeat=once.Zip(twice).All(pair=>Math.Abs(pair.First.X-pair.Second.X)<.01 &&
                Math.Abs(pair.First.Y-pair.Second.Y)<.01);
            var row = new {
                matchesFirstExpectation,sameOnRepeat,family,kind,value,free,wrapWidth, ids=initial.Select(g=>g.Id), statuses=new[]{ Status(first),Status(second) },
                initial=Data(initial), once=Data(once), twice=Data(twice)
            };
            if(family=="Yu Gothic" && !free)
            {
                string? name = value switch {
                    "春。\uFE00秋"=>"punctuation", "春AéB"=>"precomposed", "春Ae\u0301B"=>"combining",
                    "春：秋"=>"anchor", "春夏秋冬" when kind=="wrap"=>"wrap", _=>null
                };
                if(name!=null) Render(name,[image,p1.Output,p2.Output]);
            }
            cases.Add(row);
            Console.WriteLine(JsonSerializer.Serialize(row));
        }
    }

    // Multiple text commands on disjoint branches. The third returns to the original baseline.
    using (var format = factory.CreateTextFormat("Yu Gothic",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,24))
    using (var group = dc.CreateCommandList())
    {
        format.WordWrapping = WordWrapping.NoWrap;
        dc.Target=group;
        dc.BeginDraw();
        foreach (var (text,x,y) in new[]{("春夏",0,0),("青空白雲夕日",0,100),("秋冬",120,0)})
        {
            using var branch=factory.CreateTextLayout(text,format,1000,500);
            dc.DrawTextLayout(new Vector2(x,y),branch,white);
        }
        dc.EndDraw().CheckError();
        dc.Target=null;
        group.Close().CheckError();
        var before=GlyphProbe.Read(group);
        var branches=new List<object>();
        foreach (var (wrap,ex) in new[]{(0,false),(500,false),(90,false),(0,true)}) {
            var effect=new TextJustificationEffect { UseExceptions=ex,WrapBasis=wrap>0 ? WrapBasis.FixedWidth : WrapBasis.None };
            effect.WrapWidth.SetFirstValue(wrap);
            using var devices=new ProbeDevices(dc);
            using var processor=effect.CreateVideoEffect(devices);
            processor.SetInput(group);
            processor.Update(description);
            var result=GlyphProbe.Read(processor.Output);
            if(wrap==0 && !ex) Render("branches",[group,processor.Output]);
            branches.Add(new{wrap,ex,overlap=result[1].X==result[8].X && result[1].Y==result[8].Y,pass=processor.Output.NativePointer==group.NativePointer,
                beforeX=before.Select(g=>g.X),afterX=result.Select(g=>g.X),afterY=result.Select(g=>g.Y),
                ids=result.Select(g=>g.Id)});
        }
        File.WriteAllText(Path.Combine(dir,"branches.json"),JsonSerializer.Serialize(branches));
    }

    // Three simple rows with shaped glyphs read directly from the input command list.
    // Alignment and spacing are known from the fixture. Expected glyph displacements have no planner inputs.
    var mixed=new List<object>();
    foreach(var alignment in new[]{TextAlignment.Leading,TextAlignment.Center,TextAlignment.Trailing})
    foreach(float size in new[]{16f,32f,48f})
    foreach(float gap in new[]{0f,3.125f})
    {
        const string sample="春ABC\n秋VWXYZ\n冬Q";
        using var format=factory.CreateTextFormat("Yu Gothic",FontWeight.Normal,FontStyle.Normal,FontStretch.Normal,size);
        format.WordWrapping=WordWrapping.NoWrap;
        format.TextAlignment=alignment;
        using var layout=factory.CreateTextLayout(sample,format,700,500);
        layout.SetFontFamilyName("Consolas",new TextRange(1,3));
        layout.SetFontFamilyName("Arial",new TextRange(6,5));
        layout.SetFontFamilyName("Consolas",new TextRange(13,1));
        if(gap>0)
        {
            using var spacing=layout.QueryInterface<IDWriteTextLayout1>();
            spacing.SetCharacterSpacing(0,gap,0,new TextRange(0,sample.Length));
        }
        using var image=dc.CreateCommandList();
        dc.Target=image;
        dc.BeginDraw();
        dc.DrawTextLayout(Vector2.Zero,layout,white);
        dc.EndDraw().CheckError();
        dc.Target=null;
        image.Close().CheckError();
        var original=GlyphProbe.Read(image);
        if(original.Length!=12) throw new Exception("Fixture requires one glyph per basic token");
        int[] start=[0,4,10,12];
        double[] natural=Enumerable.Range(0,3).Select(i=>original[start[i]..start[i+1]].Sum(g=>(double)g.Advance)).ToArray();
        double fraction=alignment switch {TextAlignment.Leading=>0,TextAlignment.Center=>.5,_=>1};
        foreach(var mode in new[]{Mode.LongestLine,Mode.FirstLine,Mode.FixedWidth})
        foreach(bool last in new[]{true,false})
        {
            var effect=new TextJustificationEffect { Mode=mode,JustifyLast=last };
            effect.Width.SetFirstValue(300);
            effect.MaxSpacing.SetFirstValue(400);
            using var devices=new ProbeDevices(dc);
            using var processor=effect.CreateVideoEffect(devices);
            processor.SetInput(image);
            processor.Update(description);
            var result=GlyphProbe.Read(processor.Output);
            if(!result.Select(g=>(g.Id,g.Y)).SequenceEqual(original.Select(g=>(g.Id,g.Y))))
                throw new Exception("Unexpected glyph substitution or baseline change");
            var target=mode switch { Mode.FixedWidth=>300,Mode.FirstLine=>natural[0],_=>natural.Max() };
            double maxError=0;
            for(int i=0;i<3;i++)
            {
                double stretch=i==2 && !last ? 0 : Math.Max(0,target-natural[i]);
                for(int j=start[i];j<start[i+1];j++)
                {
                    double expected=original[j].X+stretch*((double)(j-start[i])/(start[i+1]-start[i]-1)-fraction);
                    maxError=Math.Max(maxError,Math.Abs(result[j].X-expected));
                }
            }
            mixed.Add(new {alignment=alignment.ToString(),size,gap,mode=mode.ToString(),last,target,natural,
                passThrough=processor.Output.NativePointer==image.NativePointer,maxError,withinTolerance=maxError<=.01});
        }
    }
    File.WriteAllLines(Path.Combine(dir,"mixed.jsonl"),mixed.Select(row=>JsonSerializer.Serialize(row)));
    File.WriteAllLines(Path.Combine(dir,"shipped.jsonl"), cases.Select(row=>JsonSerializer.Serialize(row)));
}

sealed class ProbeDevices(ID2D1DeviceContext6 context) : IGraphicsDevicesAndContext
{
    public ID2D1DeviceContext6 DeviceContext => context;
    public D3DDevices D3D => throw new NotSupportedException();
    public DXGIDevices DXGI => throw new NotSupportedException();
    public D2DDevices D2D => throw new NotSupportedException();
    public MFDevices MF => throw new NotSupportedException();
    public CacheProvider CacheProvider => throw new NotSupportedException();
    public IGraphicsDevicesAndContext CreateContext()=>throw new NotSupportedException();
    public void Dispose() {}
}
sealed class NoDescription(ID2D1DeviceContext6 context,ID2D1Brush brush) : TextRendererBase
{
    public override void DrawGlyphRun(IntPtr clientContext,float x,float y,Vortice.DCommon.MeasuringMode mode,
        GlyphRun glyphs,GlyphRunDescription description,SharpGen.Runtime.IUnknown effect)
    {
        try { if(glyphs.Indices is {Length:>0}) context.DrawGlyphRun(new Vector2(x,y),glyphs,brush,mode); }
        finally { glyphs.Dispose(); }
    }
}
