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
    public sealed class RuleProgram
    {
        public string Name;
        public List<RuleLine> Lines = new();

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
        public List<RuleBlock> Actions = new();

        public bool Valid(RuleBook book)
        {
            if (!Test.Valid(book, null)) return false;
            foreach (var block in Actions)
                if (!block.Valid(book, Test)) return false;
            return true;
        }

        public bool Uses(int id) => Test.Uses(id) || Actions.Exists(a => a.Uses(id));
    }
}
