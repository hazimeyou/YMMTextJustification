# Run once from repository root after validate.ps1, with the pinned SDK, downloaded GitHub assets and archived v0.2.0 source.
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
$dest=(New-Item -ItemType Directory -Path ".ci/dist-$(New-Guid)").FullName
$tfm='net11.0-windows10.0.19041.0'
$versions=@(
    @('v030','.ci/download','.', '7f47cfc02b26dcd26e385c67ffc050088e4208afb77b8661e2b99bd88d0d59de'),
    @('v020','.ci/v020','.ci/v020/base','af4517eb4ab3bcb830e05fba774abde4d3d0102cab63445f7e130158cdfe1206')
)
foreach ($item in $versions) {
    $tag,$dir,$source,$sha=$item
    $asset="$dir/YMMTextJustification.ymme"
    if ((Get-FileHash $asset).Hash -ne $sha) { throw "Unexpected package $tag" }
    Expand-Archive -LiteralPath $asset -DestinationPath "$dest/$tag"
    $dll="$dest/$tag/YMMTextJustification/YMMTextJustification.dll"
    if ($tag -eq 'v030') {
        dotnet run --project tools/ReleaseInspection -c Release --no-build -- $dll release 0.3.0 c1ba0e70a3af7fa54c4c001a13bc97cd4bbdbf20
    }
    foreach ($test in 'TextEffectTests','StateTests') {
        if ($tag -eq 'v020') { dotnet build "$source/$test" -c Release *> "$dest/$tag/$test-build.log" }
        $target="$dest/$tag/$test"
        Copy-Item -Recurse "$source/$test/bin/Release/$tfm" $target
        Copy-Item -Force $dll $target
        if ((Get-FileHash "$target/YMMTextJustification.dll").Hash -ne (Get-FileHash $dll).Hash) { throw 'DLL staging' }
        dotnet "$target/$test.dll" "$dest/$tag/render" *> "$dest/$tag/$test.log"
        "$tag $test $(Get-Content "$dest/$tag/$test.log" -Tail 1)"
    }
}
foreach ($png in (Get-ChildItem "$dest/v030/render/*.png")) {
    $current=(Get-FileHash $png).Hash
    $baseline=(Get-FileHash ".ci/results/text-effect-renders/$($png.Name)").Hash
    $old="$dest/v020/render/$($png.Name)"
    $previous=if(Test-Path $old){(Get-FileHash $old).Hash}else{'N/A'}
    "$($png.Name) $current localEqual=$($current -eq $baseline) v020Equal=$(if ($previous -eq 'N/A') {'N/A'} else {$current -eq $previous})"
}
Write-Verbose $dest
