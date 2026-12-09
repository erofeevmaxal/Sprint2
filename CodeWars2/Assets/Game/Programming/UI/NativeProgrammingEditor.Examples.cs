using System;
using System.Collections.Generic;
using Sprint2.Match;
using Sprint2.Programming.Compilation;
using UnityEngine;

namespace Sprint2.Programming
{
    public sealed partial class NativeProgrammingEditor
    {
        internal bool TryAppendExample(string title, string xml, out int slot, out string error)
        {
            slot = -1;
            error = null;
            if (!initialized)
            {
                error = "Редактор ещё загружается.";
                return false;
            }
            if (!editingAllowed)
            {
                error = "Сейчас нельзя добавлять программы.";
                return false;
            }
            if (accumulation || SoloSession.Accumulation)
            {
                error = "Примеры можно добавлять в обычном режиме.";
                return false;
            }
            if (!BlockProgramCompiler.TryCompile(xml, out _, out var compilationError))
            {
                error = compilationError.Message;
                return false;
            }
            if (!CanImportExample(xml))
            {
                error = "Не удалось открыть пример. Проверь структуру и соединения блоков.";
                return false;
            }

            string name = UniqueExampleName(title);
            Remember();
            slot = ProgramCount;
            data.EnsureCount(slot + 1);
            data.programs[slot] = xml;
            if (data.names.Length <= slot) Array.Resize(ref data.names, slot + 1);
            data.names[slot] = name;

            ResizeProgramTabs(slot + 1);
            selected = slot;
            Show();
            ApplyEditing();
            (Workspace.Toolbox as UBlockly.UGUI.ClassicToolbox)?.HideBlockCategory();
            Canvas.ForceUpdateCanvases();
            Workspace.CodingArea.GetComponentInParent<ProgrammingWorkspaceZoom>().FrameAll();
            SaveDraft(feedback: $"Добавлена программа «{name}». Перетащи её вкладку на своего робота.");
            return true;
        }

        private static bool CanImportExample(string xml)
        {
            // Compilation checks executable chains; the editor also imports disconnected blocks.
            // This model has no views and never replaces BlocklyUI's active workspace.
            var preview = new UBlockly.Workspace();
            try
            {
                UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(xml), preview);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally { preview.Dispose(); }
        }

        private string UniqueExampleName(string title)
        {
            string basis = string.IsNullOrWhiteSpace(title) ? "Пример" : title.Trim();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < ProgramCount; i++) names.Add(ProgramName(i));

            string candidate = basis;
            for (int number = 2; names.Contains(candidate); number++) candidate = $"{basis} ({number})";
            return candidate;
        }
    }
}
