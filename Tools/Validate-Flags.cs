// Unity CLI eval_file fixture. Run after Validate-Lobby.ps1 in a fresh match.
var menu = UnityEngine.Object.FindFirstObjectByType<Sprint2.UI.ConnectionMenu>();
var world = menu.Session.Server;
var manager = world.EntityManager;
using var matchQuery = manager.CreateEntityQuery(typeof(Sprint2.Match.MatchState));
using var lobbyQuery = manager.CreateEntityQuery(typeof(Sprint2.Lobby.LobbyState));
using var boardQuery = manager.CreateEntityQuery(typeof(Sprint2.Board.BoardSettings));
using var flagQuery = manager.CreateEntityQuery(typeof(Sprint2.Flags.FlagState));
using var unitQuery = manager.CreateEntityQuery(typeof(Sprint2.Units.UnitState), typeof(Unity.Transforms.LocalTransform), typeof(Sprint2.Programming.Commands.UnitMotion));
using var flags = flagQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
using var units = unitQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
if (flags.Length != 2 || units.Length != 8) throw new System.Exception("Expected two baked flags and six cubes");
var lobby = lobbyQuery.GetSingleton<Sprint2.Lobby.LobbyState>();
var match = matchQuery.GetSingleton<Sprint2.Match.MatchState>();
float step = boardQuery.GetSingleton<Sprint2.Board.BoardSettings>().TileStep;
var firstFlag = Unity.Entities.Entity.Null;
var secondFlag = Unity.Entities.Entity.Null;
var carrier = Unity.Entities.Entity.Null;
var pusher = Unity.Entities.Entity.Null;
foreach (var entity in flags)
{
    if (manager.GetComponentData<Sprint2.Flags.FlagState>(entity).Team == 0) firstFlag = entity;
    else secondFlag = entity;
}
foreach (var entity in units)
{
    var unit = manager.GetComponentData<Sprint2.Units.UnitState>(entity);
    if (unit.Index != 0) continue;
    if (unit.Owner == lobby.FirstPlayerId) carrier = entity;
    else pusher = entity;
}
void Place(Unity.Entities.Entity entity, Unity.Mathematics.float3 position)
{
    var transform = manager.GetComponentData<Unity.Transforms.LocalTransform>(entity);
    transform.Position = position;
    manager.SetComponentData(entity, transform);
    manager.SetComponentData(entity, new Sprint2.Programming.Commands.UnitMotion { Round = 1 });
}
void TickFlags()
{
    world.Unmanaged.GetExistingUnmanagedSystem<Sprint2.Flags.ServerFlagSystem>().Update(world.Unmanaged);
}
void Require(bool value, string message)
{
    if (!value) throw new System.Exception(message);
}
var own = manager.GetComponentData<Sprint2.Flags.FlagState>(firstFlag);
var enemy = manager.GetComponentData<Sprint2.Flags.FlagState>(secondFlag);
match.Phase = Sprint2.Lobby.MatchPhase.Simulation;
match.Deadline = 100000;
manager.SetComponentData(matchQuery.GetSingletonEntity(), match);

Place(carrier, own.Home);
TickFlags();
Require(manager.GetComponentData<Sprint2.Flags.FlagState>(firstFlag).Carrier == Unity.Entities.Entity.Null,
    "Own flag must not be picked up");

var centre = new Unity.Mathematics.float3(-step * 0.5f, 0.4f, step * 0.5f);
Place(secondFlag, new Unity.Mathematics.float3(centre.x, enemy.Home.y, centre.z));
Place(carrier, centre - new Unity.Mathematics.float3(step, 0, 0));
Require(Sprint2.Programming.Commands.UnitMovement.TryMove(manager, carrier, units,
    new Unity.Mathematics.int2(1, 0), step, 1), "Flag must not block movement");
Place(carrier, centre);
TickFlags();
Require(manager.GetComponentData<Sprint2.Flags.FlagState>(secondFlag).Carrier == carrier,
    "Enemy flag must be picked up automatically");

Place(pusher, centre - new Unity.Mathematics.float3(step, 0, 0));
Require(Sprint2.Programming.Commands.UnitMovement.TryMove(manager, pusher, units,
    new Unity.Mathematics.int2(1, 0), step, 1), "Push must succeed");
Require(manager.GetComponentData<Sprint2.Flags.FlagState>(secondFlag).Carrier == Unity.Entities.Entity.Null,
    "Push must drop flag");
TickFlags();
Require(manager.GetComponentData<Sprint2.Flags.FlagState>(secondFlag).Carrier == Unity.Entities.Entity.Null,
    "Pushed carrier must not immediately pick flag up again");
var dropped = manager.GetComponentData<Unity.Transforms.LocalTransform>(secondFlag).Position;
Require(Unity.Mathematics.math.distancesq(dropped.xz, centre.xz) < 0.0001f,
    "Flag must remain in the cell the carrier was pushed from");

Place(carrier, centre + new Unity.Mathematics.float3(step, 0, 0));
Place(pusher, centre - new Unity.Mathematics.float3(step, 0, 0));
TickFlags();
Place(carrier, centre);
TickFlags();
Require(manager.GetComponentData<Sprint2.Flags.FlagState>(secondFlag).Carrier == carrier,
    "Dropped flag must be available for pickup again");

// Own flag is away from home; this must not prevent delivery.
Place(firstFlag, centre + new Unity.Mathematics.float3(0, 0, step));
Place(carrier, own.Home);
TickFlags();
match = matchQuery.GetSingleton<Sprint2.Match.MatchState>();
Require(match.Phase == Sprint2.Lobby.MatchPhase.RoundResult && match.RoundWinner == 1 &&
    match.FirstScore == 1 && match.SecondScore == 0 && match.FlagCaptured,
    "First delivery must immediately win and award one point, regardless of own flag location");
TickFlags();
Require(matchQuery.GetSingleton<Sprint2.Match.MatchState>().FirstScore == 1, "Delivery must not award twice");
return "PASS: own flag ignored; enemy pickup; flag does not block; push drops at original cell; no immediate re-pickup; re-pickup after leaving; delivery without own flag; one point only.";
