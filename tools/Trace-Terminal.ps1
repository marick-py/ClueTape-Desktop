#requires -Version 7.3
# Example: node server.js 2>&1 | .\tools\Trace-Terminal.ps1
[CmdletBinding()]
param(
    [Parameter(ValueFromPipeline=$true)][AllowEmptyString()][AllowNull()][object]$Line,
    [string]$Path = (Join-Path (Get-Location) ("reviewkit-terminal-" + (Get-Date -Format yyyyMMdd-HHmmss) + ".jsonl"))
)
begin {
    $writer = $null
    $ErrorActionPreference = 'Stop'
    $file = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path)
    if ([IO.Path]::GetExtension($file) -ne '.jsonl') { throw 'Use a new .jsonl file.' }
    $writer = [IO.StreamWriter]::new([IO.File]::Open($file, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read), [Text.UTF8Encoding]::new($false), 16384)
    $writer.WriteLine('{"format":"reviewkit-terminal/1"}')
    $writer.Flush()
    $flush = [Diagnostics.Stopwatch]::StartNew()
    $missed = 0
    Write-Host "Tracing locally to $file (timestamps and severity only)"
    $count = 0
}
process {
    if ($null -ne $Line -and $count -lt 20000) {
        $time = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
        $kind = if ("$Line" -match '\b(error|errore|fatal|exception|failed|fail)\b') { 'terminalError' }
                elseif ("$Line" -match '\b(warn|warning|avviso)\b') { 'terminalWarning' }
                else { 'terminalLine' }
        $writer.WriteLine('{"utcMs":' + $time + ',"kind":"' + $kind + '"}')
        if ($count -lt 10 -or $flush.ElapsedMilliseconds -gt 250) {
            $writer.Flush()
            $flush.Restart()
        }
        $count++
        if ($count -eq 20000) { Write-Warning 'Reached 20,000 events. Trace collection stopped.' }
    }
    elseif ($null -ne $Line) { $missed++ }
    $Line
}
clean {
    if ($null -ne $writer) {
        try {
            if ($missed -gt 0) { $writer.WriteLine('{"dropped":' + $missed + '}') }
        } finally { $writer.Dispose() }
    }
}
