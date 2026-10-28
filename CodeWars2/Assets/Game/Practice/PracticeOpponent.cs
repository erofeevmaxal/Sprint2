using Unity.Entities;

namespace Sprint2.Practice
{
    public struct PracticeOpponent : IComponentData
    {
        public const int PlayerId = -1;
        public bool Enabled;
    }
}
