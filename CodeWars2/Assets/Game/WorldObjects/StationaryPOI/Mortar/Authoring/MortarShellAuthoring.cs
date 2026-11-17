using Sprint2.Affiliation;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.WorldObjects.Mortar
{
    public sealed class MortarShellAuthoring : MonoBehaviour
    {
        private sealed class ShellBaker : Baker<MortarShellAuthoring>
        {
            public override void Bake(MortarShellAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent<MortarShell>(entity);
                AddComponent<ColorAffiliation>(entity);
            }
        }
    }
}
