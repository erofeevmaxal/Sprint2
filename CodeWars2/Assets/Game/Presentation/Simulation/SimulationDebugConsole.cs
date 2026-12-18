#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class SimulationDebugConsole : MonoBehaviour
    {
        private bool expanded;
        private string command = "";
        private const string Help = "Команды: nextcoding, finish, restart";
        private string feedback = "";

        private void OnGUI()
        {
            if (Sprint2.Training.TrainingSession.Active) return;
            float left = Mathf.Max(8, Screen.width - 322);
            if (GUI.Button(new Rect(left, 56, 68, 24), "Debug"))
                expanded = !expanded;

            if (!expanded) return;

            GUILayout.BeginArea(new Rect(left, 84, 314, 136), GUI.skin.box);
            GUILayout.Label(Help);
            if (GUILayout.Button("Перейти к следующему Coding Time"))
                feedback = Execute("nextcoding");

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
                case "nextcoding": return NextCoding(manager);
                case "finish": return Finish(manager);
                case "restart": return Restart();
            }

            return Help;
        }


    }
}
#else
namespace Sprint2.Presentation.Simulation
{
    public sealed class SimulationDebugConsole : UnityEngine.MonoBehaviour { }
}
#endif
