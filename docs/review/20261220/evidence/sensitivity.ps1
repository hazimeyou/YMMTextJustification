# Negative control using an actual older implementation. Sources are read-only.
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
$old='6857f298bfc18873cb1f7968cd843ce47cceb454'
$base=(New-Item -ItemType Directory -Path ".ci/old-code-$(New-Guid)").FullName
$runner=(New-Item -ItemType Directory -Path "$base/Runner").FullName
git archive --output="$base/old.zip" $old YMMTextJustification
Expand-Archive "$base/old.zip" "$base/old"
dotnet build "$base/old/YMMTextJustification" -c Release "-p:SourceRevisionId=$old" *> "$base/old.log"
'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net11.0-windows10.0.19041.0</TargetFramework><UseWPF>true</UseWPF><ImplicitUsings>enable</ImplicitUsings></PropertyGroup></Project>' | Set-Content "$runner/Runner.csproj"
Copy-Item "$PSScriptRoot/runner.cs.txt" "$runner/Program.cs"
dotnet build "$runner" -c Release *> "$base/runner.log"
$tfm='net11.0-windows10.0.19041.0'
foreach ($case in 'old','current') {
    $bin="$base/$case-tests"
    Copy-Item -Recurse "TextEffectTests/bin/Release/$tfm" $bin
    if($case -eq 'old'){ Copy-Item "$base/old/YMMTextJustification/bin/Release/$tfm/YMMTextJustification.dll" $bin -Force }
    $output=dotnet "$runner/bin/Release/$tfm/Runner.dll" $bin
    "$case product=$((Get-Item "$bin/YMMTextJustification.dll").VersionInfo.ProductVersion) priorPassed=$(($output -match '^PASS ').Count) last=$($output[-1])"
}
