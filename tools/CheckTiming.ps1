[CmdletBinding()]
param([Parameter(Mandatory)][string]$Folder, [switch]$Still)
$ErrorActionPreference = 'Stop'
# Only use synthetic ClueTape.WindowsTests folders.
$dirs = @(Get-ChildItem -LiteralPath $Folder -Directory -Filter 'RK-*')
if (!$dirs.Count) { throw 'No synthetic recording.' }
foreach ($dir in $dirs) {
    $data = Get-Content -LiteralPath (Join-Path $dir.FullName 'session.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $video = Join-Path $dir.FullName 'recording.mp4'
    if ($Still) {
        if ($data.pendingVideo -or $data.markers.Count -ne 2 -or $data.markers[0].note -cne 'First' -or
            $data.markers[1].note -cne 'Last' -or !(Test-Path -LiteralPath (Join-Path $Folder 'still.png'))) {
            throw 'Use a completed synthetic recording from a --file test.'
        }
        $report = & ffprobe -v error -threads 1 -count_frames -show_entries stream=codec_type,codec_name,nb_frames,nb_read_frames -of json $video
        if ($LASTEXITCODE) { throw 'Frame count failed.' }
        $streams = ($report | ConvertFrom-Json).streams
        if ($streams.Count -ne 1 -or $streams[0].codec_name -cne 'h264') { throw 'Expected a single H.264 video stream.' }
        $expected = [math]::Round($data.durationMs * $data.targetFps / 1000)
        $decoded = [long]$streams[0].nb_read_frames
        Write-Output "$($dir.Name) · $decoded decoded · $expected expected · $($data.framesObserved) callbacks"
        if ($expected -le 0 -or ($null -ne $streams[0].nb_frames -and $decoded -ne [long]$streams[0].nb_frames) -or
            [math]::Abs($decoded - $expected) -gt [math]::Max(2, 0.01 * $expected)) {
            throw 'Decoded frames differ from the declared or requested count.'
        }
        continue
    }
    if ($data.markers.Count -ne 2 -or $data.markers[0].note -ne 'Color change' -or
        $data.markers[1].note -ne 'Color change') { throw 'Use a synthetic recording from the sync test.' }
    $filter = 'crop=80:80:100:100,signalstats,metadata=print:key=lavfi.signalstats.YAVG:file=-'
    $values = & ffmpeg -nostdin -v error -i $video -an -vf $filter -fps_mode passthrough -f null -
    if ($LASTEXITCODE -ne 0) { throw 'Decoding failed.' }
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
    if ($changes.Count -ne 2) { throw "Expected two color changes, found $($changes.Count)." }
    $start = $changes[0] - $data.markers[0].atMs
    $end = $changes[1] - $data.markers[1].atMs
    Write-Output "$($dir.Name) · $frames frames · initial offset $start ms · final offset $end ms"
    if ([math]::Abs($start) -gt 150 -or [math]::Abs($end) -gt 150) { throw 'Offset exceeds 150 ms.' }
}
