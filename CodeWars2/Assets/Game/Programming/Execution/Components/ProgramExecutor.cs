using Unity.Entities;

namespace Sprint2.Programming.Execution
{
    public struct ProgramExecutor : IComponentData
    {
        public Entity Robot;
        public int Player;
        public int ProgramSlot;
    }
}
