param([string]$ProjectPath = "$PSScriptRoot/../CodeWars2")
$ErrorActionPreference = 'Stop'

function Invoke-UnityCode([string]$Code) {
    $codePath = Join-Path ([System.IO.Path]::GetTempPath()) ("Sprint2-" + [guid]::NewGuid() + '.cs')
    try {
        [System.IO.File]::WriteAllText($codePath, $Code)
        $reply = unity --proxy-disable command eval_file --file $codePath --project-path $ProjectPath --json | ConvertFrom-Json
    } finally {
        Remove-Item -LiteralPath $codePath -ErrorAction SilentlyContinue
    }
    if (!$reply.success -or !$reply.data.result.success) { throw ($reply | ConvertTo-Json -Depth 8) }
    return $reply.data.result.result
}

$snapshotCode = @'
var rows = new System.Collections.Generic.List<object>();
foreach (var world in Unity.Entities.World.All)
{
    if (!world.IsCreated) continue;
    using var query = world.EntityManager.CreateEntityQuery(typeof(Sprint2.Lobby.LobbyState));
    if (query.IsEmptyIgnoreFilter) continue;
    var lobby = query.GetSingleton<Sprint2.Lobby.LobbyState>();
    rows.Add(new { world = world.Name, host = lobby.HostId, first = lobby.FirstPlayerId,
        second = lobby.SecondPlayerId, ready = (int)lobby.ReadyMask, phase = (int)lobby.Phase });
}
return rows;
'@

function Assert-Lobby([int]$Ready, [int]$Phase, [bool]$TwoPlayers) {
    Start-Sleep -Milliseconds 900
    $rows = @(Invoke-UnityCode $snapshotCode)
    $expected = if ($TwoPlayers) { 3 } else { 2 }
    if ($rows.Count -ne $expected) { throw "Expected $expected game worlds: $($rows | ConvertTo-Json -Compress)" }
    foreach ($row in $rows) {
        if ($row.ready -ne $Ready -or $row.phase -ne $Phase -or $row.host -eq 0 -or
            (($row.second -ne 0) -ne $TwoPlayers)) {
            throw "Unexpected lobby state: $($rows | ConvertTo-Json -Compress)"
        }
    }
    return $rows
}

# Begin in Play Mode with a fresh host already connected through ConnectionMenu.
Assert-Lobby 0 0 $false | Out-Null
Invoke-UnityCode 'var menu = UnityEngine.Object.FindFirstObjectByType<Sprint2.UI.ConnectionMenu>(); Sprint2.Lobby.LobbyClient.Send(menu.Session, new Sprint2.Lobby.SetLobbyReadyRequest { Ready = true }); Sprint2.Lobby.LobbyClient.Send(menu.Session, new Sprint2.Lobby.StartMatchRequest()); return "premature host start requested";' | Out-Null
Assert-Lobby 1 0 $false | Out-Null

Invoke-UnityCode @'
var menu = UnityEngine.Object.FindFirstObjectByType<Sprint2.UI.ConnectionMenu>();
var world = Unity.NetCode.ClientServerBootstrap.CreateClientWorld("Lobby Validation Client");
Unity.Scenes.SceneSystem.LoadSceneAsync(world.Unmanaged, menu.GameData.SceneGUID);
using var query = world.EntityManager.CreateEntityQuery(typeof(Unity.NetCode.NetworkStreamDriver));
query.GetSingletonRW<Unity.NetCode.NetworkStreamDriver>().ValueRW.Connect(world.EntityManager,
    Unity.Networking.Transport.NetworkEndpoint.LoopbackIpv4.WithPort(Sprint2.Networking.LocalSession.Port));
return "second client connecting";
'@ | Out-Null
Start-Sleep -Seconds 2
Assert-Lobby 1 0 $true | Out-Null

Invoke-UnityCode @'
foreach (var world in Unity.Entities.World.All)
{
    if (world.Name != "Lobby Validation Client") continue;
    var manager = world.EntityManager;
    using var query = manager.CreateEntityQuery(typeof(Unity.NetCode.NetworkId));
    var entity = manager.CreateEntity(typeof(Sprint2.Lobby.SetLobbyReadyRequest), typeof(Unity.NetCode.SendRpcCommandRequest));
    manager.SetComponentData(entity, new Sprint2.Lobby.SetLobbyReadyRequest { Ready = true });
    manager.SetComponentData(entity, new Unity.NetCode.SendRpcCommandRequest { TargetConnection = query.GetSingletonEntity() });
}
return "client ready";
'@ | Out-Null
Assert-Lobby 3 0 $true | Out-Null

Invoke-UnityCode @'
foreach (var world in Unity.Entities.World.All)
{
    if (world.Name != "Lobby Validation Client") continue;
    var manager = world.EntityManager;
    using var query = manager.CreateEntityQuery(typeof(Unity.NetCode.NetworkId));
    var entity = manager.CreateEntity(typeof(Sprint2.Lobby.StartMatchRequest), typeof(Unity.NetCode.SendRpcCommandRequest));
    manager.SetComponentData(entity, new Unity.NetCode.SendRpcCommandRequest { TargetConnection = query.GetSingletonEntity() });
}
return "unauthorized client start requested";
'@ | Out-Null
Assert-Lobby 3 0 $true | Out-Null

Invoke-UnityCode 'var menu = UnityEngine.Object.FindFirstObjectByType<Sprint2.UI.ConnectionMenu>(); Sprint2.Lobby.LobbyClient.Send(menu.Session, new Sprint2.Lobby.StartMatchRequest()); return "host start requested";' | Out-Null
Assert-Lobby 3 1 $true
Write-Output 'PASS: two clients agree; premature host start and unauthorized client start rejected; ready host start accepted.'
