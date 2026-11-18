$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../scripts/verify-sdk-cache.ps1')
$root = Join-Path ([IO.Path]::GetFullPath('.ci/sdk-tests')) ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root -Force | Out-Null
$zipPath = Join-Path $root 'sdk.zip'
$directory = Join-Path $root 'extracted'
$zip = [IO.Compression.ZipFile]::Open($zipPath, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($name in @('Plugin.dll', '日本語/nested.dll')) {
        $stream = $zip.CreateEntry($name).Open()
        try { $stream.Write([byte[]](1,2,3,4)) } finally { $stream.Dispose() }
    }
} finally { $zip.Dispose() }
Expand-Archive -LiteralPath $zipPath -DestinationPath $directory
function Reject([scriptblock]$Action, [string]$Expected) {
    try { & $Action } catch {
        if ($_.Exception.Message -notlike $Expected) { throw }
        return
    }
    throw "Expected rejection: $Expected"
}
Assert-SdkCache $zipPath $directory
Assert-SdkCache $zipPath $directory
Write-Host 'PASS SDK cache normal and repeated verification (synthetic archive)'
$dll = Join-Path $directory 'Plugin.dll'
[IO.File]::WriteAllBytes($dll, [byte[]](4,3,2,1))
Reject { Assert-SdkCache $zipPath $directory } 'SDK cache content mismatch*'
Write-Host 'PASS SDK cache same-size DLL tampering rejected'
[IO.File]::WriteAllBytes($dll, [byte[]](1,2,3,4))
Move-Item -LiteralPath $dll -Destination (Join-Path $root 'held.dll')
Reject { Assert-SdkCache $zipPath $directory } 'SDK cache file missing*'
Move-Item -LiteralPath (Join-Path $root 'held.dll') -Destination $dll
Write-Host 'PASS SDK cache missing DLL rejected'
$extra = Join-Path $directory 'injected.dll'
[IO.File]::WriteAllBytes($extra, [byte[]](1))
Reject { Assert-SdkCache $zipPath $directory } 'Unexpected SDK cache file*'
Move-Item -LiteralPath $extra -Destination (Join-Path $root 'held-extra.dll')
Assert-SdkCache $zipPath $directory
Write-Host 'PASS SDK cache extra DLL rejected and repaired cache revalidated'
$fresh = Join-Path $root 're-extracted'
Expand-Archive -LiteralPath $zipPath -DestinationPath $fresh
Assert-SdkCache $zipPath $fresh
Write-Host 'PASS SDK fresh extraction verified without deleting failed cache'

# Real prepare entry rejects a non-pinned ZIP before extracting or exposing YMM4_DIR.
$env:YMM4_DIR = 'must-not-survive-failure'
Reject { & (Join-Path $PSScriptRoot '../scripts/prepare-sdk.ps1') -OutputDir $root } 'SDK archive SHA-256 mismatch*'
if ($env:YMM4_DIR) { throw 'Failed preparation exposed an SDK directory.' }
Assert-SdkCache $zipPath $directory
Write-Host 'PASS invalid pinned ZIP hash rejected; cache preserved; SDK environment cleared'

foreach ($name in @('../escape.dll', 'C:/absolute.dll', 'nested\escape.dll')) {
    $unsafe = Join-Path $root ([Guid]::NewGuid().ToString('N') + '.zip')
    $zip = [IO.Compression.ZipFile]::Open($unsafe, [IO.Compression.ZipArchiveMode]::Create)
    try { [void]$zip.CreateEntry($name) } finally { $zip.Dispose() }
    Reject { Assert-SdkCache $unsafe $directory } 'Unsafe SDK archive entry*'
}
Write-Host 'PASS SDK unsafe archive paths rejected'
$duplicate = Join-Path $root 'duplicate.zip'
$zip = [IO.Compression.ZipFile]::Open($duplicate, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($name in @('Plugin.dll', 'PLUGIN.dll')) {
        $stream = $zip.CreateEntry($name).Open()
        try { $stream.Write([byte[]](1,2,3,4)) } finally { $stream.Dispose() }
    }
} finally { $zip.Dispose() }
Reject { Assert-SdkCache $duplicate $directory } 'Duplicate SDK archive entry*'
Write-Host 'PASS SDK Windows-case duplicate archive entries rejected'
