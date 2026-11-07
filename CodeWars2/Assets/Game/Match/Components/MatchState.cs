using Unity.Entities;

namespace Sprint2.Match
{
    public struct MatchState : IComponentData
    {
        public bool Solo;
        public int LocalPlayer;
        public bool PlayerOneReady;
        public bool PlayerTwoReady;
        public bool Running;
        public bool Finished;
        public float RequestCooldownSeconds;
    }
}
