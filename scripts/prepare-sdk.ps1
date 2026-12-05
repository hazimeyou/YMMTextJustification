param([string]$OutputDir = ".ci/sdk-4.58.0.0")
$ErrorActionPreference = 'Stop'
$env:YMM4_DIR = $null
. (Join-Path $PSScriptRoot 'verify-sdk-cache.ps1')
$expected = '88cd71150463233e58a20ddffb5af815449fc7b52839a7cc6c9813551fd031ca'
$url = 'https://github.com/manju-summoner/YukkuriMovieMaker4/releases/download/v4.58.0.0/YukkuriMovieMaker_v4.58.0.0_Lite.zip'
$root = [IO.Path]::GetFullPath($OutputDir)
New-Item -ItemType Directory -Force $root | Out-Null
$archive = Join-Path $root 'sdk.zip'
if (!(Test-Path -LiteralPath $archive)) {
    Invoke-WebRequest -Uri $url -OutFile $archive -TimeoutSec 300
}
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant() -ne $expected) {
    throw "SDK archive SHA-256 mismatch. Remove the failed download in the dedicated SDK output before retrying."
}
$extract = Join-Path $root 'extracted'
if (!(Test-Path -LiteralPath $extract)) {
    Expand-Archive -LiteralPath $archive -DestinationPath $extract
}
Assert-SdkCache -Archive $archive -Directory $extract
$plugins = @(Get-ChildItem -LiteralPath $extract -Recurse -File -Filter YukkuriMovieMaker.Plugin.dll)
if ($plugins.Count -ne 1) { throw 'Expected exactly one SDK Plugin.dll' }
$sdkDirectory = $plugins[0].DirectoryName
$required = @('YukkuriMovieMaker.Plugin.dll','YukkuriMovieMaker.Controls.dll',
    'Vortice.Direct2D1.dll','Vortice.Direct3D11.dll','Vortice.DXGI.dll','Vortice.DirectX.dll',
    'Vortice.Mathematics.dll','SharpGen.Runtime.dll','SharpGen.Runtime.COM.dll')
foreach ($name in $required) {
    if (!(Test-Path -LiteralPath (Join-Path $sdkDirectory $name))) { throw "Missing SDK DLL $name" }
}
$env:YMM4_DIR = $sdkDirectory
Write-Host 'Verified YMM4 Lite 4.58.0.0 archive, complete extracted contents and required SDK files.'
