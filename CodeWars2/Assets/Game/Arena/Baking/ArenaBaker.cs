using Unity.Entities;

namespace Sprint2.Arena
{
    public sealed class ArenaBaker : Baker<ArenaAuthoring>
    {
        public override void Bake(ArenaAuthoring authoring)
        {
            var definition = authoring.Definition;
            DependsOn(definition);

            var entity = GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new ArenaSettings { CellSize = definition.CellSize });

            var outline = AddBuffer<ArenaOutlinePoint>(entity);
            foreach (var point in definition.Outline)
                outline.Add(new ArenaOutlinePoint { Position = point });

            var walls = AddBuffer<ArenaWall>(entity);
            foreach (var wall in definition.Walls)
            {
                walls.Add(new ArenaWall
                {
                    Start = wall.A,
                    End = wall.B,
                    Radius = wall.Radius
                });
            }
        }
    }
}
