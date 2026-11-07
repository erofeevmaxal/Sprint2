using Unity.Entities;

namespace Sprint2.Match
{
    public struct LocalMatchSettings : IComponentData
    {
        public int Player;
        public bool OpponentStartsReady;
    }
}
