using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Programming.Execution
{
    public sealed class ProgramExecutorAuthoring : MonoBehaviour
    {
        public RobotBodyAuthoring Robot;
        [Range(0, 1)] public int Player;
        [Min(0)] public int ProgramSlot;

        private sealed class ExecutorBaker : Baker<ProgramExecutorAuthoring>
        {
            public override void Bake(ProgramExecutorAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new ProgramExecutor
                {
                    Robot = GetEntity(authoring.Robot, TransformUsageFlags.Dynamic),
                    Player = authoring.Player,
                    ProgramSlot = authoring.ProgramSlot
                });
                AddComponentObject(entity, new ProgramExecution());
                AddComponent<MoveIntent>(entity);
                AddComponent<TurnIntent>(entity);
                AddComponent<ActionProgress>(entity);
                AddComponent<PlayerProgramInput>(entity);
                AddComponent<NavigateIntent>(entity);
                AddComponentObject(entity, new RobotRoute());
                SetComponentEnabled<NavigateIntent>(entity, false);
                SetComponentEnabled<MoveIntent>(entity, false);
                SetComponentEnabled<TurnIntent>(entity, false);
            }
        }
    }
}
