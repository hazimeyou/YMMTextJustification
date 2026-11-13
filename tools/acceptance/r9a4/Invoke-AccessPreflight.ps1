param([Parameter(Mandatory=$true)][string]$ConfigPath)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
# Reuse the R9-A3 guard. It rejects the wrong account before creating output.
$lines=@(& (Join-Path $PSScriptRoot 'r9a3\Invoke-Preflight.ps1') -ConfigPath $ConfigPath)
$evidence=@($lines | Where-Object { $_ -is [string] -and $_.StartsWith('Evidence folder: ') })
if($evidence.Count -ne 1){throw 'BLOCKED: identity guard did not return one evidence folder.'}
$run=$evidence[0].Substring('Evidence folder: '.Length)
$expected=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'YMMJustificationPreflight'
if(-not $run.StartsWith($expected+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'BLOCKED: unexpected evidence path.'}
$dll=Join-Path $PSScriptRoot 'probe\AccessProbe.dll'
$output=@(& dotnet $dll $ConfigPath)
if($LASTEXITCODE -ne 0){throw 'BLOCKED: DACL probe failed.'}
$json=$output -join "`n"; $data=$json | ConvertFrom-Json
if($data.schemaVersion -ne 1){throw 'BLOCKED: unexpected probe schema.'}
$json | Set-Content -LiteralPath (Join-Path $run 'dacl-access.json') -Encoding utf8
$lines | Write-Output
Write-Output 'DACL-only observations saved; effective access and R9-B remain UNVERIFIED / NOT_READY.'
