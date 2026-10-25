param([string]$ProjectPath = "$PSScriptRoot/../CodeWars2")
# Manipulates existing server entities as test fixtures. Does not save scenes.
. "$PSScriptRoot/Validate-Lobby.ps1" -ProjectPath $ProjectPath
Start-Sleep -Seconds 2
Invoke-UnityCode ([System.IO.File]::ReadAllText("$PSScriptRoot/Validate-Flags.cs"))
Start-Sleep -Seconds 1
Invoke-UnityCode @'
int worlds = 0;
foreach (var world in Unity.Entities.World.All)
{
    using var query = world.EntityManager.CreateEntityQuery(typeof(Sprint2.Match.MatchState));
    if (query.IsEmptyIgnoreFilter) continue;
    var match = query.GetSingleton<Sprint2.Match.MatchState>();
    if (match.Phase != Sprint2.Lobby.MatchPhase.RoundResult || match.FirstScore != 1 ||
        match.SecondScore != 0 || match.RoundWinner != 1 || !match.FlagCaptured)
        throw new System.Exception("Capture result not replicated");
    worlds++;
}
if (worlds != 3) throw new System.Exception("Expected server and both clients");
return "PASS: capture result, scores and winner replicated to both clients.";
'@

Invoke-UnityCode @'
foreach (var world in Unity.Entities.World.All)
{
    if (world.Name != "Game Client" && world.Name != "Lobby Validation Client") continue;
    var manager = world.EntityManager;
    using var query = manager.CreateEntityQuery(typeof(Unity.NetCode.NetworkId));
    var rpc = manager.CreateEntity(typeof(Sprint2.Match.RoundActionRequest), typeof(Unity.NetCode.SendRpcCommandRequest));
    manager.SetComponentData(rpc, new Sprint2.Match.RoundActionRequest
    { Round = 1, Phase = Sprint2.Lobby.MatchPhase.RoundResult, Action = Sprint2.Match.RoundAction.Continue });
    manager.SetComponentData(rpc, new Unity.NetCode.SendRpcCommandRequest { TargetConnection = query.GetSingletonEntity() });
}
return true;
'@ | Out-Null
Start-Sleep -Seconds 2
Invoke-UnityCode @'
int worlds = 0;
foreach (var world in Unity.Entities.World.All)
{
    var manager = world.EntityManager;
    using var query = manager.CreateEntityQuery(typeof(Sprint2.Match.MatchState));
    if (query.IsEmptyIgnoreFilter) continue;
    var match = query.GetSingleton<Sprint2.Match.MatchState>();
    if (match.Round != 2 || match.Phase != Sprint2.Lobby.MatchPhase.Programming ||
        match.FirstScore != 1 || match.RoundWinner != 0 || match.FlagCaptured)
        throw new System.Exception("Next round did not reset result and preserve score");
    using var flags = manager.CreateEntityQuery(typeof(Sprint2.Flags.FlagState));
    using var entities = flags.ToEntityArray(Unity.Collections.Allocator.Temp);
    if (entities.Length != 2) throw new System.Exception("Missing replicated flags");
    foreach (var entity in entities)
    {
        var flag = manager.GetComponentData<Sprint2.Flags.FlagState>(entity);
        var position = manager.GetComponentData<Unity.Transforms.LocalTransform>(entity).Position;
        if (flag.Carrier != Unity.Entities.Entity.Null || Unity.Mathematics.math.distancesq(position, flag.Home) > 0.001f)
            throw new System.Exception("Flag did not reset home");
    }
    worlds++;
}
if (worlds != 3) throw new System.Exception("Expected three worlds after round reset");
return "PASS: flags reset home on both clients; score preserved for round 2.";
'@
