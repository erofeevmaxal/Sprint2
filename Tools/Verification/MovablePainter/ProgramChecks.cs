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
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class PainterProgramChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        string xml = @"<xml><block type='unit_state' id='main'><field name='NAME'>Main</field><field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field><next>
          <block type='unit_create' id='create'><field name='NAME'>цель</field><field name='TYPE'>Entity</field><value name='VALUE'><block type='unit_map_object' id='map-target'><field name='OBJECT'>101|Кружок №101</field></block></value><next>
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
            var block = workspace.GetBlockById("map-target");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Programming/Blocks/Prefabs/Block_unit_map_object.prefab");
            var shell = new GameObject("Map selection check", typeof(RectTransform), typeof(ProgrammingMenu));
            try
            {
                var editor = shell.AddComponent<NativeProgrammingEditor>();
                editor.Feedback = shell.AddComponent<Text>();
                shell.AddComponent<MapObjectPicker>().Editor = editor;

                var instance = Object.Instantiate(prefab, shell.transform);
                foreach (var view in instance.GetComponentsInChildren<BaseView>(true))
                    Check(view.Childs.All(child => child != null), "Broken field-view references.");
                var field = instance.GetComponentInChildren<MapObjectFieldView>(true);
                field.InitComponents();
                var model = block.GetField("OBJECT");
                field.BindModel(model);
                Check(field.Parent.Childs.Contains(field), "Map field is absent from the parent's serialized children.");
                var button = field.GetComponentInChildren<Button>();
                var label = button.GetComponentInChildren<Text>();
                Check(label.text == "Кружок №101 · Сменить", "Loaded map reference label lost.");
                Check(button.targetGraphic.raycastTarget, "The map selection button cannot receive pointer events.");

                // Edit Mode does not register the runtime listener or model observer.
                typeof(MapObjectFieldView).GetMethod("RegisterTouchEvent", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(field, null);
                var click = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
                var handler = ExecuteEvents.ExecuteHierarchy(label.gameObject, click, ExecuteEvents.pointerClickHandler);
                Check(handler == button.gameObject, "The map selection button did not receive the click.");
                Check(label.text == "Укажи объект на карте" && editor.Feedback.text.StartsWith("Выбери объект на поле"),
                    "Clicking a loaded reference did not start map selection.");
                Check(model.GetValue() == "101|Кружок №101", "Starting selection changed the reference.");

                model.SetValue("102|Кружок №102");
                typeof(MapObjectFieldView).GetMethod("OnValueChanged", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(field, new object[] { model.GetValue() });
                Check(label.text == "Кружок №102 · Сменить", "Map selection field did not show the replacement.");
                string updated = UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(workspace));
                Check(updated.Contains("102|Кружок №102") && !updated.Contains("101|Кружок №101"), "Replacement did not persist on the original block.");
                Check(BlockProgramCompiler.TryCompile(updated, out _, out error), error?.Message);
                field.UnBindModel();
            }
            finally { Object.DestroyImmediate(shell); }
        }
        finally { workspace.Dispose(); }
        return "PASS: a pointer click on a loaded map reference starts selection, and the replacement persists on the same block. Navigation and launch compile after saving. No game was started.";
    }

    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
}
