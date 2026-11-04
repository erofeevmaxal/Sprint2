using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects.Paint;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Paint
{
    public sealed class PaintBarView : MonoBehaviour
    {
        public int ObjectId;
        public Transform Fill;
        public TextMesh Label;

        private void LateUpdate()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(SpawnPoint));
            using var points = query.ToComponentDataArray<SpawnPoint>(Allocator.Temp);
            foreach (var point in points)
            {
                if (point.ObjectId != ObjectId || !manager.HasComponent<PaintSource>(point.SpawnedEntity)) continue;
                var source = manager.GetComponentData<PaintSource>(point.SpawnedEntity);
                float fraction = source.Capacity > 0 ? source.Amount / source.Capacity : 0;
                Fill.localScale = new Vector3(fraction, 1, 1);
                Label.text = $"{Mathf.FloorToInt(source.Amount)} / {Mathf.FloorToInt(source.Capacity)}";
                return;
            }
        }
    }
}
