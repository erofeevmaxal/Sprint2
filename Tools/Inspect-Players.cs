// Read-only snapshot. Run through Unity CLI eval_file during Play Mode.

var result = new System.Collections.Generic.List<object>();
foreach (var world in Unity.Entities.World.All)
{
    using var query = world.EntityManager.CreateEntityQuery(
        typeof(Sprint2.Players.SquarePatrol), typeof(Unity.NetCode.GhostOwner), typeof(Unity.Transforms.LocalTransform));
    using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
    foreach (var entity in entities)
    {
        var position = world.EntityManager.GetComponentData<Unity.Transforms.LocalTransform>(entity).Position;
        result.Add(new
        {
            world = world.Name,
            owner = world.EntityManager.GetComponentData<Unity.NetCode.GhostOwner>(entity).NetworkId,
            slot = world.EntityManager.GetComponentData<Sprint2.Players.SquarePatrol>(entity).Slot,
            x = position.x,
            y = position.y,
            z = position.z
        });
    }
}
return result;

