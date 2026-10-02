param(
    [string]$GamePath = "$PSScriptRoot/../CodeWars2/Builds/Windows/Sprint2.exe"
)

$resolvedGame = (Resolve-Path -LiteralPath $GamePath -ErrorAction Stop).Path
$gameDirectory = Split-Path -Parent $resolvedGame

# Visible windows are intentional: this script starts the two test players.
Start-Process -FilePath $resolvedGame -WorkingDirectory $gameDirectory -ArgumentList '-role host -screen-fullscreen 0 -screen-width 900 -screen-height 800 -logFile host.log'
Start-Sleep -Seconds 3
Start-Process -FilePath $resolvedGame -WorkingDirectory $gameDirectory -ArgumentList '-role client -screen-fullscreen 0 -screen-width 900 -screen-height 800 -logFile client.log'
