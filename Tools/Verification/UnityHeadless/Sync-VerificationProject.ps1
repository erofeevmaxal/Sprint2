param(
    [string]$RepositoryPath,
    [string]$ArtifactsPath
)

$projectPath = Join-Path $RepositoryPath 'CodeWars2'
$copyPath = Join-Path $ArtifactsPath 'CodeWars2'
$verificationPath = Join-Path $RepositoryPath 'Tools/Verification'
$verificationCopy = Join-Path $ArtifactsPath 'Tools/Verification'

function Sync-Folder($Source, $Destination, $ExcludedFolders = @()) {
    # Robocopy /MIR may remove files. Its destinations must stay within our ignored working copy.
    $destinationPath = [IO.Path]::GetFullPath($Destination)
    $artifactsPrefix = [IO.Path]::GetFullPath($ArtifactsPath) + [IO.Path]::DirectorySeparatorChar
    if (!$destinationPath.StartsWith($artifactsPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Unsafe verification copy destination: $destinationPath"
    }

    for ($folder = $destinationPath; $folder.StartsWith($artifactsPrefix, [StringComparison]::OrdinalIgnoreCase); $folder = Split-Path -Parent $folder) {
        $item = Get-Item -LiteralPath $folder -Force -ErrorAction SilentlyContinue
        if ($item -and ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Verification copy directory is a link: $folder"
        }
    }

    $options = @('/MIR', '/XJ', '/R:1', '/W:1', '/NFL', '/NDL', '/NJH', '/NJS', '/NP')
    if ($ExcludedFolders.Count) {
        $options += '/XD'
        $options += $ExcludedFolders
    }

    $output = & robocopy $Source $destinationPath @options
    if ($LASTEXITCODE -ge 8) {
        throw "Could not sync $Source to $destinationPath (robocopy $LASTEXITCODE). $output"
    }
}

foreach ($folder in @('Assets', 'Packages', 'ProjectSettings')) {
    Sync-Folder (Join-Path $projectPath $folder) (Join-Path $copyPath $folder)
}

Sync-Folder $verificationPath $verificationCopy @('Artifacts', 'bin', 'obj')
