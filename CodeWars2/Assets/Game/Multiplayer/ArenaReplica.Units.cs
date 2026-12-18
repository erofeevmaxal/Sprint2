using System.Collections.Generic;
using System.IO;
using Sprint2.Affiliation;
using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace Sprint2.Multiplayer
{
    internal sealed partial class ArenaReplica
    {
        private readonly Dictionary<(int, int), Entity> robots = new();
        private readonly HashSet<(int, int)> stale = new();
        private readonly List<Entity> bullets = new(), splashes = new();

        private void WriteRobots(BinaryWriter w)
        {
            using var query = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(RobotAttack));
            using var units = query.ToEntityArray(Allocator.Temp);
            w.Write(units.Length);
            foreach (var e in units)
            {
                w.Put(Get<RobotIdentity>(e));
                w.Put(Get<RobotAttack>(e));
                w.Put(Get<LocalTransform>(e));
                w.Put(Get<CombatHealth>(e));
                w.Write(Get<ProgramExecutor>(e).ProgramSlot);
                var execution = manager.GetComponentObject<ProgramExecution>(e);
                w.Write(execution.LostAt);
                w.Write(execution.SignalSequence);
                w.Write(execution.AssignmentSequence);
                w.Write((int)execution.SentColor);
                w.Write(execution.SentOff);
            }
        }

        private void ClearRobots()
        {
            foreach (var e in robots.Values) manager.DestroyEntity(e);
            robots.Clear();
        }

        private void ReadRobots(BinaryReader r)
        {
            stale.Clear();
            stale.UnionWith(robots.Keys);
            int count = r.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                var identity = r.Take<RobotIdentity>();
                var attack = r.Take<RobotAttack>();
                var pose = r.Take<LocalTransform>();
                var key = (identity.Player, identity.Slot);
                stale.Remove(key);
                if (!robots.TryGetValue(key, out var e))
                {
                    var prefab = manager.GetBuffer<RobotRosterEntry>(match)[(int)attack.Kind].Prefab;
                    e = world.GetExistingSystemManaged<DeploymentSystem>().CreateRobot(prefab,
                        identity.Player, identity.Slot, pose.Position.xy, 0);
                    robots.Add(key, e);
                }
                attack.ShieldUntil += offset;
                attack.BlockedAt += offset;
                attack.StunnedUntil += offset;
                attack.ReboundUntil += offset;
                manager.SetComponentData(e, attack);
                manager.SetComponentData(e, pose);
                ReadHealth(r, e);
                var executor = Get<ProgramExecutor>(e);
                executor.ProgramSlot = r.ReadInt32();
                manager.SetComponentData(e, executor);
                var execution = manager.GetComponentObject<ProgramExecution>(e);
                double lost = r.ReadDouble();
                if (double.IsNegativeInfinity(lost) || double.IsNegativeInfinity(execution.LostAt))
                    execution.LostAt = lost + offset;
                execution.SignalSequence = r.ReadUInt32();
                execution.AssignmentSequence = r.ReadUInt32();
                execution.SentColor = (SignalColor)r.ReadInt32();
                execution.SentOff = r.ReadBoolean();
            }
            foreach (var key in stale)
            {
                manager.DestroyEntity(robots[key]);
                robots.Remove(key);
            }
        }

        private void WriteEffects<T>(BinaryWriter w) where T : unmanaged, IComponentData
        {
            using var query = manager.CreateEntityQuery(typeof(T), typeof(LocalTransform), typeof(ColorAffiliation));
            using var effects = query.ToEntityArray(Allocator.Temp);
            w.Write(effects.Length);
            foreach (var e in effects)
            {
                w.Put(Get<LocalTransform>(e));
                w.Put(Get<ColorAffiliation>(e));
            }
        }

        private void ReadEffects(BinaryReader r, List<Entity> pool, Entity prefab, bool splash)
        {
            int count = r.ReadInt32();
            while (pool.Count > count)
            {
                manager.DestroyEntity(pool[^1]);
                pool.RemoveAt(pool.Count - 1);
            }
            for (int i = 0; i < count; i++)
            {
                if (i == pool.Count)
                {
                    var e = manager.Instantiate(prefab);
                    if (splash) manager.AddComponent<ColorAffiliation>(e);
                    pool.Add(e);
                }
                manager.SetComponentData(pool[i], r.Take<LocalTransform>());
                manager.SetComponentData(pool[i], r.Take<ColorAffiliation>());
            }
        }
    }
}
