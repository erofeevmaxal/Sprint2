using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        public Texture2D[] RobotPortraits;
        private RectTransform arenaViewport;
        private Canvas matchCanvas;
        private int draggingProgram = -1;
        private int draggingRobot = -1;
        private float robotDragClockwiseDegrees;
        private string draggedXml;
        private Vector2 dragStart;
        private Vector2 pointer;
        private bool pointerDown;
        private bool pointerUp;

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            hoveredRobotKind = null;
            ProcessDeployment(true);
            DrawRobotTooltip();
        }

        private void UpdateDeployment()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            var screen = mouse.position.ReadValue();
            pointer = new Vector2(screen.x, Screen.height - screen.y);
            pointerDown = mouse.leftButton.wasPressedThisFrame;
            pointerUp = mouse.leftButton.wasReleasedThisFrame;
            ProcessDeployment(false);
        }

        private void ProcessDeployment(bool draw)
        {
            if (BlockHelpOpen) { inspectionPointerDown = false; CancelDeploymentDrag(); return; }
            if (Editor == null || !Editor.IsInitialized) return;
            if (arenaViewport == null)
            {
                arenaViewport = GetComponentInChildren<ArenaViewportNavigation>(true)?.transform as RectTransform;
                matchCanvas = GetComponentInParent<Canvas>();
            }
            if (arenaViewport == null || matchCanvas == null) return;

            bool blocked = TutorialBlocksPointer(pointer) || BlockHelpBlocksPointer(pointer)
                || InspectorBlocksPointer(pointer);
            if (!draw && blocked) CancelDeploymentDrag();
            bool down = !draw && pointerDown && !blocked;
            bool up = !draw && pointerUp && !blocked;
            bool connected = Connect();
            bool running = connected && matchQuery.GetSingleton<MatchState>().Running;
            if (Editor.gameObject.activeInHierarchy) DrawEditorPrograms(draw, running, down);
            var arena = ScreenRect(arenaViewport);
            var camera = Camera.main;
            if (draw && running && camera != null && arenaViewport.gameObject.activeInHierarchy)
            {
                DrawCombatHealth(arena, camera, pointer);
                DrawInspectionMarker(arena, camera);
            }
            if (!running || !arenaViewport.gameObject.activeInHierarchy)
            {
                draggingRobot = draggingProgram = -1;
                inspectionPointerDown = false;
                return;
            }

            var match = matchQuery.GetSingletonEntity();
            var settings = world.EntityManager.GetComponentData<RoundRoster>(match);
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            var deployment = world.EntityManager.GetBuffer<PlayerDeployment>(match, true)[player];
            var roster = world.EntityManager.GetBuffer<RobotRosterEntry>(match, true);
            if (!Editor.gameObject.activeInHierarchy)
            {
                for (int i = 0; i < Editor.ProgramCount; i++)
                {
                    var card = new Rect(arena.x + 8, arena.y + 98 * matchCanvas.scaleFactor + 30 * i, 126, 26);
                    if (draw) GUI.Box(card, Editor.ProgramName(i));
                    if (down && card.Contains(pointer)) BeginProgram(i, pointer);
                }
            }

            var hand = HandBounds(arena, roster.Length);
            if (draw) DrawHandTray(hand, deployment.Elixir / settings.MaxElixir, settings.MaxElixir);
            for (int i = 0; i < roster.Length; i++)
            {
                var card = HandCard(hand, i, roster.Length);
                bool available = deployment.Elixir >= roster[i].Cost && roster[i].Prefab != Entity.Null;
                if (draw)
                {
                    DrawHandCard(card, RobotPortraits[i], available, draggingRobot == i);
                    if (card.Contains(pointer) && roster[i].Prefab != Entity.Null)
                        HoverRobot(world.EntityManager.GetComponentData<RobotAttack>(roster[i].Prefab).Kind, card, arena);
                }
                if (down && available && card.Contains(pointer))
                {
                    draggingRobot = i;
                    robotDragClockwiseDegrees = DeploymentSystem.DefaultClockwiseDegrees(player);
                    dragStart = pointer;
                }
            }

            if (camera == null) return;
            if (!draw) UpdateInspectionPointer(arena, hand, camera, player, blocked);
            bool moved = Vector2.Distance(pointer, dragStart) >= 5;
            if (moved && draggingRobot >= 0)
            {
                if (draw) DrawDraggedRobot();
                else UpdateDragRotation(settings.DeploymentRotationDegreesPerSecond);
            }
            else if (draw && moved && draggingProgram >= 0)
                GUI.Box(new Rect(pointer.x + 12, pointer.y + 10, 126, 28), Editor.ProgramName(draggingProgram));

            if (!up) return;
            if (moved && arena.Contains(pointer) && !hand.Contains(pointer))
            {
                var uv = new Vector3((pointer.x - arena.xMin) / arena.width,
                    (arena.yMax - pointer.y) / arena.height, -camera.transform.position.z);
                var position = camera.ViewportToWorldPoint(uv);
                var system = world.GetExistingSystemManaged<DeploymentSystem>();
                if (draggingRobot >= 0)
                    system.Deploy(player, draggingRobot, CellCoordinates.FromPosition(new float2(position.x, position.y)),
                        robotDragClockwiseDegrees);
                else if (draggingProgram >= 0)
                    DropProgram(system, new float2(position.x, position.y), player);
            }
            draggingRobot = draggingProgram = -1;
        }

        private void UpdateDragRotation(float degreesPerSecond)
        {
            var keyboard = Keyboard.current;
            if (!Mouse.current.leftButton.isPressed || keyboard == null || !keyboard.rKey.isPressed) return;

            float direction = keyboard.ctrlKey.isPressed ? -1f : 1f;
            robotDragClockwiseDegrees = Mathf.Repeat(
                robotDragClockwiseDegrees + direction * degreesPerSecond * Time.unscaledDeltaTime, 360f);
        }

        private void DrawEditorPrograms(bool draw, bool running, bool down)
        {
            if (Editor.ProgramMenuOpen) return;
            if (running && down)
            {
                for (int i = 0; i < Editor.ProgramCount; i++)
                {
                    var tab = ScreenRect((RectTransform)Editor.UnitButtons[i].transform);
                    if (!tab.Contains(pointer)) continue;
                    BeginProgram(i, pointer);
                    break;
                }
            }

            var tabs = ScreenRect(Editor.ProgramTabs);
            var add = new Rect(tabs.xMax - 27, tabs.yMax + 3, 24, 23);
            if (draw) GUI.Box(add, "+");
            if (down && add.Contains(pointer)) Editor.AddProgram();
        }

        private void BeginProgram(int index, Vector2 pointer)
        {
            draggingProgram = index;
            draggedXml = Editor.ProgramSnapshot(index);
            dragStart = pointer;
        }

        private void DropProgram(DeploymentSystem system, float2 position, int player)
        {
            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(LocalTransform));
            using var entities = query.ToEntityArray(Allocator.Temp);
            Entity closest = Entity.Null;
            float distance = 1.1f * 1.1f;
            foreach (var entity in entities)
            {
                var identity = manager.GetComponentData<RobotIdentity>(entity);
                if (identity.Player != player) continue;
                float candidate = math.distancesq(position, manager.GetComponentData<LocalTransform>(entity).Position.xy);
                if (candidate >= distance) continue;
                distance = candidate;
                closest = entity;
            }
            if (closest == Entity.Null) return;
            if (!Sprint2.Programming.Compilation.BlockProgramCompiler.TryCompile(draggedXml, out _, out var error))
            {
                Editor.Feedback.text = error.Message;
                return;
            }
            system.Assign(player, closest, draggingProgram, draggedXml);
        }

        private Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var camera = matchCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : matchCanvas.worldCamera;
            var minimum = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var maximum = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            return Rect.MinMaxRect(minimum.x, Screen.height - maximum.y, maximum.x, Screen.height - minimum.y);
        }
    }
}
