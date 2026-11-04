using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Arena.Zones
{
    [ExecuteAlways]
    [RequireComponent(typeof(SpawnPointAuthoring))]
    public sealed class BuildingZoneAuthoring : MonoBehaviour
    {
        public ArenaZoneConfig Config;
        public MeshFilter Border;
        public bool SnapToGrid = true;

        private void OnValidate() => Update();

        private void Update()
        {
            if (Application.isPlaying || Config == null) return;

            int size = Config.SideCells;
            var position = transform.position;
            var minimum = ZoneBounds.Minimum(new float2(position.x, position.y), size);
            var snappedPosition = new Vector3(minimum.x + size * 0.5f, minimum.y + size * 0.5f, position.z);
            if (SnapToGrid && position != snappedPosition) transform.position = snappedPosition;

            if (Border == null) return;

            var center = new Vector3(minimum.x + size * 0.5f, minimum.y + size * 0.5f, -0.15f);
            var scale = transform.lossyScale;
            var localPosition = transform.InverseTransformPoint(center);
            var localRotation = Quaternion.Inverse(transform.rotation);
            var localScale = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
            if (Border.sharedMesh != Config.BorderMesh) Border.sharedMesh = Config.BorderMesh;
            if (Border.transform.localPosition != localPosition) Border.transform.localPosition = localPosition;
            if (Border.transform.localRotation != localRotation) Border.transform.localRotation = localRotation;
            if (Border.transform.localScale != localScale) Border.transform.localScale = localScale;
        }

        private sealed class ZoneBaker : Baker<BuildingZoneAuthoring>
        {
            public override void Bake(BuildingZoneAuthoring authoring)
            {
                if (authoring.Config == null) return;

                DependsOn(authoring.Config);
                var position = GetComponent<Transform>().position;
                int size = authoring.Config.SideCells;
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new BuildingZone
                {
                    Minimum = ZoneBounds.Minimum(new float2(position.x, position.y), size),
                    SideCells = size
                });
                if (authoring.Config.AlwaysOwnColor)
                    AddComponent<PermanentZoneColor>(GetEntity(TransformUsageFlags.Dynamic));
            }
        }
    }
}
