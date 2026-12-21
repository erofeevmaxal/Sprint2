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
        private readonly EntityQuery field, units, projectiles;
        private Entity[] cells;
        private int[] sorted;
        private byte[] owners;
        private int? fieldOrder;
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

            field = manager.CreateEntityQuery(ComponentType.ReadOnly<ArenaCell>(), ComponentType.ReadOnly<CellOwner>());
            units = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(RobotAttack));
            projectiles = manager.CreateEntityQuery(typeof(PaintProjectile), typeof(LocalTransform), typeof(ColorAffiliation));

            using var query = manager.CreateEntityQuery(typeof(ObjectReferenceId), typeof(LocalTransform));
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var e in entities)
            {
                int id = Get<ObjectReferenceId>(e).Value;
                if (id > 0 && !manager.HasComponent<RobotIdentity>(e)) objects.Add(id, e);
            }
        }

        private T Get<T>(Entity e) where T : unmanaged, IComponentData => manager.GetComponentData<T>(e);

        private void IndexCells()
        {
            // ECS chunk order is local. The wire order is always row then column.
            int order = field.GetCombinedComponentOrderVersion(false);
            if (fieldOrder == order) return;
            fieldOrder = order;
            using var tiles = field.ToEntityArray(Allocator.Temp);
            cells = tiles.ToArray();
            owners = new byte[cells.Length];
            sorted = new int[cells.Length];
            for (int i = 0; i < sorted.Length; i++) sorted[i] = i;

            using var coordinates = field.ToComponentDataArray<ArenaCell>(Allocator.Temp);
            Array.Sort(sorted, (a, b) =>
            {
                var x = coordinates[a].Coordinate;
                var y = coordinates[b].Coordinate;
                return x.y == y.y ? x.x.CompareTo(y.x) : x.y.CompareTo(y.y);
            });
        }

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

            IndexCells();
            w.Write(cells.Length);
            using var colors = field.ToComponentDataArray<CellOwner>(Allocator.Temp);
            for (int i = 0; i < cells.Length; i++) owners[i] = (byte)colors[sorted[i]].Value;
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
            WriteBullets(w);
            WriteSplashes(w);
            if (shotIds.Count == 0) return;
            w.Write((byte)1);
            foreach (long id in shotIds) w.Write(id);
        }

        private void ReadClock(BinaryReader r)
        {
            var clock = r.Take<RoundClock>();
            manager.SetComponentData(match, clock);
            world.GetExistingSystemManaged<Composition.RobotSimulationGroup>().PausedSeconds = clock.Coding.Paused;
        }

        internal void Read(BinaryReader r)
        {
            double time = r.ReadDouble();
            offset = world.Time.ElapsedTime - time;
            var state = r.Take<MatchState>();
            var previous = Get<MatchState>(match);
            bool newRound = state.RoundNumber != previous.RoundNumber;
            if (newRound) ClearRobots();
            bool wasCoding = Get<RoundClock>(match).Coding.Active;
            manager.SetComponentData(match, state);
            ReadClock(r);
            var phase = Get<RoundClock>(match).Coding;
            incoming = timeline.Push(time, world.Time.ElapsedTime,
                newRound || phase.Active || wasCoding || state.Running != previous.Running || state.Finished != previous.Finished);
            incoming.SimulationTime = time - phase.Paused;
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

            IndexCells();
            if (r.ReadInt32() != cells.Length) throw new InvalidDataException();
            int filled = 0;
            while (filled < owners.Length)
            {
                int count = r.Read(owners, filled, owners.Length - filled);
                if (count == 0) throw new EndOfStreamException();
                filled += count;
            }
            using var colors = field.ToComponentDataArray<CellOwner>(Allocator.Temp);
            for (int i = 0; i < cells.Length; i++)
            {
                int index = sorted[i];
                var owner = (TerritoryOwner)owners[i];
                if (colors[index].Value != owner) manager.SetComponentData(cells[index], new CellOwner { Value = owner });
            }
            if (r.ReadInt32() != objects.Count) throw new InvalidDataException();
            foreach (var (id, e) in objects)
            {
                if (r.ReadInt32() != id) throw new InvalidDataException();
                incoming.Poses[e] = r.Take<LocalTransform>();
                if (manager.HasComponent<WallPaint>(e))
                {
                    var paint = r.Take<WallPaint>();
                    manager.SetComponentData(e, paint);
                    manager.SetComponentData(e, new ColorAffiliation { Color = paint.Color });
                }
                if (manager.HasComponent<CombatHealth>(e)) ReadHealth(r, e);
            }

            ReadRobots(r);
            ReadBullets(r);
            ReadSplashes(r, newRound);
            ReadShotIds(r);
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
