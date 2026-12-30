#requires -Version 7.3
# Example · node server.js 2>&1 | .\tools\Trace-Terminal.ps1
[CmdletBinding()]
param(
    [Parameter(ValueFromPipeline=$true)][AllowEmptyString()][AllowNull()][object]$Line,
    [string]$Path = (Join-Path (Get-Location) ("cluetape-terminal-" + (Get-Date -Format yyyyMMdd-HHmmss) + ".jsonl")),
    [ValidateSet('Errors','Warnings','All')][string]$Level = 'All',
    [ValidateRange(1,20000)][int]$Limit = 20000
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
    # Only the first 16 lines can be replaced. They are already flushed individually.
    # Record byte positions in this newly created file, never the original command output.
    $slots = [Collections.Generic.Queue[long]]::new()
    $missed = 0
    $filtered = 0
    Write-Host "Writing local trace to $file (time and severity only)"
    $count = 0
}
process {
    if ($null -ne $Line -and $count -eq $Limit -and $Level -eq 'All' -and !$slots.Count) { $missed++ }
    elseif ($null -ne $Line) {
        $time = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
        $kind = if ("$Line" -match '\b(error|errore|fatal|exception|failed|fail)\b') { 'terminalError' }
                elseif ("$Line" -match '\b(warn|warning|avviso)\b') { 'terminalWarning' }
                else { 'terminalLine' }
        if (($Level -eq 'Errors' -and $kind -ne 'terminalError') -or
            ($Level -eq 'Warnings' -and $kind -eq 'terminalLine')) { $filtered++ }
        elseif ($count -eq $Limit) {
            $missed++
            if ($kind -eq 'terminalError' -and $slots.Count) {
                $writer.Flush()
                $end = $writer.BaseStream.Position
                $writer.BaseStream.Position = $slots.Dequeue()
                $writer.WriteLine(('{"utcMs":' + $time + ',"kind":"terminalError"}').PadRight(52))
                $writer.Flush()
                $writer.BaseStream.Position = $end
            }
        }
        else {
            $row = '{"utcMs":' + $time + ',"kind":"' + $kind + '"}'
            if ($count -lt 16 -and $kind -ne 'terminalError') {
                $slots.Enqueue($writer.BaseStream.Position)
                $row = $row.PadRight(52)
            }
            $writer.WriteLine($row)
            if ($count -lt 16 -or $flush.ElapsedMilliseconds -gt 250) {
                $writer.Flush()
                $flush.Restart()
            }
            $count++
            if ($count -eq $Limit) { Write-Warning "Reached the $Limit event limit. Trace full." }
        }
    }
    $Line
}
clean {
    if ($null -ne $writer) {
        try {
            $writer.WriteLine('{"utcMs":0,"kind":"summary","level":"' + $Level + '","dropped":' + $missed + ',"filtered":' + $filtered + '}')
        } finally { $writer.Dispose() }
    }
}
