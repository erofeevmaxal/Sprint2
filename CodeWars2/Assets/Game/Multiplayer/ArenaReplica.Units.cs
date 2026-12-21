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
            using var entities = units.ToEntityArray(Allocator.Temp);
            w.Write(entities.Length);
            foreach (var e in entities)
            {
                w.Put(Get<RobotIdentity>(e));
                w.Put(Get<RobotAttack>(e));
                w.Put(Get<LocalTransform>(e));
                w.Put(Get<CombatHealth>(e));
                var executor = Get<ProgramExecutor>(e);
                w.Write(executor.ProgramSlot);
                w.Put(executor.ProgramVersion);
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
                    manager.SetComponentData(e, pose);
                }
                attack.ShieldUntil += offset;
                attack.BlockedAt += offset;
                attack.StunnedUntil += offset;
                manager.SetComponentData(e, attack);
                incoming.Poses[e] = pose;
                ReadHealth(r, e);
                var executor = Get<ProgramExecutor>(e);
                executor.ProgramSlot = r.ReadInt32();
                executor.ProgramVersion = r.Take<UnityEngine.Hash128>();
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

        private readonly List<long> shotIds = new();

        private void WriteBullets(BinaryWriter w)
        {
            using var poses = projectiles.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var teams = projectiles.ToComponentDataArray<ColorAffiliation>(Allocator.Temp);
            using var effects = projectiles.ToEntityArray(Allocator.Temp);
            shotIds.Clear();
            w.Write(poses.Length);
            for (int i = 0; i < poses.Length; i++)
            {
                w.Put(poses[i]);
                w.Put(teams[i]);
                shotIds.Add(((long)effects[i].Version << 32) | (uint)effects[i].Index);
            }
        }

        private void ReadBullets(BinaryReader r)
        {
            int count = r.ReadInt32();
            for (int i = 0; i < count; i++)
                incoming.Bullets.Add((r.Take<LocalTransform>(), r.Take<ColorAffiliation>()));
        }

        private void ReadShotIds(BinaryReader r)
        {
            // Older hosts end the snapshot after splashes. Never match shots by query order.
            if (incoming.Bullets.Count == 0 || r.BaseStream.ReadByte() == -1) return;
            foreach (var bullet in incoming.Bullets)
            {
                long id = r.ReadInt64();
                incoming.BulletIds.Add(id);
                incoming.BulletPoses.Add(id, bullet.Pose);
            }
        }
    }
}
