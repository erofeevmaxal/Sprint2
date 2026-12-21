#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class SimulationDebugConsole : MonoBehaviour
    {
        private bool expanded;
        private string feedback = "";

        private void OnGUI()
        {
            if (Sprint2.Training.TrainingSession.Active) return;
            float left = Mathf.Max(8, Screen.width - 322);
            if (GUI.Button(new Rect(left, 56, 68, 24), "Debug"))
                expanded = !expanded;

            if (!expanded) return;

            GUILayout.BeginArea(new Rect(left, 84, 314, 150), GUI.skin.box);
            if (GUILayout.Button("Перейти к следующему Coding Time"))
                feedback = Execute(NextCoding);
            if (GUILayout.Button("Пропустить Coding Time"))
                feedback = Execute(SkipCoding);
            if (GUILayout.Button("Завершить раунд"))
                feedback = Execute(Finish);
            if (GUILayout.Button("Перезагрузить арену"))
                feedback = Restart();

            GUILayout.Label(feedback);
            GUILayout.EndArea();
        }

        private static string Execute(System.Func<EntityManager, string> action)
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return "Симуляция загружается.";

            return action(world.EntityManager);
        }
    }
}
#else
namespace Sprint2.Presentation.Simulation
{
    public sealed class SimulationDebugConsole : UnityEngine.MonoBehaviour { }
}
#endif
