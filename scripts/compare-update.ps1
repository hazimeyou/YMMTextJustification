# Compare two trusted local DLLs with one Release test runner. YMM4 itself is not started.
param(
    [Parameter(Mandatory)][string]$BeforeDll,
    [Parameter(Mandatory)][string]$AfterDll,
    [Parameter(Mandatory)][string]$RunnerDirectory,
    [Parameter(Mandatory)][string]$ResultsDirectory,
    [ValidateRange(1,10)][int]$Rounds = 3
)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath "$env:YMM4_DIR/YukkuriMovieMaker.Plugin.dll")) { throw 'Set YMM4_DIR first' }
if (Test-Path -LiteralPath $ResultsDirectory) { throw 'Choose a new results directory' }
$root = (New-Item -ItemType Directory -Path $ResultsDirectory).FullName
$hashes = [ordered]@{}
foreach ($side in 'before','after') {
    $dir = (New-Item -ItemType Directory -Path "$root/$side").FullName
    foreach ($name in 'TextEffectTests.dll','TextEffectTests.deps.json','TextEffectTests.runtimeconfig.json') {
        Copy-Item -LiteralPath (Join-Path $RunnerDirectory $name) -Destination $dir
    }
    $file = if ($side -eq 'before') { $BeforeDll } else { $AfterDll }
    Copy-Item -LiteralPath $file -Destination "$dir/YMMTextJustification.dll"
    $hashes[$side] = (Get-FileHash -LiteralPath "$dir/YMMTextJustification.dll").Hash
}
if ($hashes.before -eq $hashes.after) { throw 'The two DLLs are identical' }
$hashes.runner = (Get-FileHash -LiteralPath "$root/before/TextEffectTests.dll").Hash
$hashes.sdk = (Get-FileHash -LiteralPath "$env:YMM4_DIR/YukkuriMovieMaker.Plugin.dll").Hash
$hashes | ConvertTo-Json | Set-Content -LiteralPath "$root/inputs.json"

function Invoke-UpdateProfile([string]$Side, [string]$CaseName) {
    $output = & dotnet "$root/$Side/TextEffectTests.dll" "--profile=$CaseName"
    if ($LASTEXITCODE -ne 0) { throw "$Side / $CaseName failed ($LASTEXITCODE)" }
    $output | ConvertFrom-Csv
}
$cases = 'plain-1','round-1','shadow-1','described-1','fonts-1','seek-1','group-1',
    'plain-15','round-15','shadow-15','described-15','seek-15'
for ($round = 1; $round -le $Rounds; $round++) {
    $index = 0
    foreach ($name in $cases) {
        $order = if (($round + $index) % 2) { 'before','after' } else { 'after','before' }
        $reference = $null
        foreach ($side in $order) {
            $result = Invoke-UpdateProfile $side $name
            if ($result.case -ne $name -or !$result.checksums -or $result.n -ne '51') { throw "Invalid profile $side $name" }
            $result | Select-Object @{Name='round';Expression={$round}},@{Name='side';Expression={$side}},* |
                Export-Csv -LiteralPath "$root/measurements.csv" -Append -Encoding utf8
            if ($reference -and $result.checksums -ne $reference) { throw "Pixel mismatch $round $name" }
            $reference = $result.checksums
        }
        Write-Host "MATCH $round $name"
        $index++
    }
}
foreach ($side in 'before','after') {
    Invoke-UpdateProfile $side 'lifetime' | Export-Csv -LiteralPath "$root/$side-lifetime.csv" -Encoding utf8
}
# Keep the separate map/spacing diagnostics apart from isolated Update peak memory.
foreach ($side in 'before','after') {
    & dotnet "$root/$side/TextEffectTests.dll" --profile > "$root/$side-full.csv"
    if ($LASTEXITCODE -ne 0) { throw "$side full profile failed" }
}
if (Compare-Object (Import-Csv "$root/before-full.csv") (Import-Csv "$root/after-full.csv") -Property case,checksums) {
    throw 'Full run output mismatch'
}
Write-Host "Matched $Rounds rounds of $($cases.Count) cases"
