# Use downloaded, hash-pinned assemblies. Only builds a separate harness in ignored storage.
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
$work=(New-Item -ItemType Directory -Path ".ci/probe-$(New-Guid)").FullName
$inputSource=Get-Content TextEffectTests/Program.cs -Raw
$head=$inputSource.Substring(0,$inputSource.IndexOf(' float Measure('))
$tail=$inputSource.Substring($inputSource.IndexOf('sealed class TestDevices('))
$test=Get-Content "$PSScriptRoot/host-probes.cs.txt" -Raw
$test+=Get-Content "$PSScriptRoot/outline-control.cs.txt" -Raw
$test+=Get-Content "$PSScriptRoot/order-control.cs.txt" -Raw
$project=Get-Content TextEffectTests/TextEffectTests.csproj -Raw
$project=$project -replace '<ProjectReference [^>]+/>','<Reference Include="YMMTextJustification"><HintPath>YMMTextJustification.dll</HintPath></Reference>'
foreach ($tag in 'v020','v030','rollback') {
  $folder=(New-Item -ItemType Directory -Path "$work/$tag").FullName
  $archive=if($tag -eq 'v030'){'.ci/download/YMMTextJustification.ymme'}else{'.ci/v020/YMMTextJustification.ymme'}
  $expected=if($tag -eq 'v030'){'7f47cfc02b26dcd26e385c67ffc050088e4208afb77b8661e2b99bd88d0d59de'}else{'af4517eb4ab3bcb830e05fba774abde4d3d0102cab63445f7e130158cdfe1206'}
  if ((Get-FileHash $archive).Hash -ne $expected) { throw 'Unexpected package' }
  Expand-Archive $archive "$folder/asset"
  Copy-Item "$folder/asset/YMMTextJustification/*.dll",TextEffectTests/DecoratedTextRenderer.cs,TextEffectTests/GlyphProbe.cs $folder
  $project | Set-Content "$folder/Probe.csproj"
  ($head + $test + "`n }`n}`n" + $tail) | Set-Content "$folder/Program.cs"
  dotnet build "$folder/Probe.csproj" -c Release *> "$folder/build.log"
  $env:YMMTJ_PROBE_STAGE=$tag
  dotnet "$folder/bin/Release/net11.0-windows10.0.19041.0/Probe.dll" $work
}
