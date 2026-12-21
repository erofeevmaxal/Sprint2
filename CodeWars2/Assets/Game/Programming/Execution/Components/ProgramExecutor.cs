using Unity.Entities;

namespace Sprint2.Programming.Execution
{
    public struct ProgramExecutor : IComponentData
    {
        public Entity Robot;
        public int Player;
        public int ProgramSlot;
        public UnityEngine.Hash128 ProgramVersion;

        internal bool NeedsUpdate(int player, int slot, UnityEngine.Hash128 version) =>
            Player == player && ProgramSlot == slot && ProgramVersion != version;
    }
}
