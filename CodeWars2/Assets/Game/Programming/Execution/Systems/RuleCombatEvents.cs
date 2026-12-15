using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.WorldObjects.Combat;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private void ObserveCombat(ProgramExecution execution, Entity robot, DynamicBuffer<CombatEvent> reports)
        {
            var program = execution.RulesProgram;
            int player = EntityManager.GetComponentData<RobotIdentity>(robot).Player;
            foreach (var (line, _) in program.Lines)
            {
                var test = line.Predicate;
                if (!test.CombatEvent) continue;
                foreach (var hit in reports)
                {
                    if (hit.Died != (test.Kind == BlockKind.Died)) continue;
                    if (test.Amount > 0 && math.distancesq(Position(robot), hit.Position) > test.Amount * test.Amount)
                        continue;

                    if (test.Target == RuleTarget.Point)
                    {
                        var mark = hit.Died ? program.DeathWatches[test.Point] : program.Book.Find(test.Point);
                        if (mark.Bound != hit.Subject) continue;
                    }
                    else if (test.Target != RuleTarget.Any && (test.Target == RuleTarget.Ally) != (player == hit.Player))
                        continue;

                    // Keep the latest matching event until this condition is checked.
                    execution.CombatEvents[test] = hit.Died ? Entity.Null : hit.Subject;
                }
            }
        }

        private bool CombatMatches(ProgramExecution execution, RuleBlock test, out Entity target)
        {
            if (!execution.CombatEvents.TryGetValue(test, out target)) return false;
            return test.Kind == BlockKind.Died || EntityManager.HasComponent<LocalTransform>(target);
        }
    }
}
