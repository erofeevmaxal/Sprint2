using System;
using System.IO;
using Sprint2.Arena.Zones;
using Sprint2.WorldObjects.Capture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class PrepareBuildingZones
{
    private const string ZoneFolder = "Assets/Game/Arena/Zones/Configuration/";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only.");

        var config = AssetDatabase.LoadAssetAtPath<ArenaZoneConfig>(ZoneFolder + "ArenaZones.asset");
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<ArenaZoneConfig>();
            AssetDatabase.CreateAsset(config, ZoneFolder + "ArenaZones.asset");
        }

        if (config.BorderMesh == null)
        {
            config.BorderMesh = new Mesh { name = "ZoneBorder" };
            AssetDatabase.CreateAsset(config.BorderMesh, ZoneFolder + "ZoneBorder.asset");
        }
        Sprint2.Editor.ZoneBorderMesh.Update(config);
        EditorUtility.SetDirty(config);

        string materialPath = ZoneFolder + "ZoneBorder.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "ZoneBorder" };
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Cull", 0);
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, materialPath);
        }

        string pointPath = "Assets/Game/Arena/Spawning/Prefabs/StationaryPoiSpawnPoint.prefab";
        var point = PrefabUtility.LoadPrefabContents(pointPath);
        try
        {
            var zone = point.GetComponent<BuildingZoneAuthoring>();
            if (zone == null) zone = point.AddComponent<BuildingZoneAuthoring>();
            zone.Config = config;
            var border = point.transform.Find("ZoneBorder");
            if (border == null)
            {
                border = new GameObject("ZoneBorder", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                border.SetParent(point.transform, false);
            }
            border.localPosition = new Vector3(0, 0, -0.15f);
            zone.Border = border.GetComponent<MeshFilter>();
            zone.Border.sharedMesh = config.BorderMesh;
            var renderer = border.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            PrefabUtility.SaveAsPrefabAsset(point, pointPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(point); }

        string[] names = { "Beacon", "Cannon", "Generator", "Reservoir" };
        foreach (string name in names)
        {
            string folder = "Assets/Game/WorldObjects/StationaryPOI/" + name + "/";
            var capture = AssetDatabase.LoadAssetAtPath<BuildingCaptureConfig>(folder + "CaptureConfig.asset");
            if (capture == null)
            {
                capture = ScriptableObject.CreateInstance<BuildingCaptureConfig>();
                AssetDatabase.CreateAsset(capture, folder + "CaptureConfig.asset");
            }

            string prefabPath = folder + name + ".prefab";
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var authoring = prefab.GetComponent<BuildingCaptureAuthoring>();
                if (authoring == null) authoring = prefab.AddComponent<BuildingCaptureAuthoring>();
                authoring.Config = capture;
                PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(prefab); }
        }

        AssetDatabase.SaveAssets();
        return "Prepared arena zone config (8 cells, white border), POI point prefab and four individual capture configs (70%). Base prefabs and scene positions were not changed.";
    }
}
