using System;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Presentation.Results;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class Fixes8Checks
{
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;

    public static string Run()
    {
        Check(SoloSession.ControlsBothTeams, "The default solo session must be the sandbox.");
        using var world = new World("Fixes 8");
        CheckStartingPaint(world);
        CheckBotPlacement(world);
        CheckSignals(world);
        CheckStamina();
        CheckScorePrefab();
        return "PASS: sandbox default, separate signal channels, starting paint, bot footprint, stamina, and saved score HUD.";
    }

    private static void CheckStartingPaint(World world)
    {
        var manager = world.EntityManager;
        foreach (var color in new[] { AffiliationColor.Red, AffiliationColor.Blue })
        {
            var home = manager.CreateEntity(typeof(StartingTerritory), typeof(ColorAffiliation), typeof(LocalTransform));
            manager.SetComponentData(home, new ColorAffiliation { Color = color });
        }

        var upper = AddCell(manager, -8, 12, TerritoryOwner.Blue);
        var lower = AddCell(manager, 8, -9, TerritoryOwner.Red);
        var center = AddCell(manager, -2, 1, TerritoryOwner.Blue);
        world.GetOrCreateSystemManaged<StartingTerritorySystem>().Update();
        Check(manager.GetComponentData<CellOwner>(upper).Value == TerritoryOwner.Red &&
            manager.GetComponentData<CellOwner>(lower).Value == TerritoryOwner.Blue &&
            manager.GetComponentData<CellOwner>(center).Value == TerritoryOwner.Neutral, "Unexpected starting paint.");
    }

    private static void CheckBotPlacement(World world)
    {
        var manager = world.EntityManager;
        var deployment = world.GetOrCreateSystemManaged<DeploymentSystem>();
        var bot = world.GetOrCreateSystemManaged<RedBotSystem>();
        var method = typeof(RedBotSystem).GetMethod("TryFindDeploymentCell", Internal);
        var prefab = manager.CreateEntity(typeof(Prefab), typeof(RobotMotion));
        manager.SetComponentData(prefab, new RobotMotion { Radius = 1.65f });
        var target = new float2(10.5f, 4.5f);
        AddCell(manager, 10, 4, TerritoryOwner.Red);
        object[] args = { deployment, prefab, target, default(int2) };
        Check(!(bool)method.Invoke(bot, args), "A lone red cell must be rejected by the bot.");

        for (int y = 2; y <= 6; y++)
        for (int x = 8; x <= 12; x++)
            if (x != 10 || y != 4) AddCell(manager, x, y, TerritoryOwner.Red);
        Check((bool)method.Invoke(bot, args) && ((int2)args[3]).Equals(new int2(10, 4)),
            "The bot must choose the nearest cell meeting the footprint requirement.");
    }

    private static Entity AddCell(EntityManager manager, int x, int y, TerritoryOwner owner)
    {
        var cell = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
        manager.SetComponentData(cell, new ArenaCell { Coordinate = new int2(x, y) });
        manager.SetComponentData(cell, new CellOwner { Value = owner });
        return cell;
    }

    private static void CheckSignals(World world)
    {
        var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var set = typeof(ProgramExecutorSystem).GetMethod("SetSignal", Internal);
        var read = typeof(ProgramExecutorSystem).GetMethod("SignalOn", Internal);
        bool On(int player) => (bool)read.Invoke(runner, new object[] { player, default(SignalColor) });
        void Set(int player, bool on) => set.Invoke(runner, new object[] { player, default(SignalColor), on });

        Set(1, true);
        Check(!On(0) && On(1), "The two teams must have separate channels.");
        Set(0, true);
        Set(1, true);
        Check(On(0) && On(1), "One manual input can set both channels to the same value.");
        Set(0, false);
        Set(1, false);
        Check(!On(0) && !On(1), "Both manual channels must switch off.");
    }

    private static void CheckStamina()
    {
        var method = typeof(ProgramExecutorSystem).GetMethod("MatchesStamina", BindingFlags.Static | BindingFlags.NonPublic);
        bool Matches(StaminaTest test, float value) => (bool)method.Invoke(null, new object[]
            { test, new RobotAttack { Stamina = value, MaxStamina = 6 } });
        var block = new RuleBlock(BlockKind.Stamina);
        Check(block.Stamina == StaminaTest.Empty && block.Valid(new RuleBook(), null), "Invalid default stamina condition.");
        var program = new RuleProgram();
        var line = new RuleLine { Test = block };
        line.Actions.Add(new RuleBlock(BlockKind.Wait));
        program.Lines.Add(line);
        Check(RuleCompiler.Compile(program, new RuleBook()) != null, "Stamina rule must compile.");
        Check(Matches(StaminaTest.Empty, 0) && !Matches(StaminaTest.Empty, 0.1f) &&
            Matches(StaminaTest.Full, 6) && !Matches(StaminaTest.Full, 5.9f) &&
            Matches(StaminaTest.BelowHalf, 2.9f) && !Matches(StaminaTest.BelowHalf, 3) &&
            Matches(StaminaTest.AboveHalf, 3.1f) && !Matches(StaminaTest.AboveHalf, 3), "Incorrect stamina thresholds.");
    }

    private static void CheckScorePrefab()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Game/Presentation/Results/Prefabs/TerritoryScore.prefab");
        var score = root.GetComponent<TerritoryScoreView>();
        var labels = root.GetComponentsInChildren<Text>(true);
        Check(labels.Length == 1 && labels[0] == score.Timer && root.transform.childCount == 2 &&
            score.BlueFill != null && score.RedFill != null, "The paint bar should only have the team fills and timer.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
