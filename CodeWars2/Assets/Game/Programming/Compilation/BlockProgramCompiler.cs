using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Sprint2.Programming.Model;

namespace Sprint2.Programming.Compilation
{
    public static class BlockProgramCompiler
    {
        public static bool TryCompile(string xml, out RobotProgram program, out CompilationError error)
        {
            program = null;
            error = null;

            if (string.IsNullOrWhiteSpace(xml))
            {
                error = new CompilationError("", "Документ программы пуст.");
                return false;
            }

            try
            {
                program = Compile(XElement.Parse(xml));
                return true;
            }
            catch (BlockCompilationException exception)
            {
                error = new CompilationError(exception.SourceBlockId, exception.Message);
                return false;
            }
            catch (XmlException)
            {
                error = new CompilationError("", "Некорректный XML программы.");
                return false;
            }
        }

        private static RobotProgram Compile(XElement document)
        {
            if (document.Name.LocalName != "xml")
                throw new BlockCompilationException(document, "Ожидается XML-документ блоков.");

            var blocks = document.Elements().Where(block => block.Name.LocalName == "block"
                && BlockXml.Type(block) == "unit_state" && BlockXml.IsEnabled(block)).ToArray();

            var names = new HashSet<string>(StringComparer.Ordinal);
            string initial = null;
            string fallback = null;

            foreach (var block in blocks)
            {
                string name = BlockXml.Field(block, "NAME");

                if (name.Length == 0 || !names.Add(name))
                    throw new BlockCompilationException(block, "У каждого состояния должно быть уникальное непустое имя.");

                if (BlockXml.Flag(block, "INITIAL"))
                {
                    if (initial != null)
                        throw new BlockCompilationException(block, "Начальным должно быть ровно одно состояние.");

                    initial = name;
                }

                if (BlockXml.Flag(block, "DEFAULT"))
                {
                    if (fallback != null)
                        throw new BlockCompilationException(block, "Состояние по умолчанию должно быть ровно одно.");

                    fallback = name;
                }
            }

            if (initial == null || fallback == null)
                throw new BlockCompilationException(document,
                    "Отметь одно начальное состояние и одно по умолчанию. Можно отметить одно состояние обеими метками.");

            var compiler = new CommandCompiler(names);
            var states = new Dictionary<string, ProgramState>(StringComparer.Ordinal);

            foreach (var block in blocks)
            {
                string name = BlockXml.Field(block, "NAME");
                states.Add(name, new ProgramState(BlockXml.Id(block), name,
                    compiler.Sequence(block, BlockXml.Connection(block, "next"))));
            }

            return new RobotProgram(states, initial, fallback);
        }
    }
}
