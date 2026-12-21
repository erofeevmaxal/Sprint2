using Unity.Entities;

namespace Sprint2.Match
{
    public struct RoundRoster : IComponentData
    {
        public Entity RobotPrefab;
        public float MaxElixir;
        public float ElixirPerSecond;
        public float CodingElixir;
        public float InitialElixir;
        public float DeploymentRotationDegreesPerSecond;
    }

    public struct RobotRosterEntry : IBufferElementData
    {
        public Entity Prefab;
        public Entity TutorialPrefab;
        public int Cost;
    }

    public struct PlayerDeployment : IBufferElementData
    {
        public float Elixir;
        public int NextSlot;
    }
}
