using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Help;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Unity.Entities;

namespace Sprint2.Presentation.Simulation.Inspection
{
    public sealed partial class RobotInspectorReader
    {
        private readonly Dictionary<string, string> blockTypes = new(StringComparer.Ordinal);
        private string cachedXml;

        public bool TryRead(EntityManager manager, Entity robot, double now, out RobotInspectorDetails details)
        {
            details = null;
            if (!manager.Exists(robot) || !manager.HasComponent<RobotIdentity>(robot)
                || !manager.HasComponent<ProgramExecutor>(robot) || !manager.HasComponent<ProgramExecution>(robot)) return false;

            var execution = manager.GetComponentObject<ProgramExecution>(robot);
            var identity = manager.GetComponentData<RobotIdentity>(robot);
            var executor = manager.GetComponentData<ProgramExecutor>(robot);
            bool hasAttack = manager.HasComponent<RobotAttack>(robot);
            var attack = hasAttack ? manager.GetComponentData<RobotAttack>(robot) : default;
            bool hasProgram = execution.Program != null;
            string source = hasProgram ? execution.SourceBlockId : null;
            string xml = hasProgram ? execution.AssignedXml : null;
            ReadBlocks(xml);
            string type = source != null && blockTypes.TryGetValue(source, out string found) ? found : null;
            bool hasHelp = BlockHelpCatalog.TryGet(type, out var help);
            string command = !hasProgram ? "—" : source == null
                ? "Переход к следующему шагу" : hasHelp ? help.Title : "Выполняется шаг программы";
            if (hasProgram && !string.IsNullOrEmpty(execution.CurrentState))
                command += "\nСостояние: " + ShortText(execution.CurrentState, 80);

            details = new RobotInspectorDetails
            {
                Title = $"Робот {identity.Slot + 1}" + (hasAttack ? " · " + KindName(attack.Kind) : string.Empty),
                Command = command,
                Status = ReadStatus(manager, robot, execution, now, hasAttack, attack),
                LastResult = !hasProgram || string.IsNullOrEmpty(execution.LastActionResult)
                    ? "Пока нет." : ShortText(execution.LastActionResult, 240),
                Variables = hasProgram ? ReadVariables(manager, execution.Variables) : "Переменные ещё не заданы.",
                SourceBlockId = source,
                BlockType = hasHelp ? type : null,
                AssignedXml = xml,
                ProgramSlot = executor.ProgramSlot,
                HasProgram = hasProgram,
                IsError = hasProgram && execution.Warning != null
            };
            return true;
        }

        private void ReadBlocks(string xml)
        {
            if (string.Equals(cachedXml, xml, StringComparison.Ordinal)) return;
            cachedXml = xml;
            blockTypes.Clear();
            if (string.IsNullOrEmpty(xml)) return;

            try
            {
                using var input = new StringReader(xml);
                using var reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
                while (reader.Read())
                {
                    if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "block") continue;
                    string id = reader.GetAttribute("id");
                    string type = reader.GetAttribute("type");
                    if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(type)) blockTypes[id] = type;
                }
            }
            catch (XmlException)
            {
                blockTypes.Clear();
            }
        }

        private static string KindName(RobotKind kind) => kind switch
        {
            RobotKind.Common => "Обычный",
            RobotKind.Tank => "Танк",
            RobotKind.Big => "Тяжёлый",
            RobotKind.Spray => "Распылитель",
            RobotKind.Push => "Толкатель",
            _ => "Робот"
        };
    }
}
