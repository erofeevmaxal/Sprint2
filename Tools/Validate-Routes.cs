// Run through: unity command eval_file --file ../Tools/Validate-Routes.cs --project-path ./CodeWars2

const float step = 1.15f;
const float side = step * 2f;
int samples = 0;
for (int slot = 0; slot < Sprint2.Board.BoardLayout.Capacity; slot++)
{
    Unity.Mathematics.float3 origin = Sprint2.Board.BoardLayout.Origin(slot, step);
    var corners = new[] { origin, origin + new Unity.Mathematics.float3(side, 0, 0),
        origin + new Unity.Mathematics.float3(side, 0, side), origin + new Unity.Mathematics.float3(0, 0, side), origin };
    for (int corner = 0; corner < corners.Length; corner++)
        if (Unity.Mathematics.math.distance(Sprint2.Players.SquareRoute.Position(origin, side, side * corner), corners[corner]) > 0.0001f)
            throw new System.Exception("Incorrect corner or wrap for slot " + slot);

    for (int i = 0; i < 1000; i++)
    {
        float distance = i * 0.071f;
        Unity.Mathematics.float3 position = Sprint2.Players.SquareRoute.Position(origin, side, distance);
        Unity.Mathematics.float3 local = position - origin;
        bool onEdge = Unity.Mathematics.math.min(Unity.Mathematics.math.min(Unity.Mathematics.math.abs(local.x), Unity.Mathematics.math.abs(local.x - side)),
            Unity.Mathematics.math.min(Unity.Mathematics.math.abs(local.z), Unity.Mathematics.math.abs(local.z - side))) < 0.0001f;
        if (!onEdge || local.x < -0.0001f || local.z < -0.0001f ||
            local.x > side + 0.0001f || local.z > side + 0.0001f)
            throw new System.Exception("Route left the perimeter for slot " + slot);
        if (Unity.Mathematics.math.distance(position, Sprint2.Players.SquareRoute.Position(origin, side, distance + side * 4)) > 0.0001f)
            throw new System.Exception("Route is not periodic");
        samples++;
    }
}

return "PASS: 16 slots, 80 corners/wraps, " + samples + " perimeter and periodicity samples.";

