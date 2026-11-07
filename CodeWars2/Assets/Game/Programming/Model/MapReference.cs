using System;
using System.Globalization;
using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model
{
    internal enum MapReferenceKind { None, Object, Point, Zone, Rectangle }

    internal readonly struct MapReference : IEquatable<MapReference>
    {
        internal const string ObjectBlock = "unit_map_object";
        internal const string PointBlock = "unit_map_point";
        internal const string AreaBlock = "unit_map_area";
        internal const string Empty = "Выбрать на карте";

        internal readonly MapReferenceKind Kind;
        internal readonly int Id;
        internal readonly PositionValue Minimum;
        internal readonly PositionValue Maximum;

        internal MapReference(MapReferenceKind kind, int id = 0, PositionValue minimum = default,
            PositionValue maximum = default)
        {
            Kind = kind;
            Id = id;
            Minimum = minimum;
            Maximum = maximum;
        }

        internal static string FieldName(string blockType) => blockType switch
        {
            ObjectBlock => "OBJECT",
            PointBlock => "POINT",
            AreaBlock => "AREA",
            _ => null
        };

        internal string Encode() => Kind switch
        {
            MapReferenceKind.Object or MapReferenceKind.Zone => Id.ToString(CultureInfo.InvariantCulture),
            MapReferenceKind.Point => FormattableString.Invariant($"{Minimum.X:R};{Minimum.Y:R}"),
            MapReferenceKind.Rectangle => FormattableString.Invariant($"{Minimum.X:R};{Minimum.Y:R};{Maximum.X:R};{Maximum.Y:R}"),
            _ => Empty
        };

        internal static MapReference Read(string blockType, string value)
        {
            int separator = value.IndexOf('|');
            string key = separator < 0 ? value : value.Substring(0, separator);
            if (blockType != PointBlock && int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) && id != 0)
                return new MapReference(blockType == ObjectBlock ? MapReferenceKind.Object : MapReferenceKind.Zone, id);

            if (blockType == ObjectBlock || !key.Contains(";")) return default;
            var values = key.Split(';');
            if (values.Length < 2 || !ReadNumber(values[0], out float x) || !ReadNumber(values[1], out float y)) return default;

            var minimum = new PositionValue(x, y);
            if (blockType == PointBlock && values.Length == 2)
                return new MapReference(MapReferenceKind.Point, minimum: minimum);
            if (blockType == AreaBlock && values.Length == 4 && ReadNumber(values[2], out float maxX)
                && ReadNumber(values[3], out float maxY) && maxX > x && maxY > y)
                return new MapReference(MapReferenceKind.Rectangle, minimum: minimum, maximum: new PositionValue(maxX, maxY));

            return default;
        }

        private static bool ReadNumber(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !float.IsNaN(value) && !float.IsInfinity(value);

        public bool Equals(MapReference other) => Kind == other.Kind && Id == other.Id
            && Minimum.X == other.Minimum.X && Minimum.Y == other.Minimum.Y
            && Maximum.X == other.Maximum.X && Maximum.Y == other.Maximum.Y;

        public override bool Equals(object obj) => obj is MapReference other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Kind, Id, Minimum.X, Minimum.Y, Maximum.X, Maximum.Y);
    }
}
