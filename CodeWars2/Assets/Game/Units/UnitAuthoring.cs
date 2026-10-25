using Sprint2.Players;
using Sprint2.Flags;
using Sprint2.Programming;
using Sprint2.Programming.Commands;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Units
{
    public sealed class UnitAuthoring : MonoBehaviour
    {
        public bool IsFlag;
        private sealed class Baker : Baker<UnitAuthoring>
        {
            public override void Bake(UnitAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent(entity, new UnitState { Attached = true });
                AddComponent<UnitMotion>(entity);
                AddComponent(entity, new PlayerColor { Value = new float4(1) });
                if (authoring.IsFlag)
                    AddComponent<FlagState>(entity);
                else
                {
                    AddComponent<UnitProgram>(entity);
                    AddComponent<ProgramExecution>(entity);
                    AddBuffer<ProgramInstruction>(entity);
                    AddBuffer<ProgramVariable>(entity);
                    AddBuffer<ProgramStack>(entity);
                    AddBuffer<ProgramListItem>(entity);
                    AddBuffer<ProgramLoop>(entity);
                }
            }
        }
    }
}
