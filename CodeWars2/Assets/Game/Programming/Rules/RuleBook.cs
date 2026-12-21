using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    [Serializable]
    public class RuleBook
    {
        public List<RuleProgram> Programs = new();
        public List<Waypoint> Points = new();
        public int NextId = 1;

        [SerializeField] private int[] cardPrograms;

        internal int CardProgram(int kind)
        {
            if (kind >= (cardPrograms?.Length ?? 0)) return -1;
            int slot = cardPrograms[kind] - 1;
            return slot < Programs.Count ? slot : -1;
        }

        internal void SetCardProgram(int kind, int slot)
        {
            if (kind >= (cardPrograms?.Length ?? 0)) Array.Resize(ref cardPrograms, kind + 1);
            cardPrograms[kind] = slot + 1;
        }

        internal void RemoveProgram(int slot)
        {
            if (this is PracticeRuleBook squad) squad.ForgetSlot(slot);
            Programs.RemoveAt(slot);
            for (int i = 0; i < (cardPrograms?.Length ?? 0); i++)
            {
                if (cardPrograms[i] == slot + 1) cardPrograms[i] = 0;
                else if (cardPrograms[i] > slot + 1) cardPrograms[i]--;
            }
        }

        public RuleProgram Add()
        {
            var program = new RuleProgram { Name = $"Программа {Programs.Count + 1}" };
            Programs.Add(program);
            return program;
        }

        internal void AddStarters()
        {
            Add().Name = "Пустая программа";
            var shooter = Add();
            shooter.Name = "Стрелять";
            shooter.Lines.Add(new RuleLine { Test = new RuleBlock(BlockKind.Always),
                Actions = { new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Forward } } });
            var patrol = Add();
            patrol.Name = "Обход";
            patrol.Lines.Add(new RuleLine { Test = new RuleBlock(BlockKind.Always),
                Actions = { new RuleBlock(BlockKind.Explore) { Area = ExploreArea.Own } } });
        }

        public Waypoint Place(Vector2 at, int objectId = 0)
        {
            string letters = objectId != 0 ? "XYZ" : "АБВГДЕЖЗИКЛМНОПРСТУФХЦЧШЭЮЯ";
            int index = 0;
            string name;
            do
            {
                name = index < letters.Length ? letters[index].ToString() : objectId == 0 ? (index + 1).ToString() : $"X{index - 2}";
                index++;
            } while (Points.Exists(point => point.Name == name));

            var mark = new Waypoint { Id = NextId++, Name = name, Position = at, ObjectId = objectId };
            Points.Add(mark);
            return mark;
        }

        public Waypoint AddPath(List<RouteVertex> vertices)
        {
            int number = 1;
            while (Points.Exists(p => p.Name == $"П{number}")) number++;
            var path = new Waypoint { Id = NextId++, Name = $"П{number}", Vertices = vertices };
            Points.Add(path);
            return path;
        }

        internal Waypoint DefaultMarker => Points.Find(p => !p.IsPath && !p.IsObject) ?? Points.Find(p => p.IsObject);

        internal bool ValidPath(Waypoint path) => path.IsPath && path.Vertices.Count >= 2 &&
            path.Vertices.TrueForAll(v => v.Marker == 0 || Find(v.Marker) is { IsPath: false });

        public Waypoint Find(int id)
        {
            foreach (var point in Points)
                if (point.Id == id) return point;
            return null;
        }
    }

    [Serializable]
    public sealed class Waypoint
    {
        public int Id;
        public string Name;
        public Vector2 Position;
        public int ObjectId;
        public List<RouteVertex> Vertices;
        public bool IsObject => ObjectId != 0;
        // Deployment IDs describe reusable slots. Only the bound entity identifies this robot.
        public bool IsRobot => ObjectId is >= 10000 and < 20000;
        public bool IsPath => Vertices is { Count: > 0 };
        [NonSerialized] internal Unity.Entities.Entity Bound;
    }

    [Serializable]
    public struct RouteVertex
    {
        public Vector2 Position;
        public int Marker;
    }

    [Serializable]
    public sealed class RuleProgram : ISerializationCallbackReceiver
    {
        public string Name;
        public List<RuleLine> Lines = new();

        [SerializeField] private bool hasMovementModes;

        public void OnBeforeSerialize() => hasMovementModes = true;

        // Original drafts stored a separate patrol action and always used timed forward moves.
        public void OnAfterDeserialize()
        {
            if (hasMovementModes || Lines == null) return;
            foreach (var line in Lines)
            {
                if (line?.Actions == null) continue;
                foreach (var block in line.Actions)
                {
                    if (block?.Kind == BlockKind.Patrol)
                    {
                        block.Kind = BlockKind.Move;
                        block.Target = RuleTarget.Path;
                    }
                    else if (block?.Kind is BlockKind.Move or BlockKind.Retreat or BlockKind.Explore)
                        block.WholePath = true;
                }
            }
            hasMovementModes = true;
        }

        // Names and live map coordinates do not change the commands running on the robot.
        internal Hash128 Version => Hash128.Compute(JsonUtility.ToJson(new RuleProgram { Lines = Lines }));

        public RuleProgram Copy() => JsonUtility.FromJson<RuleProgram>(JsonUtility.ToJson(this));

        public string Error(RuleBook book)
        {
            for (int i = 0; i < Lines.Count; i++)
            {
                var line = Lines[i];
                if (line.Test.Kind == BlockKind.Empty) return $"Строка {i + 1}: выберите условие.";
                if (line.Actions.Count == 0) return $"Строка {i + 1}: добавьте действие.";
                if (!line.Test.Supported(true) || line.Actions.Exists(action => !action.Supported(false)))
                    return $"Строка {i + 1}: замените или удалите устаревший блок.";
                if (!line.Valid(book)) return $"Строка {i + 1}: проверьте объект, позицию или путь.";
            }
            return null;
        }
    }

    [Serializable]
    public sealed class RuleLine
    {
        public RuleBlock Test = new();
        public RuleBlock Second = new();
        public List<RuleBlock> Actions = new();

        public bool Paired => Second != null && Second.Kind != BlockKind.Empty;
        public RuleBlock SignalTest => Test.Kind == BlockKind.Signal ? Test :
            Paired && Second.Kind == BlockKind.Signal ? Second : null;
        public RuleBlock Predicate => Test.Kind == BlockKind.Signal && Paired ? Second : Test;

        public bool Allows(RuleBlock action, RuleTarget target, RuleBook book) =>
            action.CanTarget(target, Predicate, book, SignalTest?.SignalOff == false);

        public bool ValidAction(RuleBlock action, RuleBook book) =>
            (!Predicate.OwnDeath || action.Kind == BlockKind.SendSignal) &&
            action.Valid(book, Predicate, SignalTest?.SignalOff == false);

        public bool Valid(RuleBook book)
        {
            if (!Test.Valid(book, null)) return false;
            if (Paired && ((Test.Kind == BlockKind.Signal) == (Second.Kind == BlockKind.Signal) ||
                !Second.Valid(book, null))) return false;
            foreach (var block in Actions)
                if (!ValidAction(block, book)) return false;
            return true;
        }

        public bool Uses(int id) => Test.Uses(id) || Paired && Second.Uses(id) || Actions.Exists(a => a.Uses(id));
    }
}
