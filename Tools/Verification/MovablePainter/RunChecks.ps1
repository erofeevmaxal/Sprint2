$ErrorActionPreference = 'Stop'
$taskRoot = $PSScriptRoot
$projectRoot = (Resolve-Path (Join-Path $taskRoot '../../..')).Path
$projectPath = Join-Path $projectRoot 'CodeWars2'
$artifactsPath = Join-Path $taskRoot 'Artifacts'
New-Item -ItemType Directory -Force -Path $artifactsPath | Out-Null

function Invoke-UnityCheck {
    param([string] $Name, [string[]] $Arguments)

    $response = & unity @Arguments --json
    $response | Set-Content -LiteralPath (Join-Path $artifactsPath ($Name + '.json')) -Encoding utf8
    $result = ($response -join "`n") | ConvertFrom-Json
    if (-not $result.success -or ($null -ne $result.data.result -and -not $result.data.result.success)) {
        throw "Проверка $Name не прошла. Отчёт сохранён в Artifacts."
    }
    if ($Name -eq 'Compile' -and $result.data.compilationFailed) {
        throw 'Компиляция не прошла.'
    }
    Write-Output "[x] $Name"
}

Invoke-UnityCheck 'Compile' @('recompile', '--project-path', $projectPath)
$checks = @(
    @('PaintAndImpulse', 'MovablePainter/LogicChecks.cs', 'PainterLogicChecks.Run'),
    @('ResourcesAndSpawning', 'MovablePainter/ResourceChecks.cs', 'PainterResourceChecks.Run'),
    @('BlocksAndReferences', 'MovablePainter/ProgramChecks.cs', 'PainterProgramChecks.Run'),
    @('MapPicking', 'MovablePainter/MapPickingChecks.cs', 'PainterMapPickingChecks.Run'),
    @('Navigation', 'MovablePainter/NavigationChecks.cs', 'PainterNavigationChecks.Run'),
    @('RoundReset', 'MovablePainter/RoundChecks.cs', 'PainterRoundChecks.Run'),
    @('ExistingExecutors', 'Simulation/SimulationChecks.cs', 'SimulationChecks.Run'),
    @('CombinedBaking', 'MainMerge/MergedSceneChecks.cs', 'MergedSceneChecks.Run')
)
foreach ($check in $checks) {
    Invoke-UnityCheck $check[0] @('command', '--project-path', $projectPath, 'run_script', '--file', ('../Tools/Verification/' + $check[1]), '--entry', $check[2])
}
