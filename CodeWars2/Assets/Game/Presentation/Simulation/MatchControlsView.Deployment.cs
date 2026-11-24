using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Robots;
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
        private static readonly string[] RobotNames = { "Обычный", "Танк", "Тяжёлый", "Веер", "Толкач" };
        private RectTransform arenaViewport;
        private Canvas matchCanvas;
        private int draggingProgram = -1;
        private int draggingRobot = -1;
        private string draggedXml;
        private Vector2 dragStart;
        private Vector2 pointer;
        private bool pointerDown;
        private bool pointerUp;
        private bool renameDown;

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            ProcessDeployment(true);
        }

        private void UpdateDeployment()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            var screen = mouse.position.ReadValue();
            pointer = new Vector2(screen.x, Screen.height - screen.y);
            pointerDown = mouse.leftButton.wasPressedThisFrame;
            pointerUp = mouse.leftButton.wasReleasedThisFrame;
            renameDown = mouse.rightButton.wasPressedThisFrame;
            ProcessDeployment(false);
        }

        private void ProcessDeployment(bool draw)
        {
            if (Editor == null || !Editor.IsInitialized) return;
            if (arenaViewport == null)
            {
                arenaViewport = GetComponentInChildren<ArenaViewportNavigation>(true)?.transform as RectTransform;
                matchCanvas = GetComponentInParent<Canvas>();
            }
            if (arenaViewport == null || matchCanvas == null) return;

            bool down = !draw && pointerDown;
            bool up = !draw && pointerUp;
            bool connected = Connect();
            bool running = connected && matchQuery.GetSingleton<MatchState>().Running;
            if (Editor.gameObject.activeInHierarchy) DrawEditorPrograms(draw, running, down);
            var arena = ScreenRect(arenaViewport);
            var camera = Camera.main;
            if (draw && connected && camera != null && arenaViewport.gameObject.activeInHierarchy)
                DrawCombatHealth(arena, camera, pointer);
            if (!running || !arenaViewport.gameObject.activeInHierarchy)
            {
                draggingRobot = draggingProgram = -1;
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
                    var card = new Rect(arena.x + 8, arena.y + 8 + 30 * i, 126, 26);
                    if (draw) GUI.Box(card, Editor.ProgramName(i));
                    if (down && card.Contains(pointer)) BeginProgram(i, pointer);
                }
            }

            float width = Mathf.Min(110, (arena.width - 16) / RobotNames.Length);
            float left = arena.center.x - width * RobotNames.Length * 0.5f;
            for (int i = 0; i < roster.Length; i++)
            {
                var card = new Rect(left + width * i, arena.yMax - 34, width - 3, 29);
                bool available = deployment.Elixir >= roster[i].Cost && roster[i].Prefab != Entity.Null;
                if (draw)
                {
                    GUI.color = available ? Color.white : new Color(1, 1, 1, 0.58f);
                    GUI.Box(card, $"{RobotNames[i]}  {roster[i].Cost}");
                    GUI.color = Color.white;
                }
                if (down && available && card.Contains(pointer))
                {
                    draggingRobot = i;
                    dragStart = pointer;
                }
            }

            var resource = new Rect(left, arena.yMax - 52, width * RobotNames.Length - 3, 14);
            if (draw)
            {
                DrawBar(resource, deployment.Elixir / settings.MaxElixir, new Color(0.68f, 0.34f, 0.91f));
                GUI.Label(new Rect(resource.x + 4, resource.y - 3, resource.width, 20),
                    $"Эликсир {deployment.Elixir:0.0} / {settings.MaxElixir:0}");
            }

            if (camera == null) return;
            bool moved = Vector2.Distance(pointer, dragStart) >= 5;
            if (draw && moved && (draggingRobot >= 0 || draggingProgram >= 0))
                GUI.Box(new Rect(pointer.x + 12, pointer.y + 10, 126, 28),
                    draggingRobot >= 0 ? RobotNames[draggingRobot] : Editor.ProgramName(draggingProgram));

            if (!up) return;
            if (moved && arena.Contains(pointer))
            {
                var uv = new Vector3((pointer.x - arena.xMin) / arena.width,
                    (arena.yMax - pointer.y) / arena.height, -camera.transform.position.z);
                var position = camera.ViewportToWorldPoint(uv);
                var system = world.GetExistingSystemManaged<DeploymentSystem>();
                if (draggingRobot >= 0)
                    system.Deploy(player, draggingRobot, CellCoordinates.FromPosition(new float2(position.x, position.y)));
                else if (draggingProgram >= 0)
                    DropProgram(system, new float2(position.x, position.y), player);
            }
            draggingRobot = draggingProgram = -1;
        }

        private void DrawEditorPrograms(bool draw, bool running, bool down)
        {
            if (!draw && (down || renameDown))
            {
                for (int i = 0; i < Editor.ProgramCount; i++)
                {
                    var tab = ScreenRect((RectTransform)Editor.UnitButtons[i].transform);
                    if (!tab.Contains(pointer)) continue;
                    if (running && down) BeginProgram(i, pointer);
                    if (renameDown) Editor.BeginRenameProgram(i);
                    break;
                }
            }

            var last = ScreenRect((RectTransform)Editor.UnitButtons[Editor.ProgramCount - 1].transform);
            var add = new Rect(last.xMax - 24, last.yMax + 3, 24, 23);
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
