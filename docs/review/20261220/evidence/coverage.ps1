# From an isolated v0.3.0 checkout after solution Release build with PDBs.
param([string]$CoverageTool="$env:ProgramFiles/Microsoft Visual Studio/18/Community/Common7/IDE/Extensions/Microsoft/CodeCoverage.Console/Microsoft.CodeCoverage.Console.exe")
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
$env:DOTNET_COVERAGE_TELEMETRY_OPTOUT='1'
New-Item -ItemType Directory -Path .ci/coverage | Out-Null
'<Configuration><CodeCoverage><ModulePaths><Include><ModulePath>.*[\\/](YMMTextJustification|LayoutTests)\.dll$</ModulePath></Include></ModulePaths><EnableStaticManagedInstrumentation>False</EnableStaticManagedInstrumentation><EnableStaticNativeInstrumentation>False</EnableStaticNativeInstrumentation><EnableDynamicNativeInstrumentation>False</EnableDynamicNativeInstrumentation></CodeCoverage></Configuration>' | Set-Content .ci/coverage/config.xml
foreach($test in 'StateTests','TextEffectTests','LayoutTests') {
    $dll=Get-ChildItem "$test/bin/Release/*/$test.dll" | Select-Object -First 1
    & $CoverageTool collect -s .ci/coverage/config.xml -o ".ci/coverage/$test.xml" -f cobertura dotnet $dll.FullName *> ".ci/coverage/$test.log"
    Get-Content ".ci/coverage/$test.log" | Select-String '^TOTAL'
}
python "$PSScriptRoot/coverage.py"
