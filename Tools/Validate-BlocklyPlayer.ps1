param([string]$GamePath = "$PSScriptRoot/../CodeWars2/Builds/BlocklyProbe/BlocklyProbe.exe")
$ErrorActionPreference = 'Stop'

$game = (Resolve-Path -LiteralPath $GamePath).Path
$directory = Split-Path -Parent $game
$processes = @()

try {
    # Both players overlap: this also exercises concurrent WebView initialization.
    foreach ($index in 1..2) {
        $log = Join-Path $directory "probe-$index.log"
        $processes += Start-Process -FilePath $game -WorkingDirectory $directory `
            -ArgumentList @('-blockly-self-test', '-screen-fullscreen', '0',
                '-screen-width', '960', '-screen-height', '640', '-logFile', "`"$log`"") `
            -WindowStyle Hidden -PassThru
    }

    foreach ($process in $processes) {
        if (!$process.WaitForExit(60000)) { throw "Blockly Player timed out: $($process.Id)" }
        if ($process.ExitCode -ne 0) { throw "Blockly Player failed: exit $($process.ExitCode)" }
    }

    foreach ($index in 1..2) {
        $log = Join-Path $directory "probe-$index.log"
        if (!(Select-String -LiteralPath $log -SimpleMatch 'BLOCKLY_SELF_TEST_PASS' -Quiet)) {
            throw "Blockly success marker missing: $log"
        }
    }

    Write-Output 'PASS: two Windows players loaded local Blockly and passed JS/C# serialization checks.'
}
finally {
    foreach ($process in $processes) {
        if (!$process.HasExited) { Stop-Process -Id $process.Id }
    }
}
