param([string]$ProjectPath = "$PSScriptRoot/../CodeWars2", [switch]$Training)
. "$PSScriptRoot/Validate-Lobby.ps1" -ProjectPath $ProjectPath
$strategy = if ($Training) { 'учебный захват|наблюдение' } else { 'быстрый рейд|перехват' }
$code = @'
UBlockly.Blockly.Init();
var compiler = typeof(Sprint2.Programming.ProgramExamples).Assembly.GetType("Sprint2.Programming.BlockProgramCompiler")
    .GetMethod("Compile", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
var names = "STRATEGIES".Split('|');
foreach (var world in Unity.Entities.World.All)
{
    int slot = world.Name == "Game Client" ? 0 : world.Name == "Lobby Validation Client" ? 1 : -1;
    if (slot < 0) continue;
    string name = (slot == 0 ? "Синие - " : "Оранжевые - ") + names[slot];
    var save = Newtonsoft.Json.Linq.JObject.Parse(Sprint2.Programming.ProgramStorage.Load(name));
    var codes = new System.Collections.Generic.List<string>();
    foreach (var xml in save["programs"])
        codes.Add((string)compiler.Invoke(null, new object[] { xml.ToString() }));
    var manager = world.EntityManager;
    using var query = manager.CreateEntityQuery(typeof(Unity.NetCode.NetworkId));
    var rpc = manager.CreateEntity(typeof(Sprint2.Programming.SubmitProgramsRequest), typeof(Unity.NetCode.SendRpcCommandRequest));
    manager.SetComponentData(rpc, new Sprint2.Programming.SubmitProgramsRequest
    { Round = 1, Ready = true, Programs = new Unity.Collections.FixedString4096Bytes(string.Join("|", codes)) });
    manager.SetComponentData(rpc, new Unity.NetCode.SendRpcCommandRequest { TargetConnection = query.GetSingletonEntity() });
}
return true;
'@
Invoke-UnityCode ($code.Replace('STRATEGIES', $strategy)) | Out-Null
Start-Sleep -Seconds 10
$rows = @(Invoke-UnityCode @'
var rows = new System.Collections.Generic.List<object>();
foreach (var world in Unity.Entities.World.All)
{
    using var query = world.EntityManager.CreateEntityQuery(typeof(Sprint2.Match.MatchState));
    if (query.IsEmptyIgnoreFilter) continue;
    var match = query.GetSingleton<Sprint2.Match.MatchState>();
    rows.Add(new { world = world.Name, phase = (int)match.Phase, first = match.FirstScore,
        second = match.SecondScore, captured = match.FlagCaptured });
}
return rows;
'@)
if ($rows.Count -ne 3) { throw 'Expected three worlds' }
foreach ($row in $rows) {
    if ($row.phase -ne 3 -or !$row.captured -or ($row.first + $row.second) -ne 1) {
        throw "No delivery from example strategy: $($rows | ConvertTo-Json -Compress)"
    }
}
$rows
Write-Output 'PASS: example programs executed and delivered a flag.'
