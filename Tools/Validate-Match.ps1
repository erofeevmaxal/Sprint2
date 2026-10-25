param([string]$ProjectPath = "$PSScriptRoot/../CodeWars2")
# Requires Play Mode and a fresh connected host; leaves the match finished.
. "$PSScriptRoot/Validate-Lobby.ps1" -ProjectPath $ProjectPath

function Assert-Match([int]$Round, [int]$Phase, [int]$Ready = 0) {
    Start-Sleep -Milliseconds 900
    $rows = @(Invoke-UnityCode @'
var rows = new System.Collections.Generic.List<object>();
foreach (var world in Unity.Entities.World.All)
{
    using var query = world.EntityManager.CreateEntityQuery(typeof(Sprint2.Match.MatchState));
    if (query.IsEmptyIgnoreFilter) continue;
    var match = query.GetSingleton<Sprint2.Match.MatchState>();
    rows.Add(new { world = world.Name, round = match.Round, phase = (int)match.Phase,
        ready = (int)match.ReadyMask, seconds = match.RemainingSeconds,
        firstScore = match.FirstScore, secondScore = match.SecondScore, winner = match.RoundWinner });
}
return rows;
'@)
    if ($rows.Count -ne 3) { throw 'Expected server and two clients' }
    foreach ($row in $rows) {
        $expectedScore = $Round - 1 - [int]($Round -gt 2)
        if ($Phase -ge 3 -and $Round -ne 2) { $expectedScore++ }
        $expectedWinner = if ($Phase -ge 3 -and $Round -ne 2) { 1 } else { 0 }
        if ($row.round -ne $Round -or $row.phase -ne $Phase -or $row.ready -ne $Ready) {
            throw "Unexpected match state: $($rows | ConvertTo-Json -Compress)"
        }
        if ($row.firstScore -ne $expectedScore -or $row.secondScore -ne 0 -or $row.winner -ne $expectedWinner) {
            throw "Unexpected score or winner: $($rows | ConvertTo-Json -Compress)"
        }
    }
    $seconds = @($rows | ForEach-Object { $_.seconds })
    if (($seconds | Measure-Object -Maximum).Maximum - ($seconds | Measure-Object -Minimum).Minimum -gt 1) {
        throw 'Replicated timers diverged'
    }
    Write-Output "PASS: round=$Round phase=$Phase ready=$Ready"
}

function Send-Round([string]$WorldName, [int]$Action) {
    Invoke-UnityCode @"
foreach (var world in Unity.Entities.World.All)
{
    if (world.Name != "$WorldName") continue;
    var manager = world.EntityManager;
    using var stateQuery = manager.CreateEntityQuery(typeof(Sprint2.Match.MatchState));
    using var connectionQuery = manager.CreateEntityQuery(typeof(Unity.NetCode.NetworkId));
    var match = stateQuery.GetSingleton<Sprint2.Match.MatchState>();
    var entity = manager.CreateEntity(typeof(Sprint2.Match.RoundActionRequest), typeof(Unity.NetCode.SendRpcCommandRequest));
    manager.SetComponentData(entity, new Sprint2.Match.RoundActionRequest
    { Round = match.Round, Phase = match.Phase, Action = (Sprint2.Match.RoundAction)$Action, Ready = true });
    manager.SetComponentData(entity, new Unity.NetCode.SendRpcCommandRequest { TargetConnection = connectionQuery.GetSingletonEntity() });
}
return "sent";
"@ | Out-Null
}

function Expire-ServerTimer {
    Invoke-UnityCode @'
var menu = UnityEngine.Object.FindFirstObjectByType<Sprint2.UI.ConnectionMenu>();
var world = menu.Session.Server;
using var query = world.EntityManager.CreateEntityQuery(typeof(Sprint2.Match.MatchState));
var match = query.GetSingleton<Sprint2.Match.MatchState>();
match.Deadline = world.Time.ElapsedTime - 1;
world.EntityManager.SetComponentData(query.GetSingletonEntity(), match);
return "test-only deadline expired";
'@ | Out-Null
}

for ($round = 1; $round -le 5; $round++) {
    Assert-Match $round 1
    if ($round -eq 2) {
        Expire-ServerTimer
    } else {
        Send-Round 'Game Client' 0
        Assert-Match $round 1 1
        Send-Round 'Lobby Validation Client' 0
    }
    Assert-Match $round 2
    if ($round -eq 2) {
        Expire-ServerTimer
    } else {
        Send-Round 'Lobby Validation Client' 1
    }
    Assert-Match $round 3
    Send-Round 'Game Client' 2
    Assert-Match $round 3 1
    Send-Round 'Lobby Validation Client' 2
}
Assert-Match 5 4
Write-Output 'PASS: five rounds, early ready, both timer expirations, surrender and two-player continue. Default durations unchanged.'
