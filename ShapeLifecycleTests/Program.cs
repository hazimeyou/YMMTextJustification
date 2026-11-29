using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.IO;
using YMMTextJustification;
using Vortice.Direct2D1;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin;
using static Vortice.Direct3D11.D3D11;
using static Vortice.Direct2D1.D2D1;

var dir=Environment.GetEnvironmentVariable("YMM4_DIR") ?? throw new InvalidOperationException("YMM4_DIR required");
AssemblyLoadContext.Default.Resolving += (_, name) => { var path=Path.Combine(dir,name.Name+".dll"); return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null; };
return Run();
[MethodImpl(MethodImplOptions.NoInlining)]
static int Run()
{
 Console.WriteLine("Close signature: " + typeof(ID2D1CommandList).GetMethod("Close"));
 D3D11CreateDevice(IntPtr.Zero, DriverType.Warp, DeviceCreationFlags.BgraSupport, new[] { Vortice.Direct3D.FeatureLevel.Level_11_0 }, out ID3D11Device? d3d).CheckError();
 if (d3d is null) throw new InvalidOperationException("D3D device was null");
 using (d3d)
 using (var dxgi=d3d.QueryInterface<IDXGIDevice>())
 using (var device=D2D1CreateDevice(dxgi, null))
 using (var basic=device.CreateDeviceContext())
 using (var dc=basic.QueryInterface<ID2D1DeviceContext6>())
 {
  var host=new TestDevices(dc);
  var parameter=new TextJustificationShapeParameter();
  var timeline=new TimelineSourceDescription(new System.Drawing.Size(640,480),new YukkuriMovieMaker.Player.Video.FrameTime(0,30),new YukkuriMovieMaker.Player.Video.FrameTime(120,30),30,default,Guid.Empty,Array.Empty<ISceneInfo>());
  var time=new TimelineItemSourceDescription(timeline,0,120,0);
  TextSpacingTests.Run(host, time);
  FontSelectionTests.Run(host, time);
  var incomplete = new TextJustificationShapeParameter { Text = "未設定のプレビュー", Font = null! };
  incomplete.FontSize.SetFirstValue(double.NaN);
  var incompleteSegments = SegmentLayout.Read("", incomplete.Text);
  var geometry = TextJustificationShapeSource.Preview(incomplete, incompleteSegments, float.NaN);
  if (geometry.Length == 0 || geometry.Any(g => !double.IsFinite(g.Width) || !double.IsFinite(g.Height)))
   throw new Exception("Incomplete font settings produced invalid editor geometry.");
  var incompletePreview = LayoutPreview.Render(incomplete, incompleteSegments, 400);
  if (incompletePreview.Image.PixelWidth <= 0 || incompletePreview.Image.PixelHeight <= 0)
   throw new Exception("Incomplete font settings failed editor rendering.");
  if (incomplete.Font is not null || !double.IsNaN(incomplete.FontSize.GetFirstValue()))
   throw new Exception("Editor fallback rewrote incomplete settings.");
  Console.WriteLine("PASS incomplete font settings render editor preview and geometry without rewriting saved values");
  using var previous=dc.CreateCommandList();
  dc.Target=previous;
  int fault=0;
  var source=new TextJustificationShapeSource(host, parameter, context => {
   if(fault==1) throw new InvalidOperationException("injected after BeginDraw");
   if(fault==2) context.BeginDraw();
   if(fault==3) { context.BeginDraw(); throw new InvalidOperationException("injected primary"); }
  });
  void TargetIsPrevious(string where) {
   using var actual=dc.Target;
   if(actual?.NativePointer != previous.NativePointer) throw new Exception("Target mismatch: "+where);
   Console.WriteLine("PASS target restored "+where);
  }
  try { _=source.Output; throw new Exception("unexpected initial output"); } catch (InvalidOperationException) {Console.WriteLine("PASS initial output throws");}
  source.Update(time); TargetIsPrevious("normal");
  var firstOutput=source.Output;
  var first=firstOutput.NativePointer;
  source.Update(time); TargetIsPrevious("second update");
  if(source.Output.NativePointer==first) throw new Exception("output did not change");
  if(firstOutput.NativePointer != IntPtr.Zero) throw new Exception("previous wrapper was not disposed");
  Console.WriteLine("PASS previous source-owned output wrapper disposed on success");
  var old=source.Output.NativePointer;
  fault=1;
  try { source.Update(time); throw new Exception("injection not reached"); }
  catch (InvalidOperationException e) when (e.Message == "injected after BeginDraw") {Console.WriteLine("PASS after-BeginDraw exception propagated");}
  TargetIsPrevious("exception");
  if(source.Output.NativePointer!=old) throw new Exception("output changed on exception");
  fault=0; source.Update(time); TargetIsPrevious("after exception redraw");
  old=source.Output.NativePointer;
  fault=2;
  try { source.Update(time); throw new Exception("EndDraw error not detected"); }
  catch (SharpGen.Runtime.SharpGenException e) { Console.WriteLine($"PASS EndDraw failure propagated {e.ResultCode}"); }
  TargetIsPrevious("EndDraw failure");
  if(source.Output.NativePointer!=old) throw new Exception("output changed on EndDraw failure");
  fault=0; source.Update(time); TargetIsPrevious("after EndDraw failure redraw");
  old=source.Output.NativePointer; fault=3;
  try { source.Update(time); throw new Exception("combined failure not detected"); }
  catch (AggregateException e) when (e.InnerExceptions.Count==2 && e.InnerExceptions[0] is InvalidOperationException && e.InnerExceptions[1] is SharpGen.Runtime.SharpGenException) { Console.WriteLine("PASS original and cleanup errors preserved"); }
  TargetIsPrevious("combined failure");
  if(source.Output.NativePointer!=old) throw new Exception("output changed on combined failure");
  fault=0; source.Update(time); TargetIsPrevious("combined failure redraw");
  parameter.Text="مرحبا"; old=source.Output.NativePointer;
  try {source.Update(time); throw new Exception("RTL was not rejected");} catch(NotSupportedException) {Console.WriteLine("PASS pre-draw RTL rejection");}
  TargetIsPrevious("pre-draw exception");
  if(source.Output.NativePointer!=old) throw new Exception("output changed on pre-draw error");
  parameter.Text="日本語\n短い";
  var unused=new TextJustificationShapeSource(host,parameter);
  unused.Dispose(); unused.Dispose(); Console.WriteLine("PASS initial dispose twice");
  var failed=new TextJustificationShapeSource(host,parameter, _ => throw new InvalidOperationException("dispose test"));
  try {failed.Update(time); throw new Exception("fault not injected");} catch(InvalidOperationException e) when (e.Message == "dispose test") { }
  failed.Dispose(); failed.Dispose(); TargetIsPrevious("dispose after failure");
  Console.WriteLine("PASS dispose after failed update");
  var proc=System.Diagnostics.Process.GetCurrentProcess();
  for(int i=0;i<20;i++) source.Update(time);
  GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); proc.Refresh();
  long memory=proc.PrivateMemorySize64; int handles=proc.HandleCount;
  var watch=System.Diagnostics.Stopwatch.StartNew();
  for(int i=0;i<100;i++) source.Update(time);
  watch.Stop(); proc.Refresh();
  Console.WriteLine($"PASS 100 Source updates mean_ms={watch.Elapsed.TotalMilliseconds/100:F3} private_before={memory} private_after={proc.PrivateMemorySize64} handles_before={handles} handles_after={proc.HandleCount}");
  TargetIsPrevious("continuous");
  source.Dispose(); source.Dispose();
  try { _=source.Output; throw new Exception("output exists after dispose"); } catch(InvalidOperationException) {Console.WriteLine("PASS dispose twice and output cleared");}
  TargetIsPrevious("after Dispose");
  source.Update(time); Console.WriteLine("OBSERVATION Update after Dispose currently succeeds"); source.Dispose();
  bool forceActualCloseFailure=false;
  using (var closeSource=new TextJustificationShapeSource(host, parameter, null, (stage, _, next) => {
   if(stage=="before-close" && forceActualCloseFailure) next.Close().CheckError();
  })) {
   closeSource.Update(time); var existing=closeSource.Output.NativePointer; forceActualCloseFailure=true;
   try { closeSource.Update(time); throw new Exception("real second Close failure ignored"); }
   catch(SharpGen.Runtime.SharpGenException e) {Console.WriteLine("PASS real second Close failure propagated " + e.ResultCode);}
   if(closeSource.Output.NativePointer!=existing) throw new Exception("actual Close failure replaced old output");
   forceActualCloseFailure=false; closeSource.Update(time); Console.WriteLine("PASS actual Close failure preserves output and allows redraw");
  }
  // Faults at API boundaries are simulated; EndDraw's HRESULT is real.
  foreach (var scenario in new[] {
   (name:"restore", draw:false, end:false, restore:true, close:false, dispose:false),
   (name:"close", draw:false, end:false, restore:false, close:true, dispose:false),
   (name:"draw+restore", draw:true, end:false, restore:true, close:false, dispose:false),
   (name:"end+restore", draw:false, end:true, restore:true, close:false, dispose:false),
   (name:"draw+dispose", draw:true, end:false, restore:false, close:false, dispose:true),
   (name:"close+dispose", draw:false, end:false, restore:false, close:true, dispose:true),
   (name:"restore+dispose", draw:false, end:false, restore:true, close:false, dispose:true),
   (name:"draw+end+restore", draw:true, end:true, restore:true, close:false, dispose:false)
  }) {
   bool active=false, disposed=false; ID2D1CommandList? attempted=null;
   using var subject=new TextJustificationShapeSource(host, parameter, context => {
    if (!active) return;
    if (scenario.end) context.BeginDraw();
    if (scenario.draw) throw new InvalidOperationException("fault:render");
   }, (stage, _, next) => {
    if (!active) return;
    attempted=next;
    if(stage=="before-target-restore" && scenario.restore) throw new InvalidOperationException("fault:restore-boundary");
    if(stage=="before-close" && scenario.close) throw new InvalidOperationException("fault:close-boundary");
    if(stage=="after-next-dispose") {
     disposed=true;
     if(next.NativePointer != IntPtr.Zero) throw new Exception("new command list wrapper not disposed");
     if(scenario.dispose) throw new InvalidOperationException("fault:post-dispose-boundary");
    }
   });
   subject.Update(time); IntPtr oldOutput=subject.Output.NativePointer; active=true;
   Exception? caught=null;
   try { subject.Update(time); } catch(Exception e) { caught=e; }
   if(caught is null) throw new Exception("fault scenario unexpectedly succeeded: "+scenario.name);
   var errors=caught is AggregateException aggregate ? aggregate.Flatten().InnerExceptions.ToArray() : new[] {caught};
   void Expect(string value) { if(!errors.Any(e=>e.Message.Contains(value))) throw new Exception("missing "+value+" in "+scenario.name); }
   if(scenario.draw) Expect("fault:render");
   if(scenario.end && !errors.Any(e=>e is SharpGen.Runtime.SharpGenException)) throw new Exception("missing EndDraw HRESULT in "+scenario.name);
   if(scenario.restore) Expect("fault:restore-boundary");
   if(scenario.close) Expect("fault:close-boundary");
   if(scenario.dispose) Expect("fault:post-dispose-boundary");
   var expectedOrder=new List<string>();
   if(scenario.draw) expectedOrder.Add("render");
   if(scenario.end) expectedOrder.Add("end");
   if(scenario.restore) expectedOrder.Add("restore");
   if(scenario.close) expectedOrder.Add("close");
   if(scenario.dispose) expectedOrder.Add("dispose");
   var actualOrder=errors.Select(e => e is SharpGen.Runtime.SharpGenException ? "end" : e.Message.Contains("render") ? "render" : e.Message.Contains("restore") ? "restore" : e.Message.Contains("close") ? "close" : "dispose").ToArray();
   if(!expectedOrder.SequenceEqual(actualOrder)) throw new Exception($"failure order mismatch {scenario.name}: {string.Join(",",actualOrder)}");
   if(!disposed || attempted is null) throw new Exception("failed next was not disposed: "+scenario.name);
   if(subject.Output.NativePointer!=oldOutput) throw new Exception("old output changed: "+scenario.name);
   using(var targetAfter=dc.Target) Console.WriteLine($"STATE {scenario.name} target_restored={targetAfter?.NativePointer==previous.NativePointer} old_output=true next_disposed={disposed} errors={string.Join("|",errors.Select(x=>x.GetType().Name+":"+x.Message.Split('\n')[0]))}");
   // A failed restoration leaves the borrowed context uncertain; only the test owner resets it.
   if(scenario.restore) dc.Target=previous;
   active=false; subject.Update(time); TargetIsPrevious(scenario.name+" redraw");
   Console.WriteLine("PASS fault boundary "+scenario.name);
  }
  using (var firstFailure=new TextJustificationShapeSource(host, parameter, null, (stage, _, _) => { if(stage=="before-close") throw new InvalidOperationException("first-close-boundary"); })) {
   try { firstFailure.Update(time); throw new Exception("first close unexpectedly succeeded"); } catch(InvalidOperationException e) when(e.Message=="first-close-boundary") { }
   try { _=firstFailure.Output; throw new Exception("first failed output published"); } catch(InvalidOperationException) {Console.WriteLine("PASS first failed output not published");}
  }
  bool commitFault=false; ID2D1CommandList? pending=null;
  using (var commitSource=new TextJustificationShapeSource(host, parameter, null, (stage, _, next) => {
   if(stage=="before-output-commit" && commitFault) { pending=next; throw new InvalidOperationException("fault:output-commit"); }
  })) {
   commitSource.Update(time); var oldCommitOutput=commitSource.Output.NativePointer; commitFault=true;
   try {commitSource.Update(time); throw new Exception("commit fault not raised");} catch(InvalidOperationException e) when(e.Message=="fault:output-commit") { }
   if(commitSource.Output.NativePointer!=oldCommitOutput) throw new Exception("old output changed on commit fault");
   if(pending is null || pending.NativePointer!=IntPtr.Zero) throw new Exception("pending output not disposed on commit failure");
   Console.WriteLine("PASS commit failure releases pending output");
  }
  int layoutDisposals=0;
  using(var cleanupSource=new TextJustificationShapeSource(host,parameter,_=>throw new InvalidOperationException("primary-draw"),null, stage=>{
   if(stage=="layout" && ++layoutDisposals==1) throw new InvalidOperationException("layout-cleanup");
  })) {
   Exception? found=null;
   try {cleanupSource.Update(time);} catch(Exception e) {found=e;}
   var messages=found is AggregateException a ? a.Flatten().InnerExceptions.Select(e=>e.Message).ToArray() : new[]{found?.Message};
   Console.WriteLine($"OBS cleanup first failure: attempts={layoutDisposals} errors={string.Join("|",messages)}");
   if(layoutDisposals!=2 || !messages.Contains("primary-draw") || !messages.Contains("layout-cleanup")) throw new Exception("cleanup lost original error or skipped remaining layout");
   Console.WriteLine("PASS cleanup preserves original and attempts later layouts");
  }
  parameter.Text="一\n二\n三";
  int cleanupCount=0; bool injectCleanup=false;
  using(var multipleCleanup=new TextJustificationShapeSource(host,parameter,null,null,stage=>{
   if(stage=="layout" && injectCleanup) { cleanupCount++; if(cleanupCount!=3) throw new InvalidOperationException("layout-"+cleanupCount); }
  })) {
   multipleCleanup.Update(time); var beforeCleanup=multipleCleanup.Output.NativePointer; injectCleanup=true;
   Exception? observed=null; try { multipleCleanup.Update(time); } catch(Exception e) {observed=e;}
   var failures=observed is AggregateException a ? a.Flatten().InnerExceptions.Select(e=>e.Message).ToArray() : new[]{observed?.Message};
   if(cleanupCount!=3 || !failures.SequenceEqual(new[]{"layout-1","layout-2"})) throw new Exception("multiple layout cleanup failures not preserved");
   Console.WriteLine($"PASS multiple after-Dispose hooks attempted={cleanupCount} errors={string.Join("|",failures)}");
   if(multipleCleanup.Output.NativePointer!=beforeCleanup) throw new Exception("cleanup error replaced old output");
   Console.WriteLine("PASS cleanup error retains old output");
   injectCleanup=false; multipleCleanup.Update(time); Console.WriteLine("PASS layout cleanup failure redraw");
  }
  parameter.Text="日本語\n短い";
  // Use two valid but independent resource domains to observe Direct2D's deferred error.
  D3D11CreateDevice(IntPtr.Zero,DriverType.Warp,DeviceCreationFlags.BgraSupport,new[]{Vortice.Direct3D.FeatureLevel.Level_11_0},out ID3D11Device? otherD3d).CheckError();
  if(otherD3d is null) throw new Exception("second WARP device null");
  using(otherD3d) using(var otherDxgi=otherD3d.QueryInterface<IDXGIDevice>()) using(var otherDevice=D2D1CreateDevice(otherDxgi,null)) using(var otherContext=otherDevice.CreateDeviceContext()) using(var foreign=otherContext.CreateCommandList()) using(var probe=device.CreateDeviceContext()) {
   probe.Target=foreign;
   Console.WriteLine("OBS cross-domain SetTarget returned without managed exception");
   probe.BeginDraw(); probe.Clear(null); var crossResult=probe.EndDraw();
   Console.WriteLine($"OBS cross-domain EndDraw result={crossResult}");
   if(crossResult.Success) throw new Exception("expected deferred cross-domain failure");
   Console.WriteLine("PASS actual cross-domain Target failure reported at EndDraw");
  }
  var stages=new List<string>(); bool injectAll=false;
  using(var allCleanup=new TextJustificationShapeSource(host,parameter,_=>{if(injectAll) throw new InvalidOperationException("draw-original");},null,stage=>{
   if(!injectAll) return; stages.Add(stage);
   if(stage is "brush" or "format" or "factory") throw new InvalidOperationException("cleanup-"+stage);
  })) {
   allCleanup.Update(time); var saved=allCleanup.Output.NativePointer; injectAll=true;
   Exception? err=null; try {allCleanup.Update(time);} catch(Exception e) {err=e;}
   var errors=err is AggregateException a ? a.Flatten().InnerExceptions.Select(e=>e.Message).ToArray() : new[]{err?.Message};
   if(!errors.SequenceEqual(new[]{"draw-original","cleanup-brush","cleanup-format","cleanup-factory"})) throw new Exception("cleanup exception order");
   if(!stages.SequenceEqual(new[]{"target","brush","layout","layout","format","factory"})) throw new Exception("cleanup attempt order");
   if(allCleanup.Output.NativePointer!=saved) throw new Exception("old output changed");
   Console.WriteLine("PASS composite cleanup errors="+string.Join("|",errors)+" cleanup-order="+string.Join("|",stages));
   injectAll=false; allCleanup.Update(time); Console.WriteLine("PASS composite cleanup redraw");
  }
  foreach(var failureStage in new[]{"end","close","restore"}) {
   bool active=false; int released=0;
   using var subject=new TextJustificationShapeSource(host,parameter,context=>{if(active && failureStage=="end") context.BeginDraw();},(stage,_,_)=>{
    if(active && failureStage=="close" && stage=="before-close") throw new InvalidOperationException("fault-close");
    if(active && failureStage=="restore" && stage=="before-target-restore") throw new InvalidOperationException("fault-restore");
   },stage=>{if(active && stage=="layout") {released++; if(released==1) throw new InvalidOperationException("layout-post-dispose");}});
   subject.Update(time); var oldValue=subject.Output.NativePointer; active=true;
   Exception? caught=null; try{subject.Update(time);} catch(Exception e){caught=e;}
   var es=caught is AggregateException ag ? ag.Flatten().InnerExceptions.ToArray() : Array.Empty<Exception>();
   if(es.Length!=2 || es[1].Message!="layout-post-dispose" || released!=2 || subject.Output.NativePointer!=oldValue) throw new Exception("combined cleanup failed "+failureStage);
   if(failureStage=="end" && es[0] is not SharpGen.Runtime.SharpGenException) throw new Exception("missing EndDraw error");
   if(failureStage!="end" && es[0].Message!="fault-"+failureStage) throw new Exception("missing stage error");
   if(failureStage=="restore") dc.Target=previous;
   active=false; subject.Update(time);
   Console.WriteLine($"PASS {failureStage}+layout post-dispose preserved both, attempted={released}, redraw=pass");
  }
  parameter.Mode=YMMTextJustification.Layout.Mode.FixedWidth; parameter.JustifyLast=true;
  var layout1Stages=new List<string>();
  using(var layout1Subject=new TextJustificationShapeSource(host,parameter,null,null,stage=>{
   layout1Stages.Add(stage);
   if(stage=="layout1-use") throw new InvalidOperationException("layout1-operation");
   if(stage=="layout1") throw new InvalidOperationException("layout1-dispose-after");
  })) {
   Exception? error=null; try {layout1Subject.Update(time);} catch(Exception e) {error=e;}
   var errors=error is AggregateException a ? a.Flatten().InnerExceptions.Select(e=>e.Message).ToArray() : new[]{error?.Message};
   Console.WriteLine("OBS layout1 errors="+string.Join("|",errors)+" cleanup="+string.Join("|",layout1Stages));
   if(!errors.Contains("layout1-operation") || !errors.Contains("layout1-dispose-after")) throw new Exception("layout1 primary error lost");
   Console.WriteLine("PASS layout1 primary and cleanup preserved");
  }
  parameter.Mode=YMMTextJustification.Layout.Mode.LongestLine; parameter.JustifyLast=false;
  bool injectOld=false; ID2D1CommandList? newCandidate=null;
  using(var oldDisposeSubject=new TextJustificationShapeSource(host,parameter,null,(stage,_,next)=>{
   if(injectOld && stage=="before-output-commit") newCandidate=next;
  },stage=>{if(injectOld && stage=="old-output") throw new InvalidOperationException("old-output-after-dispose");})) {
   oldDisposeSubject.Update(time); var oldWrapper=oldDisposeSubject.Output; injectOld=true;
   try {oldDisposeSubject.Update(time); throw new Exception("old output fault not raised");}
   catch(InvalidOperationException e) when(e.Message=="old-output-after-dispose") { }
   bool oldIsDisposed=oldWrapper.NativePointer==IntPtr.Zero;
   bool newIsLive=newCandidate is not null && newCandidate.NativePointer!=IntPtr.Zero;
   bool outputIsNew=ReferenceEquals(oldDisposeSubject.Output,newCandidate);
   Console.WriteLine($"PASS old-output-after-dispose old_disposed={oldIsDisposed} new_live={newIsLive} output_is_new={outputIsNew}");
   if(!oldIsDisposed || !newIsLive || !outputIsNew) throw new Exception("output ownership inconsistent after old disposal failure");
   injectOld=false; oldDisposeSubject.Update(time); Console.WriteLine("PASS redraw after old-output boundary failure");
  }
  bool sourceDisposeFault=false;
  var disposeSubject=new TextJustificationShapeSource(host,parameter,null,null,stage=>{
   if(sourceDisposeFault && stage=="source-output") throw new InvalidOperationException("source-output-after-dispose");
  });
  disposeSubject.Update(time); sourceDisposeFault=true;
  try {disposeSubject.Dispose(); throw new Exception("source dispose fault missing");}
  catch(InvalidOperationException e) when(e.Message=="source-output-after-dispose") { }
  try { _=disposeSubject.Output; throw new Exception("disposed output was exposed"); }
  catch(InvalidOperationException e) when(e.Message=="Update must run first.") { Console.WriteLine("PASS Source.Dispose failure leaves no output"); }
  TargetIsPrevious("source dispose failure; no retry");
  sourceDisposeFault=false; disposeSubject.Dispose();
  try { _=disposeSubject.Output; throw new Exception("disposed output was exposed on repeat"); }
  catch(InvalidOperationException e) when(e.Message=="Update must run first.") { Console.WriteLine("PASS repeat Dispose does not expose or retry old wrapper"); }
  bool failBeforeSource=false;
  var beforeSubject=new TextJustificationShapeSource(host,parameter,null,null,stage=>{if(failBeforeSource && stage=="source-before-dispose") throw new InvalidOperationException("source-before");});
  beforeSubject.Update(time); var beforeOutput=beforeSubject.Output; failBeforeSource=true;
  try {beforeSubject.Dispose(); throw new Exception("source-before fault missing");} catch(InvalidOperationException e) when(e.Message=="source-before") { }
  if(!ReferenceEquals(beforeOutput,beforeSubject.Output) || beforeOutput.NativePointer==IntPtr.Zero) throw new Exception("pre-dispose failure lost old Output");
  Console.WriteLine("PASS source before-dispose failure retains live output");
  failBeforeSource=false; beforeSubject.Dispose();
  bool failBeforeOld=false; ID2D1Image? retainedOld=null;
  using(var beforeOldSubject=new TextJustificationShapeSource(host,parameter,null,null,stage=>{
   if(failBeforeOld && stage=="before-old-output-dispose") throw new InvalidOperationException("old-before-dispose");
  })) {
   beforeOldSubject.Update(time); retainedOld=beforeOldSubject.Output; failBeforeOld=true;
   try {beforeOldSubject.Update(time); throw new Exception("old-before fault missing");} catch(InvalidOperationException e) when(e.Message=="old-before-dispose") { }
   if(retainedOld.NativePointer==IntPtr.Zero || beforeOldSubject.Output.NativePointer==IntPtr.Zero || ReferenceEquals(retainedOld,beforeOldSubject.Output)) throw new Exception("old-before output ownership incorrect");
   Console.WriteLine("PASS old-dispose before hook: new published and valid; old release unknown");
   // The fixture owns the retained reference after this simulated pre-Dispose fault.
   retainedOld.Dispose();
  }
  var configParameter=new TextJustificationShapeParameter { Text="MMMMM\nab", Font="Arial", Mode=YMMTextJustification.Layout.Mode.Normal, JustifyLast=true };
  using(var configSource=configParameter.CreateShapeSource(host)) {
   configSource.Update(time); var normalOutput=configSource.Output; var normalBounds=dc.GetImageLocalBounds(normalOutput);
   configParameter.Mode=YMMTextJustification.Layout.Mode.FixedWidth; configParameter.Width.SetFirstValue(300); configParameter.MaxSpacing.SetFirstValue(100);
   configSource.Update(time); var fixedOutput=configSource.Output; var fixedBounds=dc.GetImageLocalBounds(fixedOutput);
   Console.WriteLine($"R12 bounds normal={normalBounds} fixed={fixedBounds} oldDisposed={normalOutput.NativePointer==IntPtr.Zero}");
   if(ReferenceEquals(normalOutput,fixedOutput) || normalOutput.NativePointer!=IntPtr.Zero) throw new Exception("configuration update did not replace old output");
   if(fixedBounds.Right <= normalBounds.Right+1) throw new Exception("fixed width did not enlarge actual command-list bounds");
   var held=fixedOutput.NativePointer; configParameter.Mode=(YMMTextJustification.Layout.Mode)999;
   try {configSource.Update(time); throw new Exception("undefined mode accepted");} catch(ArgumentException) { }
   if(configSource.Output.NativePointer!=held) throw new Exception("invalid configuration changed output");
   Console.WriteLine("PASS R12 configuration changes affect command list; invalid mode preserves output");
   configParameter.Mode=YMMTextJustification.Layout.Mode.Normal; configParameter.FontSize.SetFirstValue(72); configSource.Update(time); var largeBounds=dc.GetImageLocalBounds(configSource.Output);
   if(largeBounds.Right<=normalBounds.Right) throw new Exception("font size did not change rendered bounds");
   configParameter.Text="A"; configSource.Update(time); var shortBounds=dc.GetImageLocalBounds(configSource.Output);
   if(shortBounds.Right>=largeBounds.Right) throw new Exception("text change did not change rendered bounds");
   Console.WriteLine($"PASS R12 font size and text redraw bounds size72={largeBounds.Right} textA={shortBounds.Right}");
   configParameter.Font="Arial"; configParameter.Mode=YMMTextJustification.Layout.Mode.FixedWidth;
   foreach(double v in new[]{-1d,0d,10001d,double.NaN,double.PositiveInfinity,double.NegativeInfinity}) {
    configParameter.Width.SetFirstValue(v); Console.WriteLine($"OBS animation width input={v} evaluated={configParameter.Width.GetValue(time.ItemPosition.Frame,time.ItemDuration.Frame,time.FPS)}"); var oldPointer=configSource.Output.NativePointer;
    try {configSource.Update(time); Console.WriteLine($"OBS actual Update fixed width input={v} success");}
    catch(Exception e) {if(configSource.Output.NativePointer!=oldPointer) throw new Exception("width failure changed output"); Console.WriteLine($"OBS actual Update fixed width input={v} exception={e.GetType().Name} oldOutputPreserved=true");}
   }
   configParameter.Mode=YMMTextJustification.Layout.Mode.Normal;
   configParameter.Font="__R12_missing_font_for_test__";
   try {configSource.Update(time); Console.WriteLine("OBS missing font update succeeded; actual fallback face unverified");}
   catch(Exception e) {Console.WriteLine("OBS missing font update failed type="+e.GetType().Name);}
  }
  var jsonType=typeof(YukkuriMovieMaker.Plugin.Shape.IShapeParameter).Assembly.GetType("YukkuriMovieMaker.Json.Json")!;
  var encode=jsonType.GetMethods(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static).Single(m=>m.Name=="GetJsonText" && m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationShapeParameter));
  var decode=jsonType.GetMethods(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static).Single(m=>m.Name=="LoadFromText" && m.IsGenericMethodDefinition).MakeGenericMethod(typeof(TextJustificationShapeParameter));
  foreach(var mode in new[]{YMMTextJustification.Layout.Mode.Normal,YMMTextJustification.Layout.Mode.LongestLine,YMMTextJustification.Layout.Mode.FixedWidth}) {
   var original=new TextJustificationShapeParameter {Text="日本語の長い文章\n短い行\n\n最終行",Font="Yu Gothic",Mode=mode,JustifyLast=false};
   original.Width.SetFirstValue(280);original.FontSize.SetFirstValue(36);original.MaxSpacing.SetFirstValue(40);
   string synthetic=(string)encode.Invoke(null,[original,null])!;
   var restored=(TextJustificationShapeParameter)decode.Invoke(null,[synthetic])!;
   using var src=original.CreateShapeSource(host);using var dst=restored.CreateShapeSource(host);
   src.Update(time);dst.Update(time);
   var before=dc.GetImageLocalBounds(src.Output);var after=dc.GetImageLocalBounds(dst.Output);
   if(before.Left!=after.Left || before.Top!=after.Top || before.Right!=after.Right || before.Bottom!=after.Bottom) throw new Exception("synthetic JSON restored bounds differ: "+mode);
   Console.WriteLine($"PASS R12A SDK JSON restored Source mode={mode} before={before} after={after}; independent bounds only");
  }
  dc.Target=null;
 }
 SegmentEditorTests.Run();
 AdvancedEditorTests.Run();
 return 0;
}
sealed class TestDevices(ID2D1DeviceContext6 context) : IGraphicsDevicesAndContext
{
 public ID2D1DeviceContext6 DeviceContext => context;
 public D3DDevices D3D => throw new NotSupportedException();
 public DXGIDevices DXGI => throw new NotSupportedException();
 public D2DDevices D2D => throw new NotSupportedException();
 public MFDevices MF => throw new NotSupportedException();
 public CacheProvider CacheProvider => throw new NotSupportedException();
 public IGraphicsDevicesAndContext CreateContext() => throw new NotSupportedException();
 public void Dispose() { }
}
