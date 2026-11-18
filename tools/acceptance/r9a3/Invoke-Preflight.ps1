param([Parameter(Mandatory=$true)][string]$ConfigPath)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# All checks below use the actual current token; no override or impersonation is available.
$config = Get-Content -LiteralPath $ConfigPath -Raw | ConvertFrom-Json
if ($config.schemaVersion -ne 1 -or [string]::IsNullOrWhiteSpace($config.expectedSid) -or [string]::IsNullOrWhiteSpace($config.expectedProfile)) { throw 'BLOCKED: configuration incomplete.' }
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
$groups = @($identity.Groups | ForEach-Object Value)
if ($identity.User.Value -ne $config.expectedSid -or $identity.Name -notmatch '(?i)\\YMMPrintTest$') { throw 'BLOCKED: wrong Windows identity or SID.' }
if ($principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator) -or $groups -contains 'S-1-5-32-544') { throw 'BLOCKED: administrator token or membership.' }
$groupReport = & whoami.exe /groups /fo csv 2>$null
if ($LASTEXITCODE -ne 0 -or (($groupReport -join "`n") -notmatch 'S-1-16-8192') -or (($groupReport -join "`n") -match 'S-1-16-(12288|16384|20480)')) { throw 'BLOCKED: medium integrity not verified.' }
$profile = [IO.Path]::GetFullPath([Environment]::GetFolderPath('UserProfile')).TrimEnd('\')
$expectedProfile = [IO.Path]::GetFullPath([string]$config.expectedProfile).TrimEnd('\')
$local = [IO.Path]::GetFullPath([Environment]::GetFolderPath('LocalApplicationData')).TrimEnd('\')
if ($profile -ne $expectedProfile -or $env:USERPROFILE.TrimEnd('\') -ne $profile -or $env:LOCALAPPDATA.TrimEnd('\') -ne $local -or -not $local.StartsWith($profile+'\',[StringComparison]::OrdinalIgnoreCase)) { throw 'BLOCKED: profile or local AppData mismatch.' }

# Refuse existing reparse points on the output ancestry; output is fixed beneath local AppData.
$base = Join-Path $local 'YMMJustificationPreflight'
$check = $base
while ($check) {
    if (Test-Path -LiteralPath $check) {
        $item = Get-Item -LiteralPath $check -Force
        if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw 'BLOCKED: output ancestry contains a reparse point.' }
    }
    $parent = Split-Path -Parent $check
    if (-not $parent -or $parent -eq $check) { break }; $check = $parent
}
$run = Join-Path $base ('run-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run -ErrorAction Stop | Out-Null
$stamp = [DateTime]::UtcNow.ToString('o')
function CheckRecord([string]$id,[string]$status,[string]$method,[string]$limitations) { [ordered]@{id=$id;status=$status;evidenceType='local-metadata';method=$method;timestampUtc=$stamp;limitations=$limitations} }
function WriteEvidence([string]$name,$checks) { @{schemaVersion=1;timestampUtc=$stamp;checks=@($checks)} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $run $name) -Encoding utf8 }
$identityChecks = @(CheckRecord 'identity' 'VERIFIED' 'current token SID, account name, group SIDs, medium integrity and profile match' 'authentication type is recorded without credentials; user context alone does not establish isolation')
$identityDoc = @{schemaVersion=1;timestampUtc=$stamp;authenticationType=$identity.AuthenticationType;targetSidMatched=$true;administratorGroupPresent=$false;integrity='Medium';checks=$identityChecks}
$identityDoc | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $run 'identity.json') -Encoding utf8
$profileChecks = foreach($pair in @(@('USERPROFILE',$profile),@('APPDATA',$env:APPDATA),@('LOCALAPPDATA',$local),@('DOCUMENTS',[Environment]::GetFolderPath('MyDocuments')),@('TEMP',$env:TEMP))) {
    $status='UNVERIFIED'; try { if ([string]::IsNullOrWhiteSpace($pair[1])) {$status='BLOCKED'} elseif (Test-Path -LiteralPath $pair[1] -PathType Container) {$status='PARTIAL'} } catch {$status='BLOCKED'}
    CheckRecord $pair[0] $status 'directory existence only; path redacted' 'does not prove separation, permissions, or YMM4 usage'
}
WriteEvidence 'profile.json' $profileChecks
$required = @('A01','A02','A03','A04','A05','A06','A07','A08','A09','A10','A11','A12')
$accessChecks = foreach($key in $required) {
    $entry = @($config.targets | Where-Object { $_.id -eq $key })
    if ($entry.Count -ne 1 -or [string]::IsNullOrWhiteSpace([string]$entry[0].path)) { CheckRecord $key 'UNVERIFIED' 'no target configured' 'no conclusion about existence or access'; continue }
    try {
        $item = Get-Item -LiteralPath ([string]$entry[0].path) -Force -ErrorAction Stop
        $enumeration='NOT_APPLICABLE'
        if ($item.PSIsContainer) { try { $null = Get-ChildItem -LiteralPath $item.FullName -Force -ErrorAction Stop | Select-Object -First 1; $enumeration='allowed' } catch { $enumeration='denied-or-error' } }
        CheckRecord $key 'PARTIAL' ('metadata accessible; enumeration='+$enumeration) 'no file contents or names recorded; ACL, read/write/modify/delete effective access remain unverified'
    } catch [System.Management.Automation.ItemNotFoundException] { CheckRecord $key 'UNVERIFIED' 'path not found or inaccessible' 'does not prove absence or deny' }
      catch { CheckRecord $key 'BLOCKED' 'metadata access denied or error' 'does not distinguish access denial, invalid path, or other error' }
}
WriteEvidence 'access.json' $accessChecks
$shared = foreach($name in @('ProgramData','HKLM','SharedTemp','Services','NamedPipes','Mutexes','GlobalObjects','SharedCaches','CommonApps','MachineConfig')) { CheckRecord $name 'UNVERIFIED' 'not probed' 'YMM4 use, effective access and rollback not established' }
WriteEvidence 'shared-resources.json' $shared
$preflight = foreach($i in 1..15) { CheckRecord ('B{0:D2}' -f $i) 'UNVERIFIED' 'safety gate' 'Stage 2 cannot certify host isolation or rollback' }
WriteEvidence 'preflight.json' $preflight
@('# R9-A3 evidence','', 'Identity guard passed. R9-B: NOT_READY.', 'Read/write/modify/delete effective access, shared resource usage, evidence transfer and rollback remain unverified.', 'Outputs contain redacted metadata only; review before sharing.') | Set-Content -LiteralPath (Join-Path $run 'summary.md') -Encoding utf8
Write-Output 'Completed read-only metadata checks. R9-B remains NOT_READY.'
Write-Output ("Evidence folder: " + $run)
