using System;
using System.Reflection;
using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Unity.Collections;
using Unity.Entities;
using Unity.Entities.Serialization;
using Unity.Physics;
using Unity.Transforms;

public static class BakingChecks
{
    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
            Sprint2.Editor.SimulationSceneSetup.ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
        try
        {
            using var store = new BlobAssetStore(128);
            using var world = new World("Edit-mode simulation baking", WorldFlags.Conversion);
            var assembly = typeof(Baker<>).Assembly;
            var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
            var settings = Activator.CreateInstance(settingsType);
            settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
            var utility = assembly.GetType("Unity.Entities.BakingUtility", true);
            utility.GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { world, scene.GetRootGameObjects(), settings });

            var manager = world.EntityManager;
            using var matches = manager.CreateEntityQuery(typeof(MatchState));
            using var bodies = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(PhysicsCollider), typeof(PhysicsVelocity), typeof(PhysicsMass));
            using var executors = manager.CreateEntityQuery(typeof(ProgramExecutor), typeof(ProgramExecution), typeof(ActionProgress));
            if (matches.CalculateEntityCount() != 1 || bodies.CalculateEntityCount() != 4 || executors.CalculateEntityCount() != 4)
                throw new Exception("Baking lost match, physical bodies or separate executors.");

            var match = matches.GetSingleton<MatchState>();
            var localSettings = manager.GetComponentData<LocalMatchSettings>(matches.GetSingletonEntity());
            if (match.PlayerOneReady || match.PlayerTwoReady || localSettings.Player != 0 || !localSettings.OpponentStartsReady)
                throw new Exception("Baking mixed local settings with shared readiness.");

            using var entities = executors.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                var executor = manager.GetComponentData<ProgramExecutor>(entity);
                if (executor.Robot == entity || !manager.HasComponent<PhysicsVelocity>(executor.Robot)
                    || manager.IsComponentEnabled<MoveIntent>(entity) || manager.IsComponentEnabled<TurnIntent>(entity))
                    throw new Exception("Baked executor link or initial intent state is invalid.");
                if (manager.GetComponentObject<ProgramExecution>(entity).Frames == null)
                    throw new Exception("Baked managed execution stack is missing.");
                if (manager.GetComponentData<LocalTransform>(executor.Robot).Position.z != 0)
                    throw new Exception("Baked body is outside the playing plane.");
            }

            // Export scene entities only, as Unity's scene writer does. Baking
            // systems also own temporary singleton entities that are not scene data.
            using var sceneEntities = manager.CreateEntityQuery(new EntityQueryDesc
            {
                Any = new[] { ComponentType.ReadOnly<MatchState>(), ComponentType.ReadOnly<ProgramExecutor>(), ComponentType.ReadOnly<PhysicsCollider>() }
            });
            using var export = new World("Edit-mode baked scene export");
            export.EntityManager.MoveEntitiesFrom(manager, sceneEntities);
            using var writer = new MemoryBinaryWriter();
            SerializeUtility.SerializeWorld(export.EntityManager, writer, out var references);
            return "Baked the saved subscene in an isolated Edit Mode world: one match, four bodies, four separate executors, disabled intents and valid links. ECS world serialization, including managed execution data and collider blobs, succeeded. No game or physics loop was started.";
        }
        finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
    }
}
