function Assert-SdkCache([string]$Archive, [string]$Directory) {
    $root = [IO.Path]::GetFullPath($Directory)
    if (!(Test-Path -LiteralPath $root -PathType Container)) { throw 'SDK extraction is missing.' }
    $items = @(Get-Item -LiteralPath $root) + @(Get-ChildItem -LiteralPath $root -Recurse -Force)
    if ($items | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }) {
        throw 'SDK extraction contains a reparse point.'
    }
    $expected = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    $zip = [IO.Compression.ZipFile]::OpenRead($Archive)
    try {
        foreach ($entry in $zip.Entries) {
            $name = $entry.FullName
            if ($name.Contains('\') -or $name.Contains(':') -or $name.StartsWith('/') -or
                $name.Split('/') -contains '..') { throw 'Unsafe SDK archive entry.' }
            if ($name.EndsWith('/')) { continue }
            if (!$expected.Add($name)) { throw 'Duplicate SDK archive entry.' }
            $path = Join-Path $root $name
            if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "SDK cache file missing: $name" }
            $stream = $entry.Open()
            try { $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
            finally { $stream.Dispose() }
            if ((Get-Item -LiteralPath $path).Length -ne $entry.Length -or
                (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $hash) {
                throw "SDK cache content mismatch: $name"
            }
        }
        foreach ($file in $items | Where-Object { !$_.PSIsContainer }) {
            $name = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\', '/')
            if (!$expected.Contains($name)) { throw "Unexpected SDK cache file: $name" }
        }
    }
    finally { $zip.Dispose() }
}
