#requires -Version 7.3
$ErrorActionPreference = 'Stop'
$tool = Join-Path $PSScriptRoot '..\tools\Traccia-Terminale.ps1'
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
    $log[-1] -ne '{"dropped":6}' -or ($log -match 'PRIVATE')) { throw 'Output, limite o riservatezza' }
$failed = $false
try { 'test' | & $tool -Path $path } catch { $failed = $true }
if (!$failed -or [IO.File]::ReadAllLines($path).Count -ne 20002) { throw 'Un log esistente deve rimanere intatto' }
$early = Join-Path $root ("stop-" + [guid]::NewGuid().ToString('N') + ".jsonl")
1..1500 | & $tool -Path $early | Select-Object -First 500 | Out-Null
if ([IO.File]::ReadAllLines($early).Count -ne 501) { throw 'Chiusura anticipata' }
"PASS · 20.006 righe in $($timer.ElapsedMilliseconds) ms, 6 oltre soglia, chiusura anticipata e nessun testo"
