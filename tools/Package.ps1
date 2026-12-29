#requires -Version 7.3
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $version = ([xml](Get-Content Directory.Build.props -Raw)).Project.PropertyGroup.Version
    if ($version -cnotmatch '^\d+\.\d+\.\d+(-rc\.[1-9]\d*)?$') { throw 'Invalid version.' }
    if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -cne "v$version") {
        throw 'Tag must match Directory.Build.props.'
    }
    $portable = Join-Path $root 'artifacts/win-x64'
    $output = Join-Path $root 'artifacts/release'
    if (Test-Path $output) { throw 'The artifacts/release folder already exists. Use a clean checkout.' }
    foreach ($path in 'OrmaLoop.exe','OrmaLoop.dll','ScreenRecorderLib.dll','licenses/README.md') {
        if (!(Test-Path -LiteralPath (Join-Path $portable $path) -PathType Leaf)) { throw "Missing file: $path" }
    }
    if ((Get-Item "$portable/OrmaLoop.dll").VersionInfo.ProductVersion.Split('+')[0] -cne $version) {
        throw 'Build does not match the requested version.'
    }
    $staging = Join-Path $root ('artifacts/stage-' + [guid]::NewGuid().ToString('N'))
    $app = Join-Path $staging 'OrmaLoop-Desktop'
    [void][IO.Directory]::CreateDirectory($app)
    $files = git -c core.quotepath=false ls-files -- '*.md' '*.slnx' '*.cmd' '*.props' 'START-HERE.txt' 'LICENSE*' '.editorconfig' '.gitattributes' '.gitignore' 'src' 'tests' 'tools' 'integrations' 'licenses' 'docs' 'samples/test-pattern.mp4' 'samples/test-pattern.srt' ':!.github'
    if ($LASTEXITCODE -ne 0 -or $files -notcontains 'Launch.cmd' -or $files -notcontains 'samples/test-pattern.mp4') {
        throw 'Packaging requires a complete Git checkout.'
    }
    foreach ($file in $files) {
        if ($file -match '(^|/)(bin|obj|\.env[^/]*|session\.json)($|/)|\.(pdb|log|jsonl|pfx|key|pem|zip|user)$') {
            throw "Unexpected file: $file"
        }
        $dest = Join-Path $app $file
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $dest))
        Copy-Item -LiteralPath $file -Destination $dest -Force
    }
    $binaryFiles = Get-ChildItem -LiteralPath $portable -Recurse -File -Force
    foreach ($item in $binaryFiles) {
        if ($item.Extension -in '.pdb','.xml') { continue }
        $dest = Join-Path $app ('portable/' + [IO.Path]::GetRelativePath($portable, $item.FullName))
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $dest))
        if ($item.Extension -notin '.dll','.json','.exe','.txt','.md') { throw "Unexpected file: $($item.Name)" }
        Copy-Item -LiteralPath $item.FullName -Destination $dest
    }
    $manifest = Get-ChildItem -LiteralPath $app -File -Recurse -Force | Sort-Object FullName | ForEach-Object {
        $name = [IO.Path]::GetRelativePath($app, $_.FullName).Replace('\','/')
        "$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $name"
    }
    $manifest | Set-Content -LiteralPath "$app/SHA256SUMS.txt" -Encoding utf8NoBOM
    [void][IO.Directory]::CreateDirectory($output)
    $name = "OrmaLoop-Desktop-$version-win-x64.zip"
    $zip = Join-Path $output $name
    [IO.Compression.ZipFile]::CreateFromDirectory($staging, $zip)
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        $prefix = 'OrmaLoop-Desktop/'
        if ($archive.Entries.Count -ne ($manifest.Count + 1)) { throw 'Incorrect file count.' }
        foreach ($line in $manifest) {
            $entry = $archive.GetEntry($prefix + $line.Substring(66))
            if (!$entry) { throw "Missing file: $($line.Substring(66))" }
            $stream = $entry.Open()
            try { $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
            finally { $stream.Dispose() }
            if ($hash -ne $line.Substring(0,64)) { throw "Content mismatch: $($entry.FullName)" }
        }
    } finally { $archive.Dispose() }
    "$((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant())  $name`n" |
        Set-Content -LiteralPath "$zip.sha256" -Encoding ascii -NoNewline
    Write-Output "Verified $($manifest.Count) files in $name"
} finally { Pop-Location }
