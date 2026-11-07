using Unity.Entities;

namespace Sprint2.Equipment
{
    public struct RobotEquipment : IComponentData
    {
        public ModuleKind Kind;
        public float UntilPaint;
        public Entity Pickup;
        public bool AutoPickupDisabled;
    }
}
