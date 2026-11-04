using System;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class PainterProgramChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        string xml = @"<xml><block type='unit_state' id='main'><field name='NAME'>Main</field><field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field><next>
          <block type='unit_create' id='create'><field name='NAME'>цель</field><field name='TYPE'>Entity</field><value name='VALUE'><block type='unit_map_object'><field name='OBJECT'>101|Кружок №101</field></block></value><next>
          <block type='unit_navigate_to_object' id='navigate'><value name='ENTITY'><block type='unit_get'><field name='NAME'>цель</field></block></value><value name='DISTANCE'><block type='unit_int'><field name='VALUE'>2</field></block></value><next>
          <block type='unit_if' id='near'><value name='CONDITION'><block type='unit_object_near'><value name='ENTITY'><block type='unit_get'><field name='NAME'>цель</field></block></value><value name='RADIUS'><block type='unit_int'><field name='VALUE'>3</field></block></value></block></value><statement name='BODY'>
          <block type='unit_launch_object' id='launch'><value name='ENTITY'><block type='unit_get'><field name='NAME'>цель</field></block></value><value name='ANGLE'><block type='unit_int'><field name='VALUE'>90</field></block></value><value name='FORCE'><block type='unit_int'><field name='VALUE'>50</field></block></value></block>
          </statement></block></next></block></next></block></next></block></xml>";
        Check(BlockProgramCompiler.TryCompile(xml, out var program, out var error), error?.Message);
        Check(program.InitialState.Body.Commands[0] is VariableCommand, "Variable command lost.");
        Check(program.InitialState.Body.Commands[1] is MoveToObjectCommand move && move.AvoidObstacles, "Navigation command lost.");
        Check(program.InitialState.Body.Commands[2] is IfCommand conditional && conditional.Condition is ObjectNearExpression, "Proximity expression lost.");

        Blockly.Dispose();
        Blockly.Init();
        var workspace = new Workspace();
        try
        {
            UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(xml), workspace);
            string saved = UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(workspace));
            Check(saved.Contains("101|Кружок №101"), "Map reference did not survive serialization.");
            Check(BlockProgramCompiler.TryCompile(saved, out _, out error), error?.Message);
            var block = workspace.NewBlock("unit_map_object");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Programming/Blocks/Prefabs/Block_unit_map_object.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                foreach (var view in instance.GetComponentsInChildren<BaseView>(true))
                    Check(view.Childs.All(child => child != null), "Broken field-view references.");
                var field = instance.GetComponentInChildren<MapObjectFieldView>(true);
                field.InitComponents();
                field.BindModel(block.GetField("OBJECT"));
                Check(field.Parent.Childs.Contains(field), "Map field is absent from the parent's serialized children.");
                block.GetField("OBJECT").SetValue("101|Кружок №101");
                // Edit Mode does not register observers; directly exercise display and click setup.
                typeof(MapObjectFieldView).GetMethod("OnValueChanged", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(field, new object[] { "101|Кружок №101" });
                typeof(MapObjectFieldView).GetMethod("RegisterTouchEvent", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(field, null);
                var input = field.GetComponentInChildren<UnityEngine.UI.InputField>();
                Check(input.text == "Кружок №101" && input.readOnly, "Map selection field is not readable.");
                Check(input.GetComponent<UnityEngine.EventSystems.EventTrigger>().triggers.Count == 1, "Map selection click handler missing.");
                field.UnBindModel();
            }
            finally { Object.DestroyImmediate(instance); }
        }
        finally { workspace.Dispose(); }
        return "PASS: selected object → Entity variable → smooth navigation → proximity condition → launch compiles and round-trips; saved map field binds correctly and exposes a click handler. No game was started.";
    }

    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
}
