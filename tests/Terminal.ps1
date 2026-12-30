#requires -Version 7.3
$ErrorActionPreference = 'Stop'
$tool = Join-Path $PSScriptRoot '..\tools\Trace-Terminal.ps1'
$root = Join-Path $PSScriptRoot '..\artifacts'
[void][IO.Directory]::CreateDirectory($root)
$path = Join-Path $root ("terminal-" + [guid]::NewGuid().ToString('N') + ".jsonl")
$timer = [Diagnostics.Stopwatch]::StartNew()
$lines = 1..20006 | ForEach-Object {
    if ($_ -eq 1) { 'warning PRIVATE' } elseif ($_ -eq 2) { 'error PRIVATE' } else { "PRIVATE $_" }
} | & $tool -Path $path
$timer.Stop()
$log = [IO.File]::ReadAllLines($path)
if ($lines.Count -ne 20006 -or $lines[-1] -ne 'PRIVATE 20006' -or $log.Count -ne 20002 -or
    $log[1] -notmatch 'terminalWarning' -or $log[2] -notmatch 'terminalError' -or
    ($log[-1] | ConvertFrom-Json).dropped -ne 6 -or ($log -match 'PRIVATE')) { throw 'Output, limit or privacy check failed' }
$failed = $false
try { 'test' | & $tool -Path $path } catch { $failed = $true }
if (!$failed -or [IO.File]::ReadAllLines($path).Count -ne 20002) { throw 'Existing log must stay intact' }
$early = Join-Path $root ("stop-" + [guid]::NewGuid().ToString('N') + ".jsonl")
1..1500 | & $tool -Path $early | Select-Object -First 500 | Out-Null
$flushed = [IO.File]::ReadAllLines($early)
if ($flushed.Count -ne 502 -or ($flushed[-1] | ConvertFrom-Json).kind -ne 'summary') { throw 'Early close' }
$small = Join-Path $root ("filtered-" + [guid]::NewGuid().ToString('N') + ".jsonl")
$all = @('PRIVATE', 'warning PRIVATE','exception PRIVATE','PRIVATE','fatal PRIVATE') | & $tool -Path $small -Limit 1 -Level Errors
$selected = [IO.File]::ReadAllLines($small)
$stats = $selected[-1] | ConvertFrom-Json
if ($all.Count -ne 5 -or $selected.Count -ne 3 -or $selected[1] -notmatch 'terminalError' -or
    $stats.filtered -ne 3 -or $stats.dropped -ne 1 -or $selected -match 'PRIVATE') { throw 'Filter and counters' }
$late = Join-Path $root ("late-" + [guid]::NewGuid().ToString('N') + ".jsonl")
$forwarded = @('PRIVATE', 'warning PRIVATE','error PRIVATE', 'fatal PRIVATE', 'failed PRIVATE') | & $tool -Path $late -Limit 2
$records = [IO.File]::ReadAllLines($late)
if ($records.Count -ne 4 -or $forwarded[-1] -ne 'failed PRIVATE' -or ($records -match 'PRIVATE') -or
    ($records[1] | ConvertFrom-Json).kind -ne 'terminalError' -or ($records[2] | ConvertFrom-Json).kind -ne 'terminalError' -or
    ($records[3] | ConvertFrom-Json).dropped -ne 3) { throw 'Late error priority failed' }
"PASS · Late terminal errors replace lower-priority entries within the limit"
"PASS · Errors level and custom limit preserve the pipeline"
"PASS · 20,006 lines in $($timer.ElapsedMilliseconds) ms, 6 dropped, early close and no raw text"
