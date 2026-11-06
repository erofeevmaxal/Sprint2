using System.Collections.Generic;
using Sprint2.Arena.Cells;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Arena
{
    [RequireComponent(typeof(MeshFilter))]
    public sealed class ArenaCellsView : MonoBehaviour
    {
        public CellVisual[] Cells;
        [Range(0, 1)] public float PaintOpacity = 0.9f;

        private readonly Dictionary<Vector2Int, int> indices = new Dictionary<Vector2Int, int>();
        private World world;
        private EntityQuery query;
        private Mesh mesh;
        private Color32[] colors;
        private TerritoryOwner[] owners;
        private float appliedOpacity;

        private void Awake()
        {
            mesh = GetComponent<MeshFilter>().mesh;
            colors = new Color32[mesh.vertexCount];
            owners = new TerritoryOwner[Cells.Length];
            for (int i = 0; i < Cells.Length; i++) indices.Add(Cells[i].Coordinate, i);
        }

        private void LateUpdate()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return;
            if (world != current)
            {
                Disconnect();
                world = current;
                query = world.EntityManager.CreateEntityQuery(typeof(ArenaCell), typeof(CellOwner));
            }

            bool opacityChanged = appliedOpacity != PaintOpacity;
            appliedOpacity = PaintOpacity;
            bool changed = false;
            using var cells = query.ToComponentDataArray<ArenaCell>(Allocator.Temp);
            using var ownership = query.ToComponentDataArray<CellOwner>(Allocator.Temp);
            for (int i = 0; i < cells.Length; i++)
            {
                var coordinate = cells[i].Coordinate;
                if (!indices.TryGetValue(new Vector2Int(coordinate.x, coordinate.y), out int index)) continue;
                var owner = ownership[i].Value;
                if (!opacityChanged && owners[index] == owner) continue;

                owners[index] = owner;
                var visual = Cells[index];
                Color tint = TerritoryPalette.Color(owner);
                if (owner != TerritoryOwner.Neutral) tint.a = PaintOpacity;
                Color32 color = tint;
                for (int vertex = visual.FirstVertex; vertex < visual.FirstVertex + visual.VertexCount; vertex++)
                    colors[vertex] = color;
                changed = true;
            }
            if (changed) mesh.colors32 = colors;
        }

        private void OnDestroy()
        {
            Disconnect();
            if (mesh != null) Destroy(mesh);
        }

        private void Disconnect()
        {
            if (world != null && world.IsCreated) query.Dispose();
            world = null;
            if (owners == null) return;
            System.Array.Clear(owners, 0, owners.Length);
            System.Array.Clear(colors, 0, colors.Length);
            mesh.colors32 = colors;
        }
    }
}
