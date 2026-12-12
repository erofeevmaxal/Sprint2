using System.Collections.Generic;
using Sprint2.Programming;
using Sprint2.Robots;
using UBlockly.UGUI;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private bool inspectionPointerDown;
        private Vector2 inspectionPointerStart;
        private readonly List<RaycastResult> inspectionHits = new();

        private bool InspectorBlocksPointer(Vector2 guiPoint) => InspectorPanel != null
            && InspectorPanel.gameObject.activeInHierarchy && ScreenRect(InspectorPanel.Rect).Contains(guiPoint);

        private void UpdateInspectionPointer(Rect arena, Rect hand, Camera camera, int player, bool blocked)
        {
            if (InspectorPanel == null) return;
            var mouse = Mouse.current;
            var picker = arenaViewport.GetComponent<MapObjectPicker>();
            bool unavailable = blocked || Editor.ProgramMenuOpen || picker is { BlocksRobotInspection: true }
                || matchCanvas.GetComponentInChildren<BaseDialog>() != null
                || draggingRobot >= 0 || draggingProgram >= 0
                || ((pointerDown || pointerUp) && !InspectionSurfaceUnderPointer())
                || (mouse != null && (mouse.middleButton.isPressed || mouse.rightButton.isPressed));

            if (unavailable) { inspectionPointerDown = false; return; }
            if (pointerDown)
            {
                inspectionPointerDown = arena.Contains(pointer) && !hand.Contains(pointer);
                inspectionPointerStart = pointer;
            }
            if (inspectionPointerDown && Vector2.Distance(pointer, inspectionPointerStart) >= 5)
                inspectionPointerDown = false;
            if (!pointerUp) return;
            bool select = inspectionPointerDown && arena.Contains(pointer) && !hand.Contains(pointer);
            inspectionPointerDown = false;
            if (!select) return;

            var uv = new Vector3((pointer.x - arena.xMin) / arena.width,
                (arena.yMax - pointer.y) / arena.height, -camera.transform.position.z);
            var position = camera.ViewportToWorldPoint(uv);
            var robot = FindInspectedRobot(new float2(position.x, position.y), player);
            if (robot == inspectedRobot) return;
            ClearInspection();
            inspectedRobot = robot;
            InspectorPanel.DetailsScroll.verticalNormalizedPosition = 1;
        }

        private bool InspectionSurfaceUnderPointer()
        {
            var events = EventSystem.current;
            if (events == null) return true;
            var data = new PointerEventData(events)
            {
                position = new Vector2(pointer.x, Screen.height - pointer.y)
            };
            inspectionHits.Clear();
            events.RaycastAll(data, inspectionHits);
            return inspectionHits.Count > 0 && inspectionHits[0].gameObject == arenaViewport.gameObject;
        }

        private Entity FindInspectedRobot(float2 point, int player)
        {
            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(LocalTransform));
            using var robots = query.ToEntityArray(Allocator.Temp);
            var closest = Entity.Null;
            float distance = 1.1f * 1.1f;
            foreach (var robot in robots)
            {
                if (manager.GetComponentData<RobotIdentity>(robot).Player != player) continue;
                float squared = math.distancesq(manager.GetComponentData<LocalTransform>(robot).Position.xy, point);
                if (squared >= distance) continue;
                closest = robot;
                distance = squared;
            }
            return closest;
        }

        private void DrawInspectionMarker(Rect arena, Camera camera)
        {
            if (inspectedRobot == Entity.Null || !world.EntityManager.Exists(inspectedRobot)
                || !world.EntityManager.HasComponent<LocalTransform>(inspectedRobot)) return;
            var position = world.EntityManager.GetComponentData<LocalTransform>(inspectedRobot).Position;
            var uv = camera.WorldToViewportPoint(new Vector3(position.x, position.y, position.z));
            if (uv.z <= 0 || uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) return;

            var center = new Vector2(uv.x * arena.width, (1 - uv.y) * arena.height);
            float radius = Mathf.Clamp(arena.height / (camera.orthographicSize * 2), 8, 40);
            var previous = GUI.color;
            GUI.BeginGroup(arena);
            GUI.color = InspectorPanel.Title.color;
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(center.x - radius, center.y + radius - 2, radius * 2, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, 2, radius * 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(center.x + radius - 2, center.y - radius, 2, radius * 2), Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.EndGroup();
        }
    }
}
