using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using UBlockly;

namespace Sprint2.Programming.Compilation
{
    internal sealed class ProgramBlockTypes
    {
        private readonly Dictionary<string, BlockDefinition> definitions = BlockFactory.Instance.GetAllBlockDefinitions();
        private readonly Dictionary<string, string> outputChecks = new();
        private readonly Dictionary<string, List<Input>> inputs = new();
        private readonly Dictionary<string, XElement> declarations = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> variableTypes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> blockTypes = new();
        private readonly HashSet<string> resolving = new(StringComparer.Ordinal);

        public List<CompilationError> Errors { get; } = new();

        public ProgramBlockTypes(XElement document, IEnumerable<XElement> states)
        {
            if (!definitions.ContainsKey("unit_create"))
                BlockResMgr.Get().LoadJsonDefinitions();

            var activeBlocks = states.Concat(document.Elements().Where(block => BlockXml.Type(block) == "procedures_defnoreturn"))
                .SelectMany(ActiveBlocks).ToArray();
            foreach (var block in activeBlocks.Where(block => BlockXml.Type(block) == "unit_create"))
            {
                string name = Name(block);
                var value = BlockXml.Connection(block, "value", "VALUE");
                // Prefer a direct initializer as the source of a variable's type over an alias.
                if (name.Length != 0 && (!declarations.ContainsKey(name) || OutputType(value) != null))
                    declarations[name] = block;
            }

            foreach (string name in declarations.Keys)
                ResolveVariable(name);

            foreach (var block in activeBlocks)
                Validate(block);

            foreach (var block in document.Descendants().Where(element => element.Name.LocalName is "block" or "shadow"))
            {
                string type = BlockXml.Type(block) == "unit_create" ? InitializerType(block) : TypeOf(block);
                if (type != null) blockTypes[BlockXml.Id(block)] = type;
            }
        }

        public string ForBlock(string id) => blockTypes.TryGetValue(id, out var type) ? type : null;

        public string ForVariable(string name) => variableTypes.TryGetValue(name.Trim(), out var type) ? type : null;

        public string InitializerType(XElement block) => TypeOf(BlockXml.Connection(block, "value", "VALUE"));

        public static string DisplayType(string type) => type == "Entity" ? "Object" : type;

        public static string ComparisonInputType(string operation) => operation is "LT" or "GT" ? "Int" : null;

        private string ResolveVariable(string name)
        {
            if (variableTypes.TryGetValue(name, out var type)) return type;
            if (!declarations.TryGetValue(name, out var declaration) || !resolving.Add(name)) return null;

            type = InitializerType(declaration);
            resolving.Remove(name);
            if (type != null) variableTypes[name] = type;
            return type;
        }

        private string TypeOf(XElement block) => block != null && BlockXml.IsEnabled(block) && BlockXml.Type(block) == "unit_get"
            ? ResolveVariable(Name(block)) : OutputType(block);

        private string OutputType(XElement block)
        {
            if (block == null || !BlockXml.IsEnabled(block)) return null;
            string kind = BlockXml.Type(block);
            if (kind == "unit_object_property")
            {
                return Field(block, "PROPERTY") switch
                {
                    "Position" => "Position",
                    "Team" => "Team",
                    "Kind" => "ObjectKind",
                    _ => null
                };
            }

            if (!outputChecks.TryGetValue(kind, out var type))
            {
                type = definitions.TryGetValue(kind, out var definition)
                    ? definition.CreateOutputConnection()?.Check?.FirstOrDefault() : null;
                outputChecks[kind] = type;
            }
            return type;
        }

        private void Validate(XElement block)
        {
            string kind = BlockXml.Type(block);
            string name = Name(block);
            if (kind == "unit_get" && ForVariable(name) == null)
                AddError(block, $"Не удалось определить тип переменной «{name}». Проверь блок «Создать».");
            else if (kind is "unit_create" or "unit_set")
            {
                string expected = ForVariable(name);
                string actual = InitializerType(block);
                if (name.Length == 0)
                    AddError(block, "Укажи имя переменной.");
                else if (kind == "unit_set" && expected == null)
                    AddError(block, $"Не удалось определить тип переменной «{name}». Проверь блок «Создать».");
                else if (expected != null && actual != null && expected != actual)
                    AddError(block, $"Тип значения не совпадает с типом переменной «{name}».");
            }

            if (!inputs.TryGetValue(kind, out var blockInputs))
            {
                blockInputs = definitions.TryGetValue(kind, out var definition) ? definition.CreateInputList() : new List<Input>();
                inputs[kind] = blockInputs;
            }

            foreach (var input in blockInputs)
            {
                if (input.Connection?.Type != Define.EConnection.InputValue) continue;

                var allowed = input.Connection?.Check;
                string comparisonType = kind == "unit_compare" ? ComparisonInputType(Field(block, "OP")) : null;
                if (allowed == null && comparisonType == null) continue;

                var value = BlockXml.Connection(block, "value", input.Name);
                string actual = TypeOf(value);
                if (actual != null && (comparisonType != null ? actual != comparisonType : !allowed.Contains(actual)))
                    AddError(value, "Тип значения не подходит для этого входа.");
            }
        }

        private void AddError(XElement block, string message) => Errors.Add(new CompilationError(BlockXml.Id(block), message));

        private static string Name(XElement block) => Field(block, "NAME");

        private static string Field(XElement block, string field) =>
            BlockXml.HasField(block, field) ? BlockXml.Field(block, field) : "";

        private static IEnumerable<XElement> ActiveBlocks(XElement first)
        {
            for (var block = first; block != null; block = BlockXml.Connection(block, "next"))
            {
                if (!BlockXml.IsEnabled(block)) continue;
                yield return block;

                foreach (var input in block.Elements().Where(element => element.Name.LocalName is "statement" or "value"))
                {
                    var child = BlockXml.Connection(block, input.Name.LocalName, (string)input.Attribute("name"));
                    foreach (var nested in ActiveBlocks(child))
                        yield return nested;
                }
            }
        }
    }
}
