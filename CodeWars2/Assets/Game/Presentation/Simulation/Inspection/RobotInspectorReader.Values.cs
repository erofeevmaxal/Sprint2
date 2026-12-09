using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Unity.Entities;

namespace Sprint2.Presentation.Simulation.Inspection
{
    public sealed partial class RobotInspectorReader
    {
        private const int MaximumVariables = 12;
        private const int MaximumListItems = 6;
        private readonly List<string> variableNames = new();

        private string ReadVariables(EntityManager manager, Dictionary<string, object> variables)
        {
            if (variables.Count == 0) return "Переменные ещё не заданы.";
            variableNames.Clear();
            variableNames.AddRange(variables.Keys);
            variableNames.Sort(StringComparer.Ordinal);
            var text = new StringBuilder();
            for (int index = 0; index < Math.Min(MaximumVariables, variableNames.Count); index++)
            {
                if (index != 0) text.Append('\n');
                string name = variableNames[index];
                text.Append(ShortText(name, 40)).Append(" = ").Append(FormatValue(manager, variables[name], 0));
            }
            if (variableNames.Count > MaximumVariables)
                text.Append("\nЕщё переменных: ").Append(variableNames.Count - MaximumVariables).Append('.');
            return text.ToString();
        }

        private static string FormatValue(EntityManager manager, object value, int depth)
        {
            return value switch
            {
                null => "не задано",
                bool boolean => boolean ? "да" : "нет",
                string text => "«" + ShortText(text, 80) + "»",
                int number => number.ToString(CultureInfo.InvariantCulture),
                long number => number.ToString(CultureInfo.InvariantCulture),
                float number => Number(number),
                double number => Number(number),
                PositionValue position => Position(position),
                ObjectToken token => ObjectName(token.Id),
                MapReference reference => ReferenceName(reference),
                Entity entity => EntityName(manager, entity),
                TeamColor color => color switch { TeamColor.Blue => "синие", TeamColor.Red => "красные", _ => "нейтральные" },
                ObjectKind kind => kind switch { ObjectKind.Robot => "робот", ObjectKind.Wall => "стена", ObjectKind.Upgrade => "усилитель", _ => "строение" },
                BuildingKind kind => BuildingName(kind),
                AbilityKind ability => AbilityName(ability),
                IList list when depth < 2 => ListValue(manager, list, depth + 1),
                _ => "…"
            };
        }

        private static string ListValue(EntityManager manager, IList values, int depth)
        {
            var text = new StringBuilder("[");
            for (int index = 0; index < Math.Min(MaximumListItems, values.Count); index++)
            {
                if (index != 0) text.Append(", ");
                text.Append(ShortText(FormatValue(manager, values[index], depth), 48));
            }
            if (values.Count > MaximumListItems) text.Append(", … ещё ").Append(values.Count - MaximumListItems);
            return text.Append(']').ToString();
        }

        private static string ReferenceName(MapReference reference) => reference.Kind switch
        {
            MapReferenceKind.Object => ObjectName(reference.Id),
            MapReferenceKind.Zone => "Область объекта №" + reference.Id,
            MapReferenceKind.Point => Position(reference.Minimum),
            MapReferenceKind.Rectangle => Position(reference.Minimum) + " — " + Position(reference.Maximum),
            _ => "не выбрано"
        };

        private static string EntityName(EntityManager manager, Entity entity)
        {
            if (entity == Entity.Null || !manager.Exists(entity)) return "объект не найден";
            if (manager.HasComponent<RobotIdentity>(entity))
                return "Робот " + (manager.GetComponentData<RobotIdentity>(entity).Slot + 1);
            if (!manager.HasComponent<WorldObject>(entity)) return "Объект";
            var item = manager.GetComponentData<WorldObject>(entity);
            return item.Type switch
            {
                WorldObjectType.Wall => "Стена",
                WorldObjectType.Module => "Усилитель",
                WorldObjectType.Building => BuildingName(item.Building),
                _ => "Объект"
            };
        }

        private static string BuildingName(BuildingKind kind) => kind switch
        {
            BuildingKind.Base => "База", BuildingKind.Cannon => "Пушка", BuildingKind.Beacon => "Маяк",
            BuildingKind.Generator => "Генератор", BuildingKind.Reservoir => "Резервуар", BuildingKind.Mortar => "Мортира",
            BuildingKind.LaserCannon => "Лазерная пушка", BuildingKind.DiscLauncher => "Дискомёт", _ => "нет"
        };

        private static string AbilityName(AbilityKind ability) => ability switch
        {
            AbilityKind.Builder => "Строительство", AbilityKind.Pusher => "Толчок", AbilityKind.Painter => "Покраска",
            AbilityKind.Dash => "Рывок", AbilityKind.ExtraBullet => "Дополнительная пуля", AbilityKind.ParallelLayer => "Параллельный ряд",
            AbilityKind.SideSpray => "Боковое распыление", AbilityKind.Ricochet => "Рикошет", AbilityKind.WallPainting => "Покраска стен",
            AbilityKind.PaintStorage => "Запас краски", AbilityKind.PaintEfficiency => "Экономия краски", AbilityKind.RemotePaint => "Дальняя покраска",
            _ => "нет"
        };

        private static string ObjectName(int id) => id == 0 ? "объект не найден" : "Объект №" + id;
        private static string Position(PositionValue point) => $"({Number(point.X)}; {Number(point.Y)})";
        private static string Number(double value) => double.IsNaN(value) || double.IsInfinity(value)
            ? "—" : value.ToString("0.##", CultureInfo.InvariantCulture);

        private static string ShortText(string value, int length)
        {
            string singleLine = value.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            return singleLine.Length <= length ? singleLine : singleLine.Substring(0, length - 1) + "…";
        }
    }
}
