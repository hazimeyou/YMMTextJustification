# Keep the upstream analyzer and its MSBuild task private to this checkout.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$commit = '3f358dd4ef27dca17f223a0f045ea40b03842081'
$sha256 = 'AD31C3FC2B64960516F49C4DBD622BF0EAE0602ED6DBD119F47D4AB5269383AE'
$cache = Join-Path $PSScriptRoot '../.ci'
$folder = Join-Path $cache "YukkuriMovieMaker.Generator-$commit"
$archive = "$folder.zip"
if (!(Test-Path -LiteralPath $cache)) { New-Item -ItemType Directory -Path $cache | Out-Null }
if (!(Test-Path -LiteralPath $archive)) {
    $temp = "$archive.$([guid]::NewGuid()).tmp"
    try {
        Invoke-WebRequest -Uri "https://codeload.github.com/manju-summoner/YukkuriMovieMaker.Generator/zip/$commit" -OutFile $temp -TimeoutSec 60
        if ((Get-FileHash -LiteralPath $temp).Hash -ne $sha256) { throw 'Unexpected YMM generator archive' }
        Move-Item -LiteralPath $temp -Destination $archive
    } finally {
        if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
    }
}
if ((Get-FileHash -LiteralPath $archive).Hash -ne $sha256) { throw 'Unexpected cached YMM generator archive' }
if (!(Test-Path -LiteralPath $folder)) {
    [IO.Compression.ZipFile]::ExtractToDirectory($archive, $cache)
}
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    foreach ($entry in $zip.Entries) {
        if (!$entry.Name) { continue }
        $stream = $entry.Open()
        try { $expected = (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
        if ((Get-FileHash -LiteralPath (Join-Path $cache $entry.FullName)).Hash -ne $expected) {
            throw "Modified generator source in $folder"
        }
    }
} finally { $zip.Dispose() }
Write-Host "Verified YukkuriMovieMaker.Generator $commit"
