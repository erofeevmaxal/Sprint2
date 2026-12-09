using System;
using System.Linq;
using System.Xml.Linq;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;

public static class TutorialExampleAssetsChecks
{
    private const string Directory = "Assets/Game/Programming/Examples/";

    public static string Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        Blockly.Init();
        CheckAsset("Shooter", CheckShooter);
        CheckAsset("ShortRoute", CheckRoute);
        return "PASS: both example assets compile; exact command trees, palette blocks, XML roundtrip, mutations and independent workspaces. No Play Mode.";
    }

    private static void CheckAsset(string name, Action<RobotProgram> check)
    {
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(Directory + name + ".xml");
        Require(asset != null, "Missing TextAsset: " + name);
        string original = asset.text;
        var document = XElement.Parse(original);
        var blocks = document.Descendants("block").ToArray();
        var ids = blocks.Select(block => (string)block.Attribute("id")).ToArray();
        Require(ids.All(id => !string.IsNullOrWhiteSpace(id)) && ids.Distinct().Count() == ids.Length,
            name + " must have unique source IDs.");
        var palette = ToolboxConfig.Load().BlockCategoryList.SelectMany(category => category.BlockList).ToArray();
        Require(blocks.All(block => palette.Contains((string)block.Attribute("type"))), "Example uses a hidden block.");
        Require(!blocks.Any(block => ((string)block.Attribute("type")).StartsWith("unit_map_", StringComparison.Ordinal)),
            "An example contains a map reference.");
        check(Compile(original));

        var first = new Workspace();
        var second = new Workspace();
        try
        {
            Xml.DomToWorkspace(Xml.TextToDom(original), first);
            Xml.DomToWorkspace(Xml.TextToDom(original), second);
            string roundtrip = Xml.DomToText(Xml.WorkspaceToDom(first));
            check(Compile(roundtrip));
            Require(ids.All(id => first.GetBlockById(id) != null && second.GetBlockById(id) != null),
                "XML import did not preserve source IDs in separate workspaces.");

            string seconds = name == "Shooter" ? "shooter_seconds" : "route_seconds";
            Require(!ReferenceEquals(first.GetBlockById(seconds), second.GetBlockById(seconds)),
                "Two examples share a block instance.");
            first.GetBlockById(seconds).SetFieldValue("VALUE", "9");
            Require(second.GetBlockById(seconds).GetFieldValue("VALUE") == "1" && asset.text == original,
                "Editing a copy changed another copy or the TextAsset.");
            check(Compile(Xml.DomToText(Xml.WorkspaceToDom(second))));
        }
        finally
        {
            first.Dispose();
            second.Dispose();
        }
    }

    private static void CheckShooter(RobotProgram program)
    {
        CheckStates(program);
        Require(program.InitialState.Body.Commands.Count == 0, "Shooter start must be empty.");
        var body = program.DefaultState.Body.Commands;
        Require(body.Count == 2 && body[0] is ShootingCommand { Action: ShootingAction.Shoot, Target: null },
            "Shooter must attack without aiming or movement.");
        CheckWait(body[1]);
    }

    private static void CheckRoute(RobotProgram program)
    {
        CheckStates(program);
        Require(program.InitialState.Body.Commands.Count == 1 && program.InitialState.Body.Commands[0] is RepeatCommand,
            "Route must run its loop once from start.");
        var repeat = (RepeatCommand)program.InitialState.Body.Commands[0];
        Require(repeat.Count == 4 && repeat.Body.Commands.Count == 2, "Route must have four move/turn pairs.");
        Require(repeat.Body.Commands[0] is MoveCommand { Limit: MoveLimit.Distance, Amount: 1 },
            "Route must move one cell, without waiting for collision.");
        Require(repeat.Body.Commands[1] is TurnCommand { Absolute: false, Degrees: 90 },
            "Route must turn 90 degrees relative to its heading.");
        Require(program.DefaultState.Body.Commands.Count == 1, "Route update must only wait.");
        CheckWait(program.DefaultState.Body.Commands[0]);
    }

    private static void CheckStates(RobotProgram program) => Require(program.States.Count == 2
        && program.InitialState.Name == "start" && program.DefaultState.Name == "update"
        && !ReferenceEquals(program.InitialState, program.DefaultState), "Initial/default states changed.");

    private static void CheckWait(Command command) => Require(command is WaitCommand
        { Condition: null, Duration: LiteralExpression<int> { Value: 1 } }, "Expected a one-second TIME wait.");

    private static RobotProgram Compile(string xml)
    {
        Require(BlockProgramCompiler.TryCompile(xml, out var program, out var error), error?.Message);
        return program;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
