param(
    [Parameter(Mandatory)] [string]$Scratch,
    [ValidateSet('soak','benchmark','stress','inspect','outline','map','failure','longtext','outlinecost','independent','lifetime')] [string]$Mode = 'benchmark',
    [ValidateRange(1, 1800)] [int]$Seconds = 1800,
    [ValidateSet('v0.3.0','v0.2.0')] [string]$Version = 'v0.3.0'
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
if ($Version -eq 'v0.2.0' -and $Mode -ne 'benchmark') { throw 'Version comparison is supported for benchmark only' }
$commit = if ($Version -eq 'v0.2.0') { 'a23b2bb9f4188f49a0770d54037f50593425cf1f' } else { 'c1ba0e70a3af7fa54c4c001a13bc97cd4bbdbf20' }
if (Test-Path -LiteralPath $Scratch) { throw 'Use a new scratch folder' }
if (!(Test-Path (Join-Path $env:YMM4_DIR 'YukkuriMovieMaker.Plugin.dll'))) { throw 'Set YMM4_DIR to SDK folder' }
$root = (New-Item -Type Directory -Path $Scratch).FullName
$override = Join-Path $root 'sandbox'
git archive c1ba0e70a3af7fa54c4c001a13bc97cd4bbdbf20 --output="$root/template.zip" global.json TextEffectTests
git archive $commit --output="$root/source.zip" YMMTextJustification
Expand-Archive "$root/template.zip" $override
Expand-Archive "$root/source.zip" $override
$project = Join-Path $override Perf
New-Item -Type Directory -Path $project | Out-Null
Copy-Item "$override/TextEffectTests/TextEffectTests.csproj","$override/TextEffectTests/DecoratedTextRenderer.cs" $project
if ($Mode -eq 'independent') { Copy-Item "$override/TextEffectTests/GlyphProbe.cs" $project }
# Reuse only the device, input factories and SDK stubs. No changes to existing files.
$source = (Get-Content -Raw "$override/TextEffectTests/Program.cs").Replace("`r",'')
$prefix = $source.Substring(0,$source.IndexOf(' byte[] Pixels('))
$tail = $source.Substring($source.IndexOf('sealed class TestDevices('))
$code = Get-Content -Raw "$PSScriptRoot/$Mode.cs.txt"
"using System.Diagnostics;`nusing System.Globalization;`n$prefix`n$code`n }`n}`n$tail" | Set-Content "$project/Program.cs" -Encoding utf8
Push-Location $override
try {
    dotnet build Perf -c Release -p:DebugType=None -p:DebugSymbols=false
    $exe = Get-ChildItem Perf/bin/Release -Recurse -Filter TextEffectTests.dll | Select-Object -First 1
    if (!$exe) { throw 'Missing assembly' }
    dotnet $exe.FullName $Seconds | Tee-Object -FilePath "$root/$Mode.csv"
} finally { Pop-Location }
