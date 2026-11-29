param([string]$SdkDirectory, [string]$ResultsDirectory = ".ci/results", [string]$Version = '')
$ErrorActionPreference = 'Stop'
if (!$Version) {
    $Version = (& dotnet msbuild (Join-Path $PSScriptRoot '../YMMTextJustification/YMMTextJustification.csproj') -nologo -getProperty:Version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0) { throw 'Could not evaluate project version' }
}
if ($Version) {
    if ($Version -notmatch '^v?([0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?)$') { throw 'Invalid release version' }
    $Version = $Matches[1]
}
$releaseNotesPath = Join-Path $PSScriptRoot '../docs/release/v0.1.0-release-notes.md'
$releaseNotesHeading = (Get-Content -LiteralPath $releaseNotesPath -TotalCount 1).Trim()
if ($Version -and $releaseNotesHeading -ne "# YMMTextJustification $Version") {
    throw 'Release notes version does not match the requested version. Update the release notes before tagging.'
}
if ($SdkDirectory) { $env:YMM4_DIR = [IO.Path]::GetFullPath($SdkDirectory) }
if (!(Test-Path -LiteralPath (Join-Path $env:YMM4_DIR 'YukkuriMovieMaker.Plugin.dll'))) {
    throw 'Run prepare-sdk.ps1 first, or pass -SdkDirectory.'
}
$results = [IO.Path]::GetFullPath($ResultsDirectory)
New-Item -ItemType Directory -Force $results | Out-Null
$checks = [Collections.Generic.List[object]]::new()
function Invoke-Dotnet([string]$Name, [string[]]$Arguments) {
    if ($Version) { $Arguments = @($Arguments[0], "-p:Version=$Version") + $Arguments[1..($Arguments.Length - 1)] }
    & dotnet @Arguments *> (Join-Path $results "$Name.log")
    $code = $LASTEXITCODE
    $checks.Add([pscustomobject]@{name=$Name;exitCode=$code;status=$(if($code -eq 0){'PASS'}else{'FAIL'})})
    if ($code -ne 0) { Get-Content (Join-Path $results "$Name.log") -Tail 30; throw "$Name failed ($code)" }
    Write-Host "PASS $Name"
}
try {
    & pwsh -NoProfile -File (Join-Path $PSScriptRoot '../tests/test-sdk-cache.ps1') *> (Join-Path $results 'sdk-cache-tests.log')
    if ($LASTEXITCODE -ne 0) { throw 'SDK cache regression failed' }
    & python tests/test_packaging.py *> (Join-Path $results 'packaging-tests.log')
    if ($LASTEXITCODE -ne 0) { throw 'Packaging regression failed' }
    $checks.Add([pscustomobject]@{name='sdk-cache-and-packaging';exitCode=0;status='PASS'})
    Invoke-Dotnet 'release-build' @('build','YMMTextJustification','-c','Release','-p:DebugType=None','-p:DebugSymbols=false')
    Invoke-Dotnet 'release-test-build' @('build','ShapeLifecycleTests','-c','ReleaseTest')
    Invoke-Dotnet 'lifecycle' @('run','--project','ShapeLifecycleTests','-c','ReleaseTest','--no-build')
    Invoke-Dotnet 'state' @('run','--project','StateTests','-c','Release')
    Invoke-Dotnet 'smoke' @('run','--project','ReleaseSmokeTests','-c','Release','-p:DebugType=None','-p:DebugSymbols=false')
    Invoke-Dotnet 'text-effect' @('run','--project','TextEffectTests','-c','Release','-p:DebugType=None','-p:DebugSymbols=false','--',(Join-Path $results 'text-effect-renders'))
    Invoke-Dotnet 'layout' @('run','--project','LayoutTests','-c','Release')
    Invoke-Dotnet 'directwrite' @('run','--project','DirectWriteProbe','-c','Release')
    Invoke-Dotnet 'render' @('run','--project','RenderHarness','-c','Release','--',(Join-Path $results 'renders'))
    Invoke-Dotnet 'rendering-tests' @('run','--project','RenderingTests','-c','Release')
    Invoke-Dotnet 'candidate-build' @('build','YMMTextJustification','-c','Release','-t:Rebuild','-p:DebugType=None','-p:DebugSymbols=false')
    $dll = 'YMMTextJustification/bin/Release/net10.0-windows/YMMTextJustification.dll'
    $sourceHead = (& git rev-parse HEAD).Trim()
    if ($LASTEXITCODE -ne 0 -or $sourceHead -notmatch '^[0-9a-f]{40}$') { throw 'Could not resolve source commit' }
    Invoke-Dotnet 'inspect-release' @('run','--project','tools/ReleaseInspection','-c','Release','--',$dll,'release',$Version,$sourceHead)
    Invoke-Dotnet 'inspect-test' @('run','--project','tools/ReleaseInspection','-c','Release','--no-build','--','YMMTextJustification/bin/ReleaseTest/net10.0-windows/YMMTextJustification.dll','test')
    $package = Join-Path $results 'package'
    & python tools/release/package.py --output-dir $package --release-dll $dll --readme docs/release/v0.1.0-package-readme.md --version $Version --source-head $sourceHead
    if ($LASTEXITCODE -ne 0) { throw 'YMMe packaging failed' }
    $artifactName = 'YMMTextJustification.ymme'
    $hash = (Get-FileHash (Join-Path $package $artifactName) -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $artifactName" | Set-Content -Encoding utf8 (Join-Path $package 'SHA256SUMS.txt')
    $checks.Add([pscustomobject]@{name='ymme';exitCode=0;status='PASS';sha256=$hash})
    Copy-Item -LiteralPath $releaseNotesPath -Destination (Join-Path $package 'RELEASE-NOTES.md')
}
finally {
    ConvertTo-Json -InputObject @($checks.ToArray()) -Depth 5 | Set-Content -Encoding utf8 (Join-Path $results 'test-results.json')
}
