using System;
using UnityEditor;
using UnityEngine;

public static class PreparePickupAssets
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");

        foreach (string name in new[] { "Builder", "Pusher", "Painter", "Dash" })
        {
            string path = "Assets/Game/Equipment/Prefabs/" + name + "Module.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var collider = root.GetComponent<SphereCollider>();
                if (collider == null) collider = root.AddComponent<SphereCollider>();
                collider.radius = 0.3f;
                collider.center = Vector3.zero;
                collider.isTrigger = false;
                collider.providesContacts = true;
                collider.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(
                    "Assets/Game/Arena/Assets/Colliders/ArenaContact.physicMaterial");
                root.GetComponent<Sprint2.Equipment.ModulePickupAuthoring>().Radius = 1.1f;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        foreach (string color in new[] { "Blue", "Red" })
        {
            string path = "Assets/Game/Robots/Prefabs/" + color + "Robot.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view = root.GetComponent<Sprint2.Presentation.Robots.RobotEquipmentView>();
                if (view != null) UnityEngine.Object.DestroyImmediate(view);
                var icon = root.transform.Find("EquippedModule");
                if (icon != null) UnityEngine.Object.DestroyImmediate(icon.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        AssetDatabase.SaveAssets();
        return "Saved solid pickup colliders on four prefabs and removed back icons from both robot prefabs. Play Mode was not entered.";
    }
}
