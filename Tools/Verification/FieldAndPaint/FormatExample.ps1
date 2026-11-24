$examplePath = Join-Path $PSScriptRoot '..\..\..\CodeWars2\Assets\Game\Programming\UI\RobotShootingExample.cs'
$lines = [System.IO.File]::ReadAllLines($examplePath)
$inside = $false
for ($index = 0; $index -lt $lines.Length; $index++) {
    if ($lines[$index] -match '^              <block type=""unit_create"" id=""figure-10""') { $inside = $true }
    if ($inside -and $lines[$index] -eq '    </next>') { break }
    if ($inside) { $lines[$index] = $lines[$index].Substring(8) }
}
[System.IO.File]::WriteAllLines($examplePath, $lines, [System.Text.UTF8Encoding]::new($false))
