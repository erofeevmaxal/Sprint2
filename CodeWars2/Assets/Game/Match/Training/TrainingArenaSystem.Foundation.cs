using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Programming.Rules;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using Sprint2.WorldObjects.Walls;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Match
{
    public partial class TrainingArenaSystem
    {
        // Recreate only the prerequisites. The learner still performs the selected task.
        private void PrepareFoundationStep(Entity match, ref TrainingArena arena, TrainingStage step)
        {
            if (step == TrainingStage.PlaceRobot) return;
            var deployment = World.GetExistingSystemManaged<DeploymentSystem>();
            var card = EntityManager.GetBuffer<RobotRosterEntry>(match, true)[(int)RobotKind.Common];
            var players = EntityManager.GetBuffer<PlayerDeployment>(match);
            var blue = players[0];
            int slot = blue.NextSlot++;
            blue.Elixir = math.max(0, blue.Elixir - card.Cost);
            players[0] = blue;
            var cell = step >= TrainingStage.DefeatRobot ? TrainingArena.SafeCell : TrainingArena.ShooterCell;
            var center = CellCoordinates.Center(cell);
            float heading = -90f;
            if (step == TrainingStage.DestroyBase)
            {
                var toward = EntityManager.GetComponentData<LocalTransform>(arena.Base).Position.xy - center;
                heading = -math.degrees(math.atan2(toward.x, -toward.y));
            }
            arena.Shooter = deployment.CreateRobot(card.Prefab, 0, slot, center, heading);

            switch (step)
            {
                case TrainingStage.PaintWall:
                    var book = new RuleBook();
                    var draft = book.Add();
                    FoundationDraft.Prepare(draft, step);
                    deployment.Assign(0, arena.Shooter, 0, RuleCompiler.Compile(draft, book));
                    break;
                case TrainingStage.PushWall:
                    var paint = EntityManager.GetComponentData<WallPaint>(arena.Wall);
                    paint.Add(AffiliationColor.Blue, paint.Capacity);
                    EntityManager.SetComponentData(arena.Wall, paint);
                    EntityManager.SetComponentData(arena.Wall, new ColorAffiliation { Color = AffiliationColor.Blue });
                    arena.WallCharged = true;
                    break;
                case TrainingStage.Rescue:
                    BeginRescue(ref arena);
                    break;
                case TrainingStage.DefeatRobot:
                    MoveWallAside(arena.Wall);
                    BeginEncounter(match, ref arena);
                    break;
                case TrainingStage.DestroyBase:
                    MoveWallAside(arena.Wall);
                    PrepareFiringLane(arena, false);
                    EntityManager.RemoveComponent<TrainingBaseShield>(arena.Base);
                    break;
            }
        }
    }
}
