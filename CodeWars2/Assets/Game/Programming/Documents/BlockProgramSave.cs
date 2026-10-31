using System;
using System.Xml.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Sprint2.Programming
{
    [Serializable]
    internal sealed class BlockProgramSave
    {
        public const string Empty = "<xml><block type=\"unit_start\" x=\"30\" y=\"-30\" deletable=\"false\" /></xml>";
        public int version = 2;
        public string[] programs = { Empty, Empty, Empty };

        public static BlockProgramSave Read(string json)
        {
            if (string.IsNullOrEmpty(json) || json == "null") return new BlockProgramSave();
            var data = JObject.Parse(json);
            if ((int?)data["version"] == 2) return JsonUtility.FromJson<BlockProgramSave>(json);
            if ((int?)data["version"] != 1) throw new InvalidOperationException("Неизвестный формат сохранения.");

            // Convert the previous web Blockly JSON without touching the original file.
            var result = new BlockProgramSave();
            for (int i = 0; i < 3; i++)
            {
                var blocks = data["states"]?[i]?["blocks"]?["blocks"] as JArray;
                if (blocks == null) continue;
                var xml = new XElement("xml");
                foreach (var block in blocks) xml.Add(ConvertBlock(block));
                result.programs[i] = xml.ToString(SaveOptions.DisableFormatting);
            }
            return result;
        }

        private static XElement ConvertBlock(JToken block)
        {
            var xml = new XElement("block", new XAttribute("type", (string)block["type"]));
            if (block["x"] != null) xml.SetAttributeValue("x", (float)block["x"]);
            if (block["y"] != null) xml.SetAttributeValue("y", -(float)block["y"]);
            if ((string)block["type"] == "unit_start") xml.SetAttributeValue("deletable", "false");
            if (block["fields"] is JObject fields)
                foreach (var field in fields.Properties())
                    xml.Add(new XElement("field", new XAttribute("name", field.Name), field.Value.ToString()));
            if (block["inputs"]?["BODY"]?["block"] is JObject body)
                xml.Add(new XElement("statement", new XAttribute("name", "BODY"), ConvertBlock(body)));
            if (block["next"]?["block"] is JObject next)
                xml.Add(new XElement("next", ConvertBlock(next)));
            return xml;
        }
    }
}
