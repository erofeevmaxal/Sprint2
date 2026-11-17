using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Equipment
{
    public struct UpgradeEffects
    {
        public int ExtraBullets;
        public int ParallelLayers;
        public int SidePairs;
        public int Bounces;
        public int WallPainting;
        public int Storage;
        public int Efficiency;
        public int RemotePaint;

        public int Layers => 1 + math.min(1, ParallelLayers);
        public int Directions => 1 + 2 * math.min(2, SidePairs);
        public float ShotCost => math.pow(0.88f, Efficiency);
        public float PaintRadius => RemotePaint * 5;
        public int WallStrength => 1 << math.min(30, WallPainting);

        public static UpgradeEffects Read(EntityManager manager, Entity robot)
        {
            var result = new UpgradeEffects();
            if (!manager.HasBuffer<CollectedUpgrade>(robot)) return result;

            foreach (var upgrade in manager.GetBuffer<CollectedUpgrade>(robot, true))
            {
                switch (upgrade.Kind)
                {
                    case ModuleKind.ExtraBullet: result.ExtraBullets++; break;
                    case ModuleKind.ParallelLayer: result.ParallelLayers++; break;
                    case ModuleKind.SideSpray: result.SidePairs++; break;
                    case ModuleKind.Ricochet: result.Bounces++; break;
                    case ModuleKind.WallPainting: result.WallPainting++; break;
                    case ModuleKind.PaintStorage: result.Storage++; break;
                    case ModuleKind.PaintEfficiency: result.Efficiency++; break;
                    case ModuleKind.RemotePaint: result.RemotePaint++; break;
                }
            }
            return result;
        }
    }
}
