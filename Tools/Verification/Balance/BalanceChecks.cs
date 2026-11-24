using System;
using System.Linq;
using System.Reflection;
using Sprint2.Arena.Cells;
using Sprint2.Balance;
using Sprint2.Match;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Combat;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BalanceChecks
{
    private const string Assets = "Assets/Game/Balance/";

    public static string Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        WithBakedScene("Simulation", CheckMatch);
        WithBakedScene("WorldObjects", CheckArena);
        return "PASS: robot profiles, shooting, round settings, bases and scene wall variants bake from JSON.";
    }

    private static void CheckMatch(EntityManager manager)
    {
        using var match = manager.CreateEntityQuery(typeof(RoundClock), typeof(RoundRoster));
        var entity = match.GetSingletonEntity();
        var clock = manager.GetComponentData<RoundClock>(entity);
        var roster = manager.GetComponentData<RoundRoster>(entity);
        var balance = Load<RoundBalance>("Match/Round.json");
        Require(clock.Duration == balance.RoundDurationSeconds && clock.Remaining == clock.Duration &&
            roster.MaxElixir == balance.MaxElixir && roster.InitialElixir == balance.InitialElixir &&
            roster.ElixirPerSecond == balance.ElixirPerSecond, "Round JSON values were not baked.");

        var entries = manager.GetBuffer<RobotRosterEntry>(entity, true).ToNativeArray(Allocator.Temp);
        try
        {
            Require(entries.Select(item => item.Cost).SequenceEqual(new[] { 3, 6, 8, 4, 3 }), "Robot costs changed.");
            float[] speeds = { 4, 1.6f, 2.6f, 4, 5.4f };
            float[] masses = { 1, 8, 2, 1, 1.3f };
            float[] attackCosts = { 4, 100, 30, 30, 20 };
            for (int i = 0; i < entries.Length; i++)
            {
                var prefab = entries[i].Prefab;
                var attack = manager.GetComponentData<RobotAttack>(prefab);
                var gun = manager.GetComponentData<RobotWeapon>(prefab);
                Require(attack.Kind == (RobotKind)i && attack.Stamina == 100 && attack.Cost == attackCosts[i] &&
                    Near(manager.GetComponentData<RobotMotion>(prefab).Speed, speeds[i]) &&
                    Near(manager.GetComponentData<PhysicsMass>(prefab).InverseMass, 1 / masses[i]),
                    "Robot profile changed: " + attack.Kind);
                Require(gun.BulletPrefab != Entity.Null && gun.Cooldown == 0.5f && gun.BulletSpeed == 12 &&
                    gun.SpreadDegrees == 6, "Robot shooting balance changed.");
            }
            var big = manager.GetComponentData<RobotAttack>(entries[2].Prefab);
            var spray = manager.GetComponentData<RobotAttack>(entries[3].Prefab);
            Require(big.DamageMultiplier == 3 && big.PaintRadius == 1 && spray.SpreadPairs == 2,
                "Special attack balance changed.");
        }
        finally { entries.Dispose(); }
    }

    private static void CheckArena(EntityManager manager)
    {
        using var wallQuery = manager.CreateEntityQuery(typeof(WallPaint), typeof(PhysicsMass));
        using var wallPaint = wallQuery.ToComponentDataArray<WallPaint>(Allocator.Temp);
        using var wallMass = wallQuery.ToComponentDataArray<PhysicsMass>(Allocator.Temp);
        Require(wallPaint.Length > 4 && wallPaint.All(paint => paint.Capacity == 10) &&
            wallMass.Count(mass => Near(mass.InverseMass, 1f / 25)) == 2 &&
            wallMass.Count(mass => Near(mass.InverseMass, 1f / 7)) == 2, "Wall balance or scene overrides changed.");

        using var bases = manager.CreateEntityQuery(typeof(StartingTerritory), typeof(CombatHealth));
        using var territory = bases.ToComponentDataArray<StartingTerritory>(Allocator.Temp);
        using var health = bases.ToComponentDataArray<CombatHealth>(Allocator.Temp);
        var config = Load<BaseBalance>("Arena/PlayerBase.json");
        Require(territory.Length == 2 && territory.All(item => item.Side == config.StartingTerritorySide) &&
            health.All(item => item.Maximum == config.BaseHealth), "Base JSON values were not baked.");
    }

    private static void WithBakedScene(string name, Action<EntityManager> check)
    {
        var scene = EditorSceneManager.OpenPreviewScene($"Assets/Game/Scenes/{name}.unity");
        try
        {
            using var blobs = new BlobAssetStore(128);
            using var world = new World("Balance verification " + name, WorldFlags.Conversion);
            var assembly = typeof(Baker<>).Assembly;
            var settings = Activator.CreateInstance(assembly.GetType("Unity.Entities.BakingSettings", true));
            settings.GetType().GetProperty("BlobAssetStore").SetValue(settings, blobs);
            assembly.GetType("Unity.Entities.BakingUtility", true)
                .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { world, scene.GetRootGameObjects(), settings });
            check(world.EntityManager);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static T Load<T>(string path) where T : class, new()
    {
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(Assets + path);
        Require(asset != null, "Missing JSON asset: " + path);
        return BalanceConfig.Read<T>(asset);
    }

    private static bool Near(float actual, float expected) => Mathf.Abs(actual - expected) < 0.0001f;

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
