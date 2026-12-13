using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Match
{
    internal struct CourseObservation : IComponentData
    {
        public int RouteStep, ScoutedSides;
        public double RestStarted, NextShot, FirstImpactAt;
        public float FlankStartHealth;
        public float2 EnemyOrigin;
        public bool Shielded, Trail, HasScoutGoal;
        public float2 ScoutGoal;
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
