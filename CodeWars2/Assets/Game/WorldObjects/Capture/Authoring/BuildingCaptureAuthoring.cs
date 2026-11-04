using Unity.Entities;
using UnityEngine;

namespace Sprint2.WorldObjects.Capture
{
    [RequireComponent(typeof(WorldObjectAuthoring))]
    public sealed class BuildingCaptureAuthoring : MonoBehaviour
    {
        public BuildingCaptureConfig Config;

        private sealed class CaptureBaker : Baker<BuildingCaptureAuthoring>
        {
            public override void Bake(BuildingCaptureAuthoring authoring)
            {
                if (authoring.Config == null) return;
                if (GetComponent<WorldObjectAuthoring>().Type == WorldObjectType.PlayerBase) return;

                DependsOn(authoring.Config);
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new BuildingCaptureThreshold
                {
                    RequiredPercent = authoring.Config.RequiredPercent
                });
            }
        }
    }
}
