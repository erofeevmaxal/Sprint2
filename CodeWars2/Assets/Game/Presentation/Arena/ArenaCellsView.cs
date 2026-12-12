using System.Collections.Generic;
using Sprint2.Arena.Cells;
using Sprint2.Robots;
using Unity.Mathematics;
using Unity.Transforms;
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
        private EntityQuery robots;
        internal TerritoryOwner Deploying;
        private TerritoryOwner previousSide;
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
                robots = world.EntityManager.CreateEntityQuery(typeof(RobotIdentity), typeof(LocalTransform));
            }

            bool preview = Deploying != TerritoryOwner.Neutral;
            bool redraw = preview || previousSide != Deploying || appliedOpacity != PaintOpacity;
            previousSide = Deploying;
            using var poses = preview ? robots.ToComponentDataArray<LocalTransform>(Allocator.Temp) : default;
            appliedOpacity = PaintOpacity;
            bool changed = false;
            using var cells = query.ToComponentDataArray<ArenaCell>(Allocator.Temp);
            using var ownership = query.ToComponentDataArray<CellOwner>(Allocator.Temp);
            for (int i = 0; i < cells.Length; i++)
            {
                var coordinate = cells[i].Coordinate;
                if (!indices.TryGetValue(new Vector2Int(coordinate.x, coordinate.y), out int index)) continue;
                var owner = cells[i].OccupiedByWall ? TerritoryOwner.Neutral : ownership[i].Value;
                if (!redraw && owners[index] == owner) continue;

                owners[index] = owner;
                var visual = Cells[index];
                Color tint = TerritoryPalette.Color(owner);
                if (owner != TerritoryOwner.Neutral) tint.a = PaintOpacity;
                if (preview && owner != TerritoryOwner.Neutral)
                {
                    bool allowed = owner == Deploying && !cells[i].Blocked;
                    if (allowed)
                    {
                        var center = CellCoordinates.Center(coordinate);
                        foreach (var pose in poses)
                            if (math.distancesq(pose.Position.xy, center) < Match.DeploymentSystem.ClearanceSquared)
                            {
                                allowed = false;
                                break;
                            }
                    }
                    tint = allowed ? Color.Lerp(tint, new Color(0.7f, 1, 0.85f), 0.42f)
                        : Color.Lerp(tint, new Color(0.04f, 0.07f, 0.15f), 0.55f);
                }
                System.Array.Fill(colors, (Color32)tint, visual.FirstVertex, visual.VertexCount);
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
            if (world != null && world.IsCreated)
            {
                query.Dispose();
                robots.Dispose();
            }
            world = null;
            if (owners == null) return;
            System.Array.Clear(owners, 0, owners.Length);
            System.Array.Clear(colors, 0, colors.Length);
            mesh.colors32 = colors;
        }
    }
}
