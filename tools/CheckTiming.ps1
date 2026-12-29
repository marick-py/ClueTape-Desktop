[CmdletBinding()]
param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference = 'Stop'
# Solo cartelle prodotte da ReviewKit.WindowsTests con i due cambi di colore.
$dirs = @(Get-ChildItem -LiteralPath $Folder -Directory -Filter 'RK-*')
if (!$dirs.Count) { throw 'Nessuna registrazione sintetica.' }
foreach ($dir in $dirs) {
    $data = Get-Content -LiteralPath (Join-Path $dir.FullName 'session.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($data.markers.Count -ne 2 -or $data.markers[0].note -ne 'Cambio colore' -or
        $data.markers[1].note -ne 'Cambio colore') { throw 'Usa una cattura sintetica del test di sincronizzazione.' }
    $video = Join-Path $dir.FullName 'recording.mp4'
    $filter = 'crop=80:80:100:100,signalstats,metadata=print:key=lavfi.signalstats.YAVG:file=-'
    $values = & ffmpeg -nostdin -v error -i $video -an -vf $filter -fps_mode passthrough -f null -
    if ($LASTEXITCODE -ne 0) { throw 'Decodifica fallita.' }
    $changes = @()
    $previous = $null
    $frames = 0
    foreach ($line in $values) {
        if ($line -match 'pts_time:(\S+)') { $pts = [math]::Round(1000 * [double]$Matches[1]) }
        if ($line -match '^lavfi.signalstats.YAVG=(\S+)') {
            $frames++
            $white = [double]$Matches[1] -gt 140
            if ($null -ne $previous -and $white -ne $previous) { $changes += $pts }
            $previous = $white
        }
    }
    if ($changes.Count -ne 2) { throw "Attesi due cambi di colore, trovati $($changes.Count)." }
    $start = $changes[0] - $data.markers[0].atMs
    $end = $changes[1] - $data.markers[1].atMs
    Write-Output "$($dir.Name) · $frames fotogrammi · scarto iniziale $start ms · finale $end ms"
    if ([math]::Abs($start) -gt 150 -or [math]::Abs($end) -gt 150) { throw 'Scarto oltre 150 ms.' }
}
