using Unity.Entities;
using UnityEngine;
using Sprint2.WorldObjects;

namespace Sprint2.Equipment
{
    [RequireComponent(typeof(SpriteRenderer), typeof(WorldObjectAuthoring))]
    public sealed class ModulePickupAuthoring : MonoBehaviour
    {
        public ModuleKind Kind;
        [Min(0.01f)] public float Radius = 0.8f;

        private sealed class PickupBaker : Baker<ModulePickupAuthoring>
        {
            public override void Bake(ModulePickupAuthoring authoring)
            {
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new ModulePickup
                {
                    Kind = authoring.Kind,
                    Radius = authoring.Radius
                });
            }
        }
    }
}
