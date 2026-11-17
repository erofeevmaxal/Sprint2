using UnityEngine.AI;

namespace Sprint2.Robots.Navigation
{
    public static class ArenaNavigationSettings
    {
        public static NavMeshBuildSettings Create()
        {
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = 0.65f;
            settings.agentHeight = 1;
            settings.agentClimb = 0.05f;
            settings.agentSlope = 45;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.08f;
            settings.minRegionArea = 0.1f;
            return settings;
        }
    }
}
