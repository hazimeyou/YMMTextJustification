param([string]$SdkDirectory, [string]$ResultsDirectory = ".ci/results", [string]$Version = '')
$ErrorActionPreference = 'Stop'
$pluginProject = Join-Path $PSScriptRoot '../YMMTextJustification/YMMTextJustification.csproj'
if (!$Version) {
    $Version = (& dotnet msbuild $pluginProject -nologo -getProperty:Version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0) { throw 'Could not evaluate project version' }
}
if ($Version) {
    if ($Version -notmatch '^v?([0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?)$') { throw 'Invalid release version' }
    $Version = $Matches[1]
}
$releaseNotesPath = Join-Path $PSScriptRoot "../docs/release/v$Version-release-notes.md"
$packageReadmePath = Join-Path $PSScriptRoot "../docs/release/v$Version-package-readme.md"
$releaseNotesHeading = [string](Get-Content -LiteralPath $releaseNotesPath -TotalCount 1)
if ($releaseNotesHeading.Trim() -cne "# YMMTextJustification $Version") {
    throw 'Release notes version does not match the requested version. Update the release notes before tagging.'
}
$readmeHeading = [string](Get-Content -LiteralPath $packageReadmePath -TotalCount 1)
if ($readmeHeading.Trim() -cne "# YMMTextJustification v$Version") {
    throw 'Package README version does not match the requested version.'
}
if ($SdkDirectory) { $env:YMM4_DIR = [IO.Path]::GetFullPath($SdkDirectory) }
if (!$env:YMM4_DIR -or !(Test-Path -LiteralPath (Join-Path $env:YMM4_DIR 'YukkuriMovieMaker.Plugin.dll'))) {
    throw 'Run prepare-sdk.ps1 first, or pass -SdkDirectory.'
}
$results = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ResultsDirectory)
# Keep logs from an earlier run intact, even if that run stopped before packaging.
if (Test-Path -LiteralPath $results) { throw 'Results directory already exists. Choose a new directory.' }
if ([version]($Version.Split('-')[0]) -lt [version]'0.3.2') {
    throw 'Localized builds require version 0.3.2 or later. Use the original source commit to reproduce an older package.'
}
New-Item -ItemType Directory -Path $results | Out-Null
$checks = [Collections.Generic.List[object]]::new()
function Invoke-Dotnet([string]$Name, [string[]]$Arguments) {
    if ($Version) { $Arguments = @($Arguments[0], "-p:Version=$Version") + $Arguments[1..($Arguments.Length - 1)] }
    & dotnet @Arguments *> (Join-Path $results "$Name.log")
    $code = $LASTEXITCODE
    $checks.Add([pscustomobject]@{name=$Name;exitCode=$code;status=$(if($code -eq 0){'PASS'}else{'FAIL'})})
    if ($code -ne 0) { Get-Content (Join-Path $results "$Name.log") -Tail 30; throw "$Name failed ($code)" }
    Write-Host "PASS $Name"
}
function Get-PluginTargetPath([string]$Configuration) {
    $path = (& dotnet msbuild $pluginProject -nologo "-p:Configuration=$Configuration" "-p:Version=$Version" -getProperty:TargetPath | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or !$path -or !(Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Could not locate the $Configuration plugin DLL"
    }
    return $path
}
Push-Location -LiteralPath (Join-Path $PSScriptRoot '..')
try {
    & (Join-Path $PSScriptRoot 'prepare-localization.ps1')
    & pwsh -NoProfile -File (Join-Path $PSScriptRoot '../tests/test-sdk-cache.ps1') *> (Join-Path $results 'sdk-cache-tests.log')
    if ($LASTEXITCODE -ne 0) { throw 'SDK cache regression failed' }
    & python tests/test_packaging.py *> (Join-Path $results 'packaging-tests.log')
    if ($LASTEXITCODE -ne 0) { throw 'Packaging regression failed' }
    $checks.Add([pscustomobject]@{name='sdk-cache-and-packaging';exitCode=0;status='PASS'})
    Invoke-Dotnet 'release-build' @('build','YMMTextJustification','-c','Release','-p:DebugType=None','-p:DebugSymbols=false')
    Invoke-Dotnet 'release-test-build' @('build','YMMTextJustification','-c','ReleaseTest','-p:DebugType=None','-p:DebugSymbols=false')
    Invoke-Dotnet 'state' @('run','--project','StateTests','-c','Release')
    Invoke-Dotnet 'text-effect' @('run','--project','TextEffectTests','-c','Release','-p:DebugType=None','-p:DebugSymbols=false','--',(Join-Path $results 'text-effect-renders'))
    Invoke-Dotnet 'layout' @('run','--project','LayoutTests','-c','Release')
    Invoke-Dotnet 'directwrite' @('run','--project','DirectWriteProbe','-c','Release')
    Invoke-Dotnet 'render' @('run','--project','RenderHarness','-c','Release','--',(Join-Path $results 'renders'))
    Invoke-Dotnet 'rendering-tests' @('run','--project','RenderingTests','-c','Release')
    Invoke-Dotnet 'candidate-build' @('build','YMMTextJustification','-c','Release','-t:Rebuild','-p:DebugType=None','-p:DebugSymbols=false')
    $dll = Get-PluginTargetPath 'Release'
    $testDll = Get-PluginTargetPath 'ReleaseTest'
    $sourceHead = (& git rev-parse HEAD).Trim()
    if ($LASTEXITCODE -ne 0 -or $sourceHead -notmatch '^[0-9a-f]{40}$') { throw 'Could not resolve source commit' }
    Invoke-Dotnet 'inspect-release' @('run','--project','tools/ReleaseInspection','-c','Release','--',$dll,'release',$Version,$sourceHead)
    Invoke-Dotnet 'inspect-test' @('run','--project','tools/ReleaseInspection','-c','Release','--no-build','--',$testDll,'test')
    $package = Join-Path $results 'package'
    & python tools/release/package.py --output-dir $package --release-dll $dll --readme $packageReadmePath --version $Version --source-head $sourceHead
    if ($LASTEXITCODE -ne 0) { throw 'YMMe packaging failed' }
    Copy-Item -LiteralPath $releaseNotesPath -Destination (Join-Path $package 'RELEASE-NOTES.md')
    $hash = & python tools/release/verify_package.py $package --version $Version --source-head $sourceHead
    if ($LASTEXITCODE -ne 0) { throw 'YMMe release files do not match the source commit' }
    $checks.Add([pscustomobject]@{name='ymme';exitCode=0;status='PASS';sha256=$hash})
    # Run the editor contract against the actual packaged DLLs. Start a fresh
    # process per case so ResourceManager cannot reuse a previously loaded satellite.
    $runner = (& dotnet msbuild StateTests -nologo -p:Configuration=Release -getProperty:TargetPath | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $runner -PathType Leaf)) { throw 'Missing StateTests runner' }
    $probe = Join-Path $results 'package-probe'
    New-Item -ItemType Directory -Path $probe | Out-Null
    foreach ($ext in @('dll', 'runtimeconfig.json', 'deps.json')) {
        Copy-Item -LiteralPath ([IO.Path]::ChangeExtension($runner, $ext)) -Destination $probe
    }
    $archive = [IO.Compression.ZipFile]::OpenRead((Join-Path $package 'YMMTextJustification.ymme'))
    try {
        foreach ($path in @('YMMTextJustification.dll', 'en/YMMTextJustification.resources.dll')) {
            $entry = $archive.GetEntry("YMMTextJustification/$path")
            $destination = Join-Path $probe $path
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination)) | Out-Null
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $destination)
            $case = if ($path.StartsWith('en/')) { 'localized-package' } else { 'without-english' }
            & dotnet (Join-Path $probe 'StateTests.dll') "--$case" *> (Join-Path $results "$case.log")
            $code = $LASTEXITCODE
            $checks.Add([pscustomobject]@{name=$case;exitCode=$code;status=$(if($code -eq 0){'PASS'}else{'FAIL'})})
            if ($code -ne 0) { Get-Content (Join-Path $results "$case.log") -Tail 30; throw "$case failed" }
            Write-Host "PASS $case"
        }
    } finally { $archive.Dispose() }
}
finally {
    Pop-Location
    ConvertTo-Json -InputObject @($checks.ToArray()) -Depth 5 | Set-Content -Encoding utf8 (Join-Path $results 'test-results.json')
}
