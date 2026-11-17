using System;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Sprint2.Editor;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using UBlockly;
using Unity.Entities;
using UnityEditor;
using UnityEngine;

public static class HasPaintChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode required.");

        AssetDatabase.Refresh();
        Blockly.Dispose();
        Blockly.Init();

        var workspace = new Workspace();
        try
        {
            var save = typeof(ProgrammingBlocksSetup).GetMethod("SaveBlock", BindingFlags.Static | BindingFlags.NonPublic);
            var prefab = (GameObject)save.Invoke(null, new object[] { workspace, "unit_has_paint" });
            var settings = BlockResMgr.Get();
            settings.AddBlockViewPrefab(prefab);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();

            if (!ToolboxConfig.Load().BlockCategoryList.Any(category =>
                    category.CategoryName == "paint" && category.BlockList.Contains("unit_has_paint")))
                throw new Exception("Block missing from paint category.");
            if (settings.LoadBlockViewPrefab("unit_has_paint") == null)
                throw new Exception("Saved prefab missing.");
        }
        finally { workspace.Dispose(); }

        var compiler = typeof(Sprint2.Programming.Compilation.BlockProgramCompiler).Assembly
            .GetType("Sprint2.Programming.Compilation.ExpressionCompiler");
        var expression = (Expression<bool>)compiler.GetMethod("Boolean").Invoke(null,
            new object[] { XElement.Parse("<block type='unit_has_paint' id='paint-check'/>") });

        using var world = new World("Has paint verification");
        var manager = world.EntityManager;
        var robot = manager.CreateEntity(typeof(RobotPaint));
        var context = new ObjectProgramContext(manager, robot, new ProgramExecution());

        foreach (float amount in new[] { 0f, 0.5f, 1f, 100f, 0f })
        {
            manager.SetComponentData(robot, new RobotPaint { Amount = amount });
            if (ProgramExpressionEvaluator.Boolean(expression, context) != (amount > 0))
                throw new Exception("Wrong paint condition for " + amount);
        }

        return "PASS: paint category, saved prefab, Boolean compilation, empty/positive/depleted paint. No Play Mode.";
    }
}
