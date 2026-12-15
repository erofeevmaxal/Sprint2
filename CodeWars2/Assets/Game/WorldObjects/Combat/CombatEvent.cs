using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Combat
{
    // Captured before destruction so a death can still be filtered by team, entity and range.
    public struct CombatEvent : IBufferElementData
    {
        public Entity Subject;
        public float2 Position;
        public int Player;
        public bool Died;
    }
}
