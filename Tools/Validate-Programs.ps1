param([string]$ProjectPath = "$PSScriptRoot/../CodeWars2")
# Requires Play Mode and a fresh connected host. Leaves round 2 in programming.
. "$PSScriptRoot/Validate-Lobby.ps1" -ProjectPath $ProjectPath

function Read-Units {
    return @(Invoke-UnityCode @'
var rows = new System.Collections.Generic.List<object>();
foreach (var world in Unity.Entities.World.All)
{
    if (!world.IsCreated) continue;
    var manager = world.EntityManager;
    using var query = manager.CreateEntityQuery(typeof(Sprint2.Units.UnitState), typeof(Unity.Transforms.LocalTransform));
    using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
    foreach (var entity in entities)
    {
        var unit = manager.GetComponentData<Sprint2.Units.UnitState>(entity);
        if (unit.Index < 0) continue;
        var transform = manager.GetComponentData<Unity.Transforms.LocalTransform>(entity);
        rows.Add(new { world = world.Name, owner = unit.Owner, index = unit.Index,
            x = transform.Position.x, z = transform.Position.z });
    }
}
return rows;
'@)
}

function Assert-Replicated($Rows) {
    if ($Rows.Count -ne 18) { throw "Expected six units in each of three worlds; got $($Rows.Count)" }
    foreach ($server in @($Rows | Where-Object world -eq 'Game Server')) {
        $clients = @($Rows | Where-Object { $_.world -ne 'Game Server' -and $_.owner -eq $server.owner -and $_.index -eq $server.index })
        if ($clients.Count -ne 2) { throw 'Unit missing on a client' }
        foreach ($client in $clients) {
            if ([math]::Abs($client.x - $server.x) -gt 0.02 -or [math]::Abs($client.z - $server.z) -gt 0.02) {
                throw 'Client position differs from server'
            }
        }
    }
}

Start-Sleep -Seconds 2
$initial = Read-Units
Assert-Replicated $initial
Invoke-UnityCode @'
foreach (var world in Unity.Entities.World.All)
{
    if (world.Name != "Game Client" && world.Name != "Lobby Validation Client") continue;
    var manager = world.EntityManager;
    using var query = manager.CreateEntityQuery(typeof(Unity.NetCode.NetworkId));
    var rpc = manager.CreateEntity(typeof(Sprint2.Programming.SubmitProgramsRequest), typeof(Unity.NetCode.SendRpcCommandRequest));
    manager.SetComponentData(rpc, new Sprint2.Programming.SubmitProgramsRequest
    {
        Round = 1, Ready = true, Programs = new Unity.Collections.FixedString4096Bytes("F|F|F")
    });
    manager.SetComponentData(rpc, new Unity.NetCode.SendRpcCommandRequest { TargetConnection = query.GetSingletonEntity() });
}
return true;
'@ | Out-Null
Start-Sleep -Seconds 3
$moved = Read-Units
Assert-Replicated $moved
foreach ($before in @($initial | Where-Object world -eq 'Game Server')) {
    $after = $moved | Where-Object { $_.world -eq 'Game Server' -and $_.owner -eq $before.owner -and $_.index -eq $before.index }
    $distance = [math]::Sqrt([math]::Pow($after.x - $before.x, 2) + [math]::Pow($after.z - $before.z, 2))
    if ([math]::Abs($distance - 1.15) -gt 0.02) { throw "Expected one tile movement; got $distance" }
}
Write-Output 'PASS: all six units execute Forward; both clients agree with server.'

Invoke-UnityCode @'
var menu = UnityEngine.Object.FindFirstObjectByType<Sprint2.UI.ConnectionMenu>();
Sprint2.Lobby.LobbyClient.Send(menu.Session, new Sprint2.Match.RoundActionRequest
{ Round = 1, Phase = Sprint2.Lobby.MatchPhase.Simulation, Action = Sprint2.Match.RoundAction.Surrender });
return true;
'@ | Out-Null
Start-Sleep -Seconds 1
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
$reset = Read-Units
Assert-Replicated $reset
foreach ($before in @($initial | Where-Object world -eq 'Game Server')) {
    $after = $reset | Where-Object { $_.world -eq 'Game Server' -and $_.owner -eq $before.owner -and $_.index -eq $before.index }
    if ([math]::Abs($after.x - $before.x) -gt 0.02 -or [math]::Abs($after.z - $before.z) -gt 0.02) {
        throw 'Unit did not return to its spawn position'
    }
}
Write-Output 'PASS: all six units return to spawn positions on both clients for the next round.'
