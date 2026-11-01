using Sprint2.Programming.Model.Commands;
using Unity.Entities;

namespace Sprint2.Robots
{
    public struct MoveIntent : IComponentData, IEnableableComponent
    {
        public MoveLimit Limit;
        public float Amount;
    }
}
