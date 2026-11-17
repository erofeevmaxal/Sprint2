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
            => TryCompile(xml, out program, out error, out _);

        internal static bool TryCompile(string xml, out RobotProgram program, out CompilationError error,
            out ProgramBlockTypes types)
        {
            program = null;
            error = null;
            types = null;

            if (string.IsNullOrWhiteSpace(xml))
            {
                error = new CompilationError("", "Документ программы пуст.");
                return false;
            }

            try
            {
                var document = XElement.Parse(xml);
                if (document.Name.LocalName != "xml")
                    throw new BlockCompilationException(document, "Ожидается XML-документ блоков.");

                var blocks = document.Elements().Where(block => block.Name.LocalName == "block"
                    && BlockXml.Type(block) == "unit_state" && BlockXml.IsEnabled(block)).ToArray();
                types = new ProgramBlockTypes(document, blocks);
                if (types.Errors.Count != 0)
                {
                    error = types.Errors[0];
                    return false;
                }

                program = Compile(document, blocks, types);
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

        private static RobotProgram Compile(XElement document, XElement[] blocks, ProgramBlockTypes types)
        {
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
                throw new BlockCompilationException(blocks.FirstOrDefault() ?? document,
                    "Отметь одно начальное состояние и одно по умолчанию. Можно отметить одно состояние обеими метками.");

            var compiler = new CommandCompiler(names, types, document);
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
