using System;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Programming;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Selection;
using UBlockly;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class PainterMapPickingChecks
{
    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        Blockly.Dispose();
        Blockly.Init();
        using var world = new World("Map selection only");
        var previous = World.DefaultGameObjectInjectionWorld;
        var manager = world.EntityManager;
        var target = manager.CreateEntity(typeof(ObjectReferenceId), typeof(LocalTransform), typeof(ColorAffiliation), typeof(WorldObject));
        manager.SetComponentData(target, new ObjectReferenceId { Value = 555 });
        manager.SetComponentData(target, LocalTransform.FromPosition(new Unity.Mathematics.float3(2, 3, 0)));
        manager.SetComponentData(target, new WorldObject { Type = WorldObjectType.MovablePoi });
        var viewport = new GameObject("Verification viewport", typeof(RectTransform), typeof(MapObjectPicker));
        var editorObject = new GameObject("Verification feedback", typeof(RectTransform), typeof(Text), typeof(NativeProgrammingEditor));
        var cameraObject = new GameObject("Verification camera", typeof(Camera));
        var workspace = new Workspace();
        try
        {
            World.DefaultGameObjectInjectionWorld = world;
            var rect = viewport.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1000, 1000);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 10;
            camera.aspect = 1;
            camera.transform.position = new Vector3(0, 0, -20);
            var picker = viewport.GetComponent<MapObjectPicker>();
            picker.ArenaCamera = camera;
            picker.Editor = editorObject.GetComponent<NativeProgrammingEditor>();
            picker.Editor.Feedback = editorObject.GetComponent<Text>();
            typeof(MapObjectPicker).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(picker, null);
            var block = workspace.NewBlock("unit_map_object");
            var field = block.GetField("OBJECT");
            MapObjectPicker.Begin(field);
            picker.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Left, position = new Vector2(100, 150) });
            if (field.GetValue() != "555|Кружок №555") throw new Exception("Viewport click did not bind the object: " + field.GetValue());
            return "PASS: a click through viewport coordinates selects the actual ECS circle and stores its stable ID in the block field. No game was started.";
        }
        finally
        {
            World.DefaultGameObjectInjectionWorld = previous;
            workspace.Dispose();
            Object.DestroyImmediate(viewport);
            Object.DestroyImmediate(editorObject);
            Object.DestroyImmediate(cameraObject);
        }
    }
}
