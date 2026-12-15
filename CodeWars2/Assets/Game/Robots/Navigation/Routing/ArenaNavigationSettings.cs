using UnityEngine.AI;

namespace Sprint2.Robots.Navigation
{
    public static class ArenaNavigationSettings
    {
        internal const float AgentRadius = 1.3f;
        internal const float VoxelSize = 0.08f;

        public static NavMeshBuildSettings Create()
        {
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = AgentRadius;
            settings.agentHeight = 1;
            settings.agentClimb = 0.05f;
            settings.agentSlope = 45;
            settings.overrideVoxelSize = true;
            settings.voxelSize = VoxelSize;
            settings.minRegionArea = 0.1f;
            return settings;
        }
    }
}
