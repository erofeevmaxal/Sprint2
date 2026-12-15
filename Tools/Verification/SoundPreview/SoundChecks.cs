using System;
using System.Linq;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Presentation.Audio;
using Sprint2.Presentation.Menu;
using Sprint2.Presentation.Results;
using Sprint2.Presentation.Simulation;
using Sprint2.Robots;
using Sprint2.WorldObjects.Combat;
using Sprint2.WorldObjects.Paint;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SoundChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only");
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Game/Scenes/Main.unity");
        try
        {
            var roots = scene.GetRootGameObjects();
            var sounds = roots.SelectMany(r => r.GetComponentsInChildren<MatchSounds>(true)).Single();
            var source = sounds.GetComponent<AudioSource>();
            Check(source && source.enabled && !source.playOnAwake && source.spatialBlend == 0, "2D source");
            Check(roots.SelectMany(r => r.GetComponentsInChildren<AudioListener>(true)).Count(l => l.enabled) == 1,
                "Expected one listener");
            Check(sounds.GetComponent<MatchControlsView>().Editor && sounds.GetComponentInChildren<RoundResultsView>(true),
                "Missing controls or results");

            var menu = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Presentation/Menu/Prefabs/StartMenu.prefab");
            var click = menu.GetComponent<StartMenuView>().GetComponent<AudioSource>();
            Check(click && click.clip == sounds.Click && !click.playOnAwake && Mathf.Approximately(click.volume, 0.3f),
                "Start menu click");
            var clips = new[] { sounds.Click, sounds.Card, sounds.Block, sounds.Rejected, sounds.Deploy, sounds.Assigned,
                sounds.Shot, sounds.Splash, sounds.Hit, sounds.Destroyed, sounds.Victory, sounds.Defeat, sounds.Draw, sounds.Signal };
            string[] names = { "Click_014", "Card_005", "Block_001", "Rejected_042", "Deploy_056", "Assigned_031", "Shot_035",
                "Splash_032", "Hit_040", "Destroyed_043", "Victory_027", "Defeat_075", "Draw_078", "Signal" };
            for (int i = 0; i < clips.Length; i++)
            {
                var clip = clips[i];
                Check(clip && clip.name == names[i] && clip.channels == 2 && clip.frequency == 48000 &&
                    clip.samples > 0 && clip.length < 1.5f, names[i]);
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                Check(importer.defaultSampleSettings.compressionFormat == AudioCompressionFormat.PCM, names[i] + " PCM");
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }

        CheckEvents();
        return "PASS: Main, menu click, listener, 2D source, 14 stereo PCM clips, shot, splash, damage and destruction events";
    }

    private static void CheckEvents()
    {
        using var world = new World("Sound event checks");
        world.SetTime(new TimeData(1, 1f / 60));
        var em = world.EntityManager;
        var match = em.CreateEntity(typeof(MatchState), typeof(ArenaEvents));
        em.SetComponentData(match, new MatchState { Running = true });
        var robot = em.CreateEntity(typeof(RobotIdentity), typeof(CombatHealth), typeof(ColorAffiliation), typeof(LocalTransform));
        em.SetComponentData(robot, new CombatHealth { Current = 30, Maximum = 50, HitAt = 1 });
        var health = world.GetOrCreateSystemManaged<CombatHealthSystem>();
        health.Update();
        Check(em.GetComponentData<ArenaEvents>(match).RobotHits == 1, "Hit");
        world.SetTime(new TimeData(2, 1f / 60));
        health.Update();
        Check(em.GetComponentData<ArenaEvents>(match).RobotHits == 1, "Old damage repeated");
        em.SetComponentData(robot, new CombatHealth { Current = 0, HitAt = 2 });
        health.Update();
        Check(em.GetComponentData<ArenaEvents>(match).RobotLosses == 1 && !em.Exists(robot), "Destroyed");

        var emptyWorld = new PhysicsWorld(0, 0, 0);
        emptyWorld.CollisionWorld.BuildBroadphase(ref emptyWorld, 1f / 60, float3.zero);
        using var physics = emptyWorld;
        var singleton = em.CreateEntity(typeof(PhysicsWorldSingleton));
        em.SetComponentData(singleton, new PhysicsWorldSingleton { PhysicsWorld = physics });
        var bullet = em.CreateEntity(typeof(PaintProjectile), typeof(LocalTransform), typeof(ColorAffiliation));
        var projectiles = world.GetOrCreateSystemManaged<PaintProjectileSystem>();
        projectiles.Update();
        projectiles.Update();
        Check(em.GetComponentData<ArenaEvents>(match).Shots == 1, "Expected one shot across two steps");

        em.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
        var paint = em.GetComponentData<PaintProjectile>(bullet);
        paint.Speed = 1;
        paint.Direction = new float2(1, 0);
        paint.SplashPrefab = em.CreateEntity(typeof(Prefab), typeof(LocalTransform));
        em.SetComponentData(bullet, paint);
        em.SetComponentData(bullet, LocalTransform.FromPosition(new float3(0.5f, 0.5f, 0)));
        projectiles.Update();
        var splash = world.GetOrCreateSystemManaged<PaintSplashSystem>();
        splash.Update();
        splash.Update();
        Check(em.GetComponentData<ArenaEvents>(match).Splashes == 1, "One splash for a group of drops");
    }

    private static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
    }
}
