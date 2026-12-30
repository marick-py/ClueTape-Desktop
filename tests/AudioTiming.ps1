[CmdletBinding()]
param([string]$FFmpeg = 'ffmpeg.exe')
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
# File processing only. Never opens an audio input, plays a sound or captures a screen.
$encoder = (Get-Command $FFmpeg -CommandType Application | Select-Object -First 1).Source
$probe = Join-Path (Split-Path -Parent $encoder) 'ffprobe.exe'
if (!(Test-Path -LiteralPath $probe)) { throw 'Place ffprobe alongside FFmpeg.' }
function Test-PulseTiming([string]$File, [int]$FirstMs, [switch]$Silent) {
    $culture = [Globalization.CultureInfo]::InvariantCulture
    $audio = & $probe -v error -select_streams a -show_entries stream=codec_type -of csv=p=0 $File
    if ($LASTEXITCODE -or [bool]$audio -eq $Silent.IsPresent) { throw 'Unexpected audio track count.' }
    $filter = 'crop=32:32:20:20,signalstats,metadata=print:key=lavfi.signalstats.YAVG:file=-'
    $data = & $encoder -nostdin -v error -threads 1 -filter_threads 1 -i $File -an -vf $filter -fps_mode passthrough -f null -
    if ($LASTEXITCODE) { throw 'Could not decode flash frames.' }
    $flashes = @()
    $white = $false
    foreach ($line in $data) {
        if ($line -match 'pts_time:(\S+)') { $pts = [math]::Round(1000 * [double]::Parse($Matches[1],$culture)) }
        if ($line -match '^lavfi.signalstats.YAVG=(\S+)') {
            $bright = [double]::Parse($Matches[1],$culture) -gt 140
            if ($bright -and !$white) { $flashes += $pts }
            $white = $bright
        }
    }
    if ($flashes.Count -ne 2) { throw "Expected two flashes, got $($flashes.Count)." }
    if (!$Silent) {
        $filter = 'silencedetect=n=-35dB:d=0.15,ametadata=mode=print:key=lavfi.silence_end:file=-'
        $data = & $encoder -nostdin -v error -threads 1 -filter_threads 1 -i $File -vn -af $filter -f null -
        if ($LASTEXITCODE) { throw 'Could not decode the audio.' }
        $pulses = @($data | ForEach-Object {
            if ($_ -match '^lavfi.silence_end=(\S+)') { [math]::Round(1000 * [double]::Parse($Matches[1],$culture)) }
        })
        if ($pulses.Count -ne 2) { throw "Expected two audio pulses, got $($pulses.Count)." }
    }
    foreach ($i in 0,1) {
        $expected = $FirstMs + 4000 * $i
        $label = "$(Split-Path $File -Leaf) · expected $expected ms · flash $($flashes[$i]) ms"
        if ([math]::Abs($flashes[$i] - $expected) -gt 100) { throw "Unexpected video timing. $label" }
        if (!$Silent) {
            $delta = $pulses[$i] - $flashes[$i]
            $label += " · pulse $($pulses[$i]) ms · A/V $delta ms"
            if ([math]::Abs($delta) -gt 100 -or [math]::Abs($pulses[$i] - $expected) -gt 100) { throw "Unexpected audio timing. $label" }
        }
        Write-Output $label
    }
}
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $dir = New-Item -ItemType Directory -Path ('artifacts/pulses-' + [guid]::NewGuid().ToString('N'))
    $file = Join-Path $dir.FullName 'pulses.mp4'
    $flash = "color=black:s=640x360:r=30:d=8,drawbox=w=iw:h=ih:c=white:t=fill:enable='between(t,2,2.2)+between(t,6,6.2)'"
    $pulse = "aevalsrc='0.25*sin(2*PI*997*t)*(between(t,2,2.2)+between(t,6,6.2))':s=48000:d=8"
    & $encoder -nostdin -v error -filter_threads 1 -f lavfi -i $flash -f lavfi -i $pulse -threads 1 -c:v libx264 -preset ultrafast -pix_fmt yuv420p -c:a aac -ac 2 $file
    if ($LASTEXITCODE) { throw 'Could not create the synthetic input.' }
    Test-PulseTiming $file 2000
    # Cut through the final mdat after both flash and audio references.
    $fragments = Join-Path $dir.FullName 'fragments.mp4'
    & $encoder -nostdin -v error -i $file -map 0 -c copy -movflags empty_moov+frag_keyframe -frag_duration 1000000 $fragments
    if ($LASTEXITCODE) { throw 'Could not fragment the synthetic clip.' }
    $bytes = [IO.File]::ReadAllBytes($fragments)
    $offset = 0
    $last = 0
    while ($offset+8 -le $bytes.Length) {
        $size = [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($bytes,$offset))
        if ($size -lt 8) { throw 'Unexpected box size.' }
        if ([Text.Encoding]::ASCII.GetString($bytes,$offset+4,4) -eq 'mdat') { $last = $offset+8 }
        $offset += $size
    }
    if ($last -eq 0) { throw 'No data box in fixture.' }
    [IO.File]::WriteAllBytes($fragments,[byte[]]$bytes[0..$last])
    $result = dotnet run --project tests/ClueTape.WindowsTests -c Release --no-build -- --recover $fragments 7000
    if ($LASTEXITCODE) { throw "Recovery failed. $result" }
    $recovered = ($result | Where-Object { $_ -like 'Recovered file *' }) -replace '^Recovered file . ',''
    Test-PulseTiming $recovered 2000
    Write-Output 'PASS · Recovered synthetic audio and video sync'
    dotnet run --project tests/ClueTape.WindowsTests -c Release --no-build -- --pulses $file
    if ($LASTEXITCODE) { throw 'Native clip export failed.' }
    Test-PulseTiming (Join-Path $dir.FullName 'sound.mp4') 770
    Test-PulseTiming (Join-Path $dir.FullName 'mute.mp4') 770 -Silent
    Write-Output 'PASS · Synthetic A/V timing and audio exclusion'
    $bar = Join-Path $dir.FullName 'frame-clock.mp4'
    $pattern = "nullsrc=s=640x90:r=30:d=5,geq=lum='if(between(X,4*N,4*N+15),235,16)':cb=128:cr=128"
    & $encoder -nostdin -v error -filter_threads 1 -n -f lavfi -i $pattern -f lavfi -i 'anullsrc=r=48000:cl=stereo:d=5' -threads 1 -c:v libx264 -preset veryfast -crf 10 -g 30 -bf 3 -pix_fmt yuv420p -c:a aac $bar
    if ($LASTEXITCODE) { throw 'Could not create the video timing sample.' }
    dotnet run --project tests/ClueTape.WindowsTests -c Release --no-build -- --seek $bar $encoder
    if ($LASTEXITCODE) { throw 'Native seek check failed.' }
    $hashes = foreach ($clip in $bar,(Join-Path $dir.FullName 'adjusted.mp4')) {
        $hash = & $encoder -nostdin -threads 1 -v error -i $clip -map 0 -c copy -f streamhash -hash sha256 -
        if ($LASTEXITCODE -or $hash.Count -ne 2) { throw 'Could not compare stream hashes.' }
        $hash -join '|'
    }
    if ($hashes[0] -cne $hashes[1]) { throw 'A stream changed during the timing adjustment.' }
    Write-Output 'PASS · Reordered MP4 timing and original stream hashes'
}
finally { Pop-Location }
