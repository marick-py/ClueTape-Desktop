#requires -Version 7.3
# Esempio: node server.js 2>&1 | .\tools\Traccia-Terminale.ps1
[CmdletBinding()]
param(
    [Parameter(ValueFromPipeline=$true)][AllowEmptyString()][AllowNull()][object]$Line,
    [string]$Path = (Join-Path (Get-Location) ("reviewkit-terminal-" + (Get-Date -Format yyyyMMdd-HHmmss) + ".jsonl"))
)
begin {
    $writer = $null
    $ErrorActionPreference = 'Stop'
    $file = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path)
    if ([IO.Path]::GetExtension($file) -ne '.jsonl') { throw 'Usa un nuovo file .jsonl.' }
    $writer = [IO.StreamWriter]::new([IO.File]::Open($file, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read), [Text.UTF8Encoding]::new($false), 16384)
    $writer.WriteLine('{"format":"reviewkit-terminal/1"}')
    $writer.Flush()
    $flush = [Diagnostics.Stopwatch]::StartNew()
    $missed = 0
    Write-Host "Traccia locale attiva in $file (solo ora e livello)"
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
        if ($count -eq 20000) { Write-Warning 'Limite di 20.000 eventi raggiunto. Traccia ferma.' }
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
