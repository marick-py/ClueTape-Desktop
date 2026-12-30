[CmdletBinding()]
param([string]$Serial, [switch]$DeviceVideo)
$ErrorActionPreference = 'Stop'
$tool = (Get-Command scrcpy.exe -ErrorAction Stop).Source
$parameters = @('--window-title=ClueTape Android', '--show-touches', '--no-audio')
if ($Serial) { $parameters += "--serial=$Serial" }
if ($DeviceVideo) {
    $videos = [Environment]::GetFolderPath('MyVideos')
    $out = Join-Path $videos 'ClueTape'
    foreach ($name in 'ReviewKit','OrmaLoop') {
        $old = Join-Path $videos $name
        if (Test-Path -LiteralPath $old -PathType Container) { $out = $old; break }
    }
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    $path = Join-Path $out ('Device-' + [guid]::NewGuid().ToString('N') + '.mp4')
    $parameters += "--record=$path"
    Write-Output "Additional device video: $path"
}
& $tool @parameters
exit $LASTEXITCODE
