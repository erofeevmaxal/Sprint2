using Sprint2.Presentation.Robots;
using UnityEditor;
using UnityEngine;

namespace Sprint2.Editor
{
    internal static class PlayerBaseAssets
    {
        internal const string PrefabPath = "Assets/Game/Arena/Assets/PlayerBases.prefab";

        internal static GameObject Create(GameObject blueRobot, GameObject redRobot)
        {
            var root = new GameObject("PlayerBases");
            CreateBase(root.transform, "BlueBase", blueRobot, -18, 90, 0);
            CreateBase(root.transform, "RedBase", redRobot, 18, -90, 0.6f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateBase(Transform parent, string name, GameObject robotPrefab,
            float x, float angle, float phaseOffset)
        {
            var playerBase = new GameObject(name).transform;
            playerBase.SetParent(parent, false);
            playerBase.localPosition = new Vector3(x, 0, 0);

            for (int index = 0; index < 2; index++)
            {
                var robot = (GameObject)PrefabUtility.InstantiatePrefab(robotPrefab, playerBase);
                robot.name = robotPrefab.name + (index + 1);
                robot.transform.localPosition = new Vector3(0, index == 0 ? 1.5f : -1.5f, -0.2f);
                robot.transform.localRotation = Quaternion.Euler(0, 0, angle);
                PrefabUtility.RecordPrefabInstancePropertyModifications(robot.transform);

                var view = robot.GetComponent<RobotIdleView>();
                view.PhaseOffset = phaseOffset + index * 1.1f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(view);
            }
        }
    }
}
