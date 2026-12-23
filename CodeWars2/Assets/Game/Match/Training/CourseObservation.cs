using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Match
{
    internal struct CourseObservation : IComponentData
    {
        public int RouteStep;
        public double RestStarted, FirstImpactAt, FirstVolleyReady;
        public float AllyHealth;
        public float2 EnemyOrigin;
    }

    // Records the practice robot's actual impacts before they change ownership on the field.
    internal struct CourseWeaponTrial : IComponentData
    {
        public double LastVolley;
        public int Rows, WidestVolley, LargestSplash;
        public int2 ImpactCell;
    }

    internal struct TrainingArmor : IComponentData
    {
        public bool Blocked;
    }
}
