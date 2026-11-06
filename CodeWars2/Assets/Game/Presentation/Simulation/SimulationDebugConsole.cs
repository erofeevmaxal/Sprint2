#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Globalization;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class SimulationDebugConsole : MonoBehaviour
    {
        private bool expanded;
        private string command = "";
        private string feedback = "Пример: spawn 0 0";

        private void OnGUI()
        {
            float left = Mathf.Max(8, Screen.width - 322);
            if (GUI.Button(new Rect(left, 56, 68, 24), "Debug"))
                expanded = !expanded;

            if (!expanded) return;

            GUILayout.BeginArea(new Rect(left, 84, 314, 108), GUI.skin.box);
            GUILayout.Label("spawn X Y · finish · restart");
            GUILayout.BeginHorizontal();
            var currentEvent = Event.current;
            bool enter = currentEvent.type == EventType.KeyDown
                && (currentEvent.keyCode == KeyCode.Return || currentEvent.keyCode == KeyCode.KeypadEnter)
                && GUI.GetNameOfFocusedControl() == "SimulationDebugCommand";
            if (enter) currentEvent.Use();

            GUI.SetNextControlName("SimulationDebugCommand");
            command = GUILayout.TextField(command, 64, GUILayout.ExpandWidth(true));
            if (GUILayout.Button("Выполнить", GUILayout.Width(90)) || enter)
            {
                feedback = Execute(command.Trim());
                command = "";
            }

            GUILayout.EndHorizontal();
            GUILayout.Label(feedback);
            GUILayout.EndArea();
        }

        private string Execute(string input)
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return "Симуляция загружается.";

            var manager = world.EntityManager;
            switch (input)
            {
                case "finish": return Finish(manager);
                case "restart": return Restart(manager);
            }

            var parts = input.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 3 && parts[0] == "spawn"
                && TryCoordinate(parts[1], out float x) && TryCoordinate(parts[2], out float y))
                return SpawnPainter(manager, x, y);

            return "Команды: spawn X Y, finish, restart.";
        }

        private static bool TryCoordinate(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
#else
namespace Sprint2.Presentation.Simulation
{
    public sealed class SimulationDebugConsole : UnityEngine.MonoBehaviour { }
}
#endif
