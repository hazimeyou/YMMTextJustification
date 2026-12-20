$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
$d=(New-Item -ItemType Directory ".ci/history-$(New-Guid)").FullName
$proj=Get-Content TextEffectTests/TextEffectTests.csproj -Raw
$proj -replace '<ProjectReference [^>]+/>','' | Set-Content "$d/History.csproj"
Copy-Item "$PSScriptRoot/sdk-history.cs.txt" "$d/Program.cs"
dotnet build "$d/History.csproj" -c Release *> "$d/build.log"
$assets=Get-Content "$PSScriptRoot/releases.json" -Raw | ConvertFrom-Json
foreach ($tag in 'v010','v011','v020','v030'){
    $local=if($tag -eq 'v030'){'download'}else{$tag}
    $file=".ci/$local/YMMTextJustification.ymme"
    $hash='sha256:'+(Get-FileHash $file).Hash
    $entry=$assets | Where-Object {$_.tag_name.Replace('.','') -eq $tag}
    if ($hash -notin $entry.assets.digest) {throw 'Package mismatch'}
    Expand-Archive $file "$d/$tag"
    dotnet "$d/bin/Release/net11.0-windows10.0.19041.0/History.dll" $d $tag
}
