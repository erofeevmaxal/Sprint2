using Unity.Entities;

namespace Sprint2.Robots
{
    public struct TurnIntent : IComponentData, IEnableableComponent
    {
        public float Degrees;
    }
}
