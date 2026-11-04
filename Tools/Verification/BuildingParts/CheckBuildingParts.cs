using System;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Presentation.Affiliation;
using Unity.Collections;
using Unity.Entities;
using UnityEditor;
using UnityEngine;

public static class CheckBuildingParts
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        int count = 0;
        foreach (var name in new[] { "Generator", "Reservoir", "Beacon", "Cannon", "PlayerBase" })
        {
            string folder = name == "PlayerBase" ? "PlayerBase/" : "StationaryPOI/" + name + "/";
            var root = PrefabUtility.LoadPrefabContents("Assets/Game/WorldObjects/" + folder + name + ".prefab");
            try
            {
                using var store = new BlobAssetStore(128);
                using var world = new World("Building parts check", WorldFlags.Conversion);
                var assembly = typeof(Baker<>).Assembly;
                var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
                var settings = Activator.CreateInstance(settingsType);
                settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
                assembly.GetType("Unity.Entities.BakingUtility", true)
                    .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { world, new[] { root }, settings });
                var manager = world.EntityManager;
                using var query = manager.CreateEntityQuery(typeof(ColorSpriteSet), typeof(SpriteRenderer));
                using var entities = query.ToEntityArray(Allocator.Temp);
                if (entities.Length != root.GetComponentsInChildren<SpriteRenderer>().Length)
                    throw new Exception(name + ": missing baked parts");
                var system = world.GetOrCreateSystemManaged<AffiliationSpriteSystem>();
                foreach (var color in new[] { AffiliationColor.Blue, AffiliationColor.Red, AffiliationColor.Neutral })
                {
                    foreach (var entity in entities)
                    {
                        var source = manager.GetComponentData<ColorSpriteSet>(entity).ColorSource;
                        manager.SetComponentData(source, new ColorAffiliation { Color = color });
                    }
                    system.Update();
                    foreach (var entity in entities)
                    {
                        var set = manager.GetComponentData<ColorSpriteSet>(entity);
                        var expected = color == AffiliationColor.Blue ? set.Blue.Value :
                            color == AffiliationColor.Red ? set.Red.Value : set.Neutral.Value;
                        if (!expected || manager.GetComponentObject<SpriteRenderer>(entity).sprite != expected)
                            throw new Exception(name + ": wrong part color");
                    }
                }
                count += entities.Length;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        return "Verified baking and root-driven Blue/Red/Neutral switching for " + count + " parts in five prefabs. No Play Mode.";
    }
}
