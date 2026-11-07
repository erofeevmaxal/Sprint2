using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace Sprint2.Programming.Compilation
{
    internal static class BlockXml
    {
        public static string Id(XElement block) => (string)block.Attribute("id") ?? "";
        public static string Type(XElement block) => (string)block.Attribute("type") ?? "";
        public static bool IsEnabled(XElement block) => (string)block.Attribute("disabled") != "true";
        public static bool HasField(XElement block, string name) =>
            block.Elements().Any(element => element.Name.LocalName == "field" && (string)element.Attribute("name") == name);

        public static XElement Connection(XElement block, string kind, string name = null)
        {
            var connection = block.Elements().FirstOrDefault(element =>
                element.Name.LocalName == kind && (name == null || (string)element.Attribute("name") == name));

            return connection?.Elements().FirstOrDefault(element => element.Name.LocalName == "block")
                ?? connection?.Elements().FirstOrDefault(element => element.Name.LocalName == "shadow");
        }

        public static string Field(XElement block, string name)
        {
            var field = block.Elements().FirstOrDefault(element =>
                element.Name.LocalName == "field" && (string)element.Attribute("name") == name);

            if (field == null)
                throw new BlockCompilationException(block, $"Не заполнено поле {name}.");

            return field.Value.Trim();
        }

        public static bool Flag(XElement block, string name)
        {
            string value = Field(block, name);
            if (value != "TRUE" && value != "FALSE")
                throw new BlockCompilationException(block, $"Поле {name} должно быть TRUE или FALSE.");

            return value == "TRUE";
        }

        public static float Number(XElement block, string name, bool nonNegative)
        {
            if (!float.TryParse(Field(block, name), NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                || float.IsNaN(value) || float.IsInfinity(value) || (nonNegative && value < 0))
                throw new BlockCompilationException(block, $"Недопустимое число в поле {name}.");

            return value;
        }

        public static int Integer(XElement block, string name, int min = int.MinValue, int max = int.MaxValue)
        {
            if (!int.TryParse(Field(block, name), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                || value < min || value > max)
                throw new BlockCompilationException(block, $"Поле {name}: нужно целое число от {min} до {max}.");

            return value;
        }

        public static XElement Value(XElement block, string name)
        {
            var value = Connection(block, "value", name);
            if (value == null || !IsEnabled(value))
                throw new BlockCompilationException(block, $"Не подключено выражение {name}.");

            return value;
        }
    }
}
