[CmdletBinding()]
param([switch]$Publish,[switch]$Smoke,[string]$FFmpeg)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
function Invoke-DotnetStep {
    param([string[]]$Arguments)
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($Arguments -join ' ') ha restituito $LASTEXITCODE" }
}
Push-Location $root
try {
    Invoke-DotnetStep -Arguments @('restore','ReviewKit.slnx','--locked-mode')
    Invoke-DotnetStep -Arguments @('build','ReviewKit.slnx','-c','Release','--no-restore','-warnaserror')
    $test = @('run','--project','tests/ReviewKit.Tests','-c','Release','--no-build')
    if ($FFmpeg) {
        $test += @('--','--media',(Resolve-Path -LiteralPath $FFmpeg).Path,(Join-Path $root 'samples\test-pattern.mp4'))
    }
    Invoke-DotnetStep -Arguments $test
    if (Get-Command node -ErrorAction SilentlyContinue) {
        & node integrations/web/test.mjs
        if ($LASTEXITCODE -ne 0) { throw 'Test web fallito.' }
    }
    if ($Publish -or $Smoke) {
        $out = Join-Path $root 'artifacts\win-x64'
        Invoke-DotnetStep -Arguments @('publish','src/ReviewKit.Desktop','-c','Release','--self-contained','true','-o',$out,'--artifacts-path',(Join-Path $root 'artifacts\publish-build'),'-p:RestoreLockedMode=true','-p:ContinuousIntegrationBuild=true','-p:DebugType=none','-p:DebugSymbols=false')
        Copy-Item -Recurse -Path (Join-Path $root 'licenses') -Destination $out -Force
        if ($Smoke) {
            $check = Join-Path $root ('artifacts\check-' + [guid]::NewGuid().ToString('N'))
            $sample = Join-Path $root 'samples\test-pattern.mp4'
            $arguments = '--check "' + $sample + '" "' + $check + '"'
            $result = Start-Process -FilePath (Join-Path $out 'ReviewKit.exe') -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
            $log = Join-Path $check 'check.txt'
            if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Encoding UTF8 }
            if ($result.ExitCode -ne 0 -or !(Test-Path -LiteralPath $log) -or (Get-Content -LiteralPath $log -Tail 1) -ne 'PASS') { throw "Controllo Windows fallito. Vedi $check" }
        }
    }
} finally { Pop-Location }
