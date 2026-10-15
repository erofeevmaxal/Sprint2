using Unity.Mathematics;

namespace Sprint2.Programming.Commands
{
    public static class TurnCommand
    {
        public static quaternion Target(quaternion rotation, bool right) =>
            math.mul(rotation, quaternion.RotateY(math.radians(right ? 90 : -90)));
        
    }
}
