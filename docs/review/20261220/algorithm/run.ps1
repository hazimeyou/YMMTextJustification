param(
    [ValidateSet("both", "source", "shipped")] [string]$Which = "both",
    [string]$Package = ".ci/download/YMMTextJustification.ymme"
)
# Run at repo root with the pinned SDK selected and YMM4_DIR set to the isolated SDK directory.
$ErrorActionPreference = 'Stop'
if ((& dotnet --version) -ne "11.0.100") { throw "Select .NET SDK 11.0.100 first" }
if (!(Test-Path "$env:YMM4_DIR/Vortice.Direct2D1.dll")) { throw "Set YMM4_DIR" }
$stage = New-Item -Type Directory -Path ".ci/A/$([Guid]::NewGuid().ToString('N'))"
Write-Host "Staging .ci/A/$($stage.Name)"
foreach ($suite in "source","shipped") {
    if ($Which -notin "both",$suite) { continue }
    $work = New-Item -Type Directory -Path (Join-Path $stage $suite)
    $project = Join-Path $work "Probe.csproj"
    $csproj = Get-Content -Raw -LiteralPath "TextEffectTests/TextEffectTests.csproj"
    if ($suite -eq "source") {
        Copy-Item -Path "YMMTextJustification/Layout/*.cs","YMMTextJustification/SpacingPolicy.cs","YMMTextJustification/GlyphSpacing.cs" -Destination $work
        $replacement = ""
    } else {
        if ((Get-FileHash -LiteralPath $Package).Hash -ne "7f47cfc02b26dcd26e385c67ffc050088e4208afb77b8661e2b99bd88d0d59de") {
            throw "Expected original v0.3.0 release asset"
        }
        $zip = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Package).Path)
        try {
            $entry = $zip.GetEntry('YMMTextJustification/YMMTextJustification.dll')
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $work 'YMMTextJustification.dll'))
        } finally { $zip.Dispose() }
        $replacement = '<Reference Include="YMMTextJustification"><HintPath>YMMTextJustification.dll</HintPath></Reference>'
        Copy-Item -Path "TextEffectTests/GlyphProbe.cs" -Destination $work
    }
    $csproj -replace '<ProjectReference [^>]+/>',$replacement | Set-Content -Encoding utf8 -Path $project
    Copy-Item -LiteralPath "$PSScriptRoot/$suite.cs" -Destination $work
    & dotnet run --project $project -c Release -- $work.FullName
    if ($LASTEXITCODE -ne 0) { throw "Failed $suite" }
}
