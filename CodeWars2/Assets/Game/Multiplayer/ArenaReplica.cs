using System;
using System.Collections.Generic;
using System.IO;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace Sprint2.Multiplayer
{
    internal sealed partial class ArenaReplica
    {
        private readonly World world;
        private readonly EntityManager manager;
        private readonly Entity match;
        private readonly Entity[] cells;
        private readonly byte[] owners;
        private readonly SortedDictionary<int, Entity> objects = new();
        private readonly ProgramExecutorSystem runner;
        private readonly Entity bulletPrefab, splashPrefab;
        private double offset;

        internal ArenaReplica(World world, Entity match)
        {
            this.world = world;
            manager = world.EntityManager;
            this.match = match;
            runner = world.GetExistingSystemManaged<ProgramExecutorSystem>();
            var prefab = manager.GetBuffer<RobotRosterEntry>(match)[0].Prefab;
            bulletPrefab = Get<RobotWeapon>(prefab).BulletPrefab;
            splashPrefab = Get<PaintProjectile>(bulletPrefab).SplashPrefab;

            using var field = manager.CreateEntityQuery(typeof(ArenaCell), typeof(CellOwner));
            using var tiles = field.ToEntityArray(Allocator.Temp);
            cells = tiles.ToArray();
            owners = new byte[cells.Length];
            Array.Sort(cells, (a, b) =>
            {
                var x = Get<ArenaCell>(a).Coordinate;
                var y = Get<ArenaCell>(b).Coordinate;
                return x.y == y.y ? x.x.CompareTo(y.x) : x.y.CompareTo(y.y);
            });

            using var query = manager.CreateEntityQuery(typeof(ObjectReferenceId), typeof(LocalTransform));
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var e in entities)
            {
                int id = Get<ObjectReferenceId>(e).Value;
                if (id > 0 && !manager.HasComponent<RobotIdentity>(e)) objects.Add(id, e);
            }
        }

        private T Get<T>(Entity e) where T : unmanaged, IComponentData => manager.GetComponentData<T>(e);

        internal void Write(BinaryWriter w)
        {
            w.Write(world.Time.ElapsedTime);
            w.Put(Get<MatchState>(match));
            w.Put(Get<RoundClock>(match));
            w.Put(Get<RoundResult>(match));
            w.Put(Get<ArenaEvents>(match));
            w.Write(runner.DeathSignals.Count);
            foreach (var pulse in runner.DeathSignals) w.Put(pulse);
            foreach (var player in manager.GetBuffer<PlayerDeployment>(match)) w.Put(player);
            for (int i = 0; i < 6; i++) w.Write(runner.SignalOn(1, (SignalColor)i));

            w.Write(cells.Length);
            for (int i = 0; i < cells.Length; i++) owners[i] = (byte)Get<CellOwner>(cells[i]).Value;
            w.Write(owners);
            w.Write(objects.Count);
            foreach (var (id, e) in objects)
            {
                w.Write(id);
                w.Put(Get<LocalTransform>(e));
                if (manager.HasComponent<WallPaint>(e)) w.Put(Get<WallPaint>(e));
                if (manager.HasComponent<CombatHealth>(e)) w.Put(Get<CombatHealth>(e));
            }

            WriteRobots(w);
            WriteEffects<PaintProjectile>(w);
            WriteEffects<PaintSplash>(w);
        }

        internal void ReadClock(BinaryReader r)
        {
            var clock = r.Take<RoundClock>();
            manager.SetComponentData(match, clock);
            world.GetExistingSystemManaged<Composition.RobotSimulationGroup>().PausedSeconds = clock.Coding.Paused;
        }

        internal void Read(BinaryReader r)
        {
            offset = world.Time.ElapsedTime - r.ReadDouble();
            var state = r.Take<MatchState>();
            if (state.RoundNumber != Get<MatchState>(match).RoundNumber) ClearRobots();
            manager.SetComponentData(match, state);
            ReadClock(r);
            manager.SetComponentData(match, r.Take<RoundResult>());
            var events = r.Take<ArenaEvents>();
            runner.DeathSignals.Clear();
            int pulses = r.ReadInt32();
            for (int i = 0; i < pulses; i++)
            {
                var pulse = r.Take<ProgramExecutorSystem.DeathSignal>();
                pulse.SentAt += offset;
                runner.DeathSignals.Add(pulse);
            }
            var players = manager.GetBuffer<PlayerDeployment>(match);
            for (int i = 0; i < players.Length; i++) players[i] = r.Take<PlayerDeployment>();
            for (int i = 0; i < 6; i++)
            {
                bool on = r.ReadBoolean();
                if (runner.SignalOn(1, (SignalColor)i) != on) runner.SetSignal(1, (SignalColor)i, on);
            }

            if (r.ReadInt32() != cells.Length) throw new InvalidDataException();
            int filled = 0;
            while (filled < owners.Length)
            {
                int count = r.Read(owners, filled, owners.Length - filled);
                if (count == 0) throw new EndOfStreamException();
                filled += count;
            }
            for (int i = 0; i < cells.Length; i++)
            {
                var cell = cells[i];
                var owner = (TerritoryOwner)owners[i];
                if (Get<CellOwner>(cell).Value != owner) manager.SetComponentData(cell, new CellOwner { Value = owner });
            }
            if (r.ReadInt32() != objects.Count) throw new InvalidDataException();
            foreach (var (id, e) in objects)
            {
                if (r.ReadInt32() != id) throw new InvalidDataException();
                var pose = r.Take<LocalTransform>();
                manager.SetComponentData(e, pose);
                if (manager.HasBuffer<WallShapeTriangle>(e))
                    WallGeometrySystem.UpdateFootprint(pose, manager.GetBuffer<WallShapeTriangle>(e, true),
                        manager.GetBuffer<Arena.ArenaWallTriangle>(e));
                if (manager.HasComponent<WallPaint>(e))
                {
                    var paint = r.Take<WallPaint>();
                    manager.SetComponentData(e, paint);
                    manager.SetComponentData(e, new ColorAffiliation { Color = paint.Color });
                }
                if (manager.HasComponent<CombatHealth>(e)) ReadHealth(r, e);
            }

            ReadRobots(r);
            ReadEffects(r, bullets, bulletPrefab, false);
            ReadEffects(r, splashes, splashPrefab, true);
            manager.SetComponentData(match, events);
        }

        private void ReadHealth(BinaryReader r, Entity entity)
        {
            var health = r.Take<CombatHealth>();
            health.HitAt += offset;
            health.HealedAt += offset;
            manager.SetComponentData(entity, health);
        }
    }
}
