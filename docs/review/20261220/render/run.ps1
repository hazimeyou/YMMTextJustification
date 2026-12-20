# Run from the review checkout root, YMM4_DIR pointing at the 4.58 Lite SDK.
param([ValidateSet('v0.3.0','v0.2.0')][string]$Tag='v0.3.0',[string]$Package='')
$ErrorActionPreference='Stop'
if (!(Test-Path "$env:YMM4_DIR/YukkuriMovieMaker.Plugin.dll")) { throw 'YMM4_DIR missing' }
$dir=(New-Item -ItemType Directory -Path ".ci/render-$Tag-$(New-Guid)").FullName
if ($Package) {
 if ($Tag -ne 'v0.3.0' -or (Get-FileHash -LiteralPath $Package).Hash -ne '7F47CFC02B26DCD26E385C67FFC050088E4208AFB77B8661E2B99BD88D0D59DE') { throw 'Unexpected release' }
 $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Package).Path)
 try {
  [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('YMMTextJustification/YMMTextJustification.dll'),"$dir/YMMTextJustification.dll")
 } finally { $zip.Dispose() }
} else {
 git archive $Tag --output="$dir/product.zip" -- YMMTextJustification
 if ($LASTEXITCODE) { throw 'archive failed' }
 Expand-Archive "$dir/product.zip" $dir
}
New-Item -ItemType Directory -Path "$dir/Review" | Out-Null
Copy-Item TextEffectTests/TextEffectTests.csproj,TextEffectTests/DecoratedTextRenderer.cs,"$PSScriptRoot/Review.cs","$PSScriptRoot/Boundaries.cs" -Destination "$dir/Review"
if ($Package) {
 $project="$dir/Review/TextEffectTests.csproj"
 [xml]$xml=Get-Content -Raw $project
 $ref=$xml.CreateElement('Reference')
 $ref.SetAttribute('Include','..\YMMTextJustification.dll')
 $existing=$xml.SelectSingleNode('//ProjectReference')
 $null=$existing.ParentNode.ReplaceChild($ref,$existing)
 $xml.Save($project)
}
# Retain the probe's position calculation. Also observe native run boundaries and distinct font faces.
$probe=Get-Content TextEffectTests/GlyphProbe.cs -Raw
$probe=$probe.Replace('private readonly List<Glyph>', 'internal static int Runs; internal static readonly HashSet<IntPtr> Faces = []; private readonly List<Glyph>')
$probe=$probe.Replace('commands.Stream(sink);', 'Runs = 0; Faces.Clear(); commands.Stream(sink);')
$probe=$probe.Replace('double x = origin.X;', 'Runs++; Faces.Add(run.FontFace!.NativePointer); double x = origin.X;')
Set-Content "$dir/Review/GlyphProbe.cs" $probe
dotnet run -c Release --project "$dir/Review" -- "$dir/results"
if ($LASTEXITCODE) { throw 'review failed' }
if ($Package) {
 $path=Get-ChildItem "$dir/Review/bin/Release" -Recurse -Filter YMMTextJustification.dll
 if (!$path -or (Get-FileHash $path.FullName).Hash -ne (Get-FileHash "$dir/YMMTextJustification.dll").Hash) { throw 'Wrong DLL copied' }
}
Write-Output $dir
