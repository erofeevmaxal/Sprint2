[CmdletBinding(DefaultParameterSetName = 'Compile')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Compile')]
    [switch]$Compile,

    [Parameter(Mandatory, ParameterSetName = 'Script')]
    [string]$ScriptPath,

    [Parameter(Mandatory, ParameterSetName = 'Script')]
    [string]$Entry,

    [ValidateRange(1, 86400)]
    [int]$TimeoutSeconds = 1200
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$repositoryPath = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../..')).Path
$verificationPath = Join-Path $repositoryPath 'Tools/Verification'
$artifactsPath = Join-Path $PSScriptRoot 'Artifacts'
$copyPath = Join-Path $artifactsPath 'CodeWars2'

if ($ScriptPath) {
    $scriptFile = (Resolve-Path -LiteralPath (Join-Path $repositoryPath $ScriptPath)).Path
    $verificationPrefix = $verificationPath + [IO.Path]::DirectorySeparatorChar
    if (!$scriptFile.StartsWith($verificationPrefix, [StringComparison]::OrdinalIgnoreCase) -or
        [IO.Path]::GetExtension($scriptFile) -ne '.cs') {
        throw 'ScriptPath must be a repository-relative C# file under Tools/Verification.'
    }
    $relativeScriptPath = $scriptFile.Substring($repositoryPath.Length + 1)
}

$null = New-Item -Path $artifactsPath -ItemType Directory -Force
if ((Get-Item -LiteralPath $artifactsPath -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
    throw "Verification artifacts directory is a link: $artifactsPath"
}

if ($Compile) {
    Push-Location -LiteralPath $repositoryPath
    try {
        $compileOutput = (& unity recompile --project-path .\CodeWars2 2>&1 | Out-String).Trim()
        $compileExit = $LASTEXITCODE
    } finally {
        Pop-Location
    }
    Write-Output $compileOutput
    if ($compileExit -eq 0) { exit 0 }
    if ($compileOutput -notmatch '(?i)No Pipeline instance found|ECONNREFUSED|ECONNRESET|Failed to connect to (the )?(Pipeline|Editor)') {
        $null = & unity status --project-path (Join-Path $repositoryPath 'CodeWars2') 2>&1
        if ($LASTEXITCODE -eq 0) { exit $compileExit }
    }
}

$deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
while (!$copyLock) {
    try {
        $copyLock = [IO.File]::Open((Join-Path $artifactsPath 'verification.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
    } catch [IO.IOException] {
        if ([DateTime]::UtcNow -ge $deadline) { throw }
        Start-Sleep -Seconds 2
    }
}

try {
    Write-Host 'Syncing the saved working tree to the isolated Unity verification project.'
    & (Join-Path $PSScriptRoot 'Sync-VerificationProject.ps1') -RepositoryPath $repositoryPath -ArtifactsPath $artifactsPath

    $logName = if ($Compile) { 'compile.log' } else { 'run-script.log' }
    $logPath = Join-Path $artifactsPath $logName
    Write-Host "Unity Editor log: $logPath"

    if ($Compile) {
        & unity run $copyPath --timeout $TimeoutSeconds --log-file $logPath --no-tail -- -nographics
        exit $LASTEXITCODE
    }

    $copiedScript = Join-Path $artifactsPath $relativeScriptPath
    if ($relativeScriptPath -match '(^|[\\/])(Artifacts|bin|obj)[\\/]') {
        $null = New-Item -Path (Split-Path -Parent $copiedScript) -ItemType Directory -Force
        Copy-Item -LiteralPath $scriptFile -Destination $copiedScript -Force
    }
    $editorScriptPath = '../' + $copiedScript.Substring($artifactsPath.Length + 1).Replace('\', '/')
    $json = & unity --non-interactive --format json run $copyPath --timeout $TimeoutSeconds --log-file $logPath --no-tail --command run_script -- --file $editorScriptPath --entry $Entry --timeout_ms 900000
    $scriptExit = $LASTEXITCODE
    Write-Output $json
    if ($scriptExit -ne 0) { exit $scriptExit }

    $response = ($json -join "`n") | ConvertFrom-Json
    $result = $response.data.result
    if ($result -is [string]) { $result = $result | ConvertFrom-Json }
    if ($result.success -ne $true) { exit 1 }
} finally {
    $copyLock.Dispose()
}
