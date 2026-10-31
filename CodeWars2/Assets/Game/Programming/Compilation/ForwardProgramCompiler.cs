using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Unity.Collections;

namespace Sprint2.Programming.Compilation
{
    public static class ForwardProgramCompiler
    {
        public static bool TryCompile(string xml, out List<FixedString128Bytes> instructions, out string error)
        {
            instructions = new List<FixedString128Bytes>();
            error = null;
            var document = XElement.Parse(xml);

            if (!TryFindStartBlock(document, out var startBlock, out error))
                return false;

            var block = GetNextBlock(startBlock);

            while (block != null)
            {
                if (IsEnabled(block))
                {
                    if ((string)block.Attribute("type") != "unit_forward")
                    {
                        error = "Пока выполняется только «Вперёд на клетку».";
                        return false;
                    }

                    string blockId = (string)block.Attribute("id") ?? "";
                    instructions.Add(new FixedString128Bytes(blockId));
                }

                block = GetNextBlock(block);
            }

            return true;
        }

        private static bool TryFindStartBlock(XElement document, out XElement startBlock, out string error)
        {
            startBlock = null;
            error = null;
            bool hasStartBlock = false;

            foreach (var block in document.Elements())
            {
                if (block.Name.LocalName != "block" || (string)block.Attribute("type") != "unit_start")
                    continue;

                if (!IsEnabled(block))
                    continue;

                hasStartBlock = true;

                if (GetNextBlock(block) == null)
                    continue;

                if (startBlock != null)
                {
                    error = "Несколько блоков «Старт» с командами. Оставь одну цепочку.";
                    return false;
                }

                startBlock = block;
            }

            if (!hasStartBlock)
            {
                error = "Добавь блок «Старт» и подключи к нему команды.";
                return false;
            }

            return true;
        }

        private static bool IsEnabled(XElement block)
        {
            return (string)block.Attribute("disabled") != "true";
        }

        private static XElement GetNextBlock(XElement block)
        {
            if (block == null)
                return null;

            var nextConnection = block.Elements().FirstOrDefault(element => element.Name.LocalName == "next");
            return nextConnection?.Elements().FirstOrDefault(element => element.Name.LocalName == "block");
        }
    }
}
