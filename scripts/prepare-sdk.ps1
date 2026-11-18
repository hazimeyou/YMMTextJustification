param([string]$OutputDir = ".ci/sdk")
$ErrorActionPreference = 'Stop'
$env:YMM4_DIR = $null
. (Join-Path $PSScriptRoot 'verify-sdk-cache.ps1')
$expected = '47837e0aa514533bdeb3d018ff28fbac8d2a57e8d6a5665ddfb72e9329ec0553'
$url = 'https://github.com/manju-summoner/YukkuriMovieMaker4/releases/download/v4.57.0.1/YukkuriMovieMaker_v4.57.0.1_Lite.zip'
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
Write-Host 'Verified YMM4 Lite 4.57.0.1 archive, complete extracted contents and required SDK files.'
