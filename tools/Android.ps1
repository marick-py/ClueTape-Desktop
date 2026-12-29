[CmdletBinding()]
param([string]$Serial, [switch]$DeviceVideo)
$ErrorActionPreference = 'Stop'
$tool = (Get-Command scrcpy.exe -ErrorAction Stop).Source
$parameters = @('--window-title=ReviewKit Android', '--show-touches', '--no-audio')
if ($Serial) { $parameters += "--serial=$Serial" }
if ($DeviceVideo) {
    $out = Join-Path ([Environment]::GetFolderPath('MyVideos')) 'ReviewKit'
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    $path = Join-Path $out ('Device-' + [guid]::NewGuid().ToString('N') + '.mp4')
    $parameters += "--record=$path"
    Write-Output "Video aggiuntivo del telefono: $path"
}
& $tool @parameters
exit $LASTEXITCODE
