[CmdletBinding()]
param([switch]$Publish,[switch]$Smoke,[string]$FFmpeg)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
function Invoke-DotnetStep {
    param([string[]]$Arguments)
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($Arguments -join ' ') returned $LASTEXITCODE" }
}
Push-Location $root
try {
    Invoke-DotnetStep -Arguments @('restore','ClueTape.slnx','--locked-mode')
    Invoke-DotnetStep -Arguments @('build','ClueTape.slnx','-c','Release','--no-restore','-warnaserror')
    $test = @('run','--project','tests/ClueTape.Tests','-c','Release','--no-build')
    if ($FFmpeg) {
        $test += @('--','--media',(Resolve-Path -LiteralPath $FFmpeg).Path,(Join-Path $root 'samples\test-pattern.mp4'))
    }
    Invoke-DotnetStep -Arguments $test
    if (Get-Command node -ErrorAction SilentlyContinue) {
        & node integrations/web/test.mjs
        if ($LASTEXITCODE -ne 0) { throw 'Web test failed.' }
    }
    if ($Publish -or $Smoke) {
        # No visible windows or capture devices. Verify the release UI and the
        # marker checkpoint before creating the self-contained binary.
        foreach ($mode in '--offline','--checkpoint') {
            Invoke-DotnetStep -Arguments @('run','--project','tests/ClueTape.WindowsTests','-c','Release','--no-build','--',$mode)
        }
        $out = Join-Path $root 'artifacts\win-x64'
        Invoke-DotnetStep -Arguments @('publish','src/ClueTape.Desktop','-c','Release','--self-contained','true','-o',$out,'--artifacts-path',(Join-Path $root 'artifacts\publish-build'),'-p:RestoreLockedMode=true','-p:ContinuousIntegrationBuild=true','-p:DebugType=none','-p:DebugSymbols=false')
        Copy-Item -Recurse -Path (Join-Path $root 'licenses') -Destination $out -Force
        if ($Smoke) {
            $check = Join-Path $root ('artifacts\check-' + [guid]::NewGuid().ToString('N'))
            $sample = Join-Path $root 'samples\test-pattern.mp4'
            $arguments = '--check "' + $sample + '" "' + $check + '"'
            $result = Start-Process -FilePath (Join-Path $out 'ClueTape.exe') -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
            $log = Join-Path $check 'check.txt'
            if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Encoding UTF8 }
            if ($result.ExitCode -ne 0 -or !(Test-Path -LiteralPath $log) -or (Get-Content -LiteralPath $log -Tail 1) -ne 'PASS') { throw "Windows check failed. See $check" }
        }
    }
} finally { Pop-Location }
