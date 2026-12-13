using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Presentation.Arena;
using Sprint2.Robots.Shooting;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        public Texture2D[] RobotPortraits;
        private RectTransform arenaViewport;
        private Canvas matchCanvas;
        private ArenaCellsView territory;
        private int draggingProgram = -1;
        private int draggingRobot = -1;
        private float robotDragClockwiseDegrees;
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
            if (Editor == null || !Editor.isActiveAndEnabled) return;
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
            var arena = ScreenRect(arenaViewport);
            var camera = Camera.main;
            if (draw && running && camera != null && arenaViewport.gameObject.activeInHierarchy)
                DrawCombatHealth(arena, camera, pointer);
            if (!running || !arenaViewport.gameObject.activeInHierarchy)
            {
                if (!draw) { EndDrag(); assignedProgram = null; }
                return;
            }

            var match = matchQuery.GetSingletonEntity();
            var settings = world.EntityManager.GetComponentData<RoundRoster>(match);
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            var deployment = world.EntityManager.GetBuffer<PlayerDeployment>(match, true)[player];
            var roster = world.EntityManager.GetBuffer<RobotRosterEntry>(match, true);
            var hand = HandBounds(arena, roster.Length);
            if (!draw)
            {
                CheckAssignment();
                Editor.MapInput(camera, arena, hand, pointer, down, up);
                if (down && !Editor.Busy)
                {
                    draggingProgram = Editor.PressTab(Mouse.current.position.ReadValue());
                    dragStart = pointer;
                }
            }

            if (draw) DrawHandTray(hand, deployment.Elixir / settings.MaxElixir, settings.MaxElixir);
            for (int i = 0; i < roster.Length; i++)
            {
                var card = HandCard(hand, i, roster.Length);
                bool available = deployment.Elixir >= roster[i].Cost && roster[i].Prefab != Entity.Null;
                if (draw)
                {
                    DrawHandCard(card, RobotPortraits[i], roster[i].Cost, available, draggingRobot == i);
                    if (card.Contains(pointer) && roster[i].Prefab != Entity.Null)
                        HoverRobot(world.EntityManager.GetComponentData<RobotAttack>(roster[i].Prefab).Kind, card, arena);
                }
                if (down && available && !Editor.Busy && card.Contains(pointer)
                    && !Editor.Covers(Mouse.current.position.ReadValue()))
                {
                    draggingRobot = i;
                    sounds.SelectCard();
                    robotDragClockwiseDegrees = DeploymentSystem.DefaultClockwiseDegrees(player);
                    dragStart = pointer;
                }
            }

            if (camera == null) return;
            bool moved = carrying || Vector2.Distance(pointer, dragStart) >= 5;
            if (!draw && moved && (draggingRobot >= 0 || draggingProgram >= 0)) Editor.SetDragging(true);
            if (!draw && draggingProgram >= 0 && moved)
                UpdateProgramDrag(arena, hand, camera, player);

            if (draw) DrawProgramFeedback(arena, camera);
            if (moved && draggingRobot >= 0)
            {
                if (draw) DrawDraggedRobot();
                else
                {
                    if (territory == null) territory = FindFirstObjectByType<ArenaCellsView>();
                    if (territory != null) territory.Deploying = player == 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
                    UpdateDragRotation(settings.DeploymentRotationDegreesPerSecond);
                }
            }

            if (!up) return;
            if (draggingProgram >= 0 && moved)
                DropProgram(player);
            else if (draggingRobot >= 0 && moved && arena.Contains(pointer) && !hand.Contains(pointer))
            {
                var uv = new Vector3((pointer.x - arena.xMin) / arena.width,
                    (arena.yMax - pointer.y) / arena.height, -camera.transform.position.z);
                var position = camera.ViewportToWorldPoint(uv);
                var system = world.GetExistingSystemManaged<DeploymentSystem>();
                system.Deploy(player, draggingRobot, CellCoordinates.FromPosition(new float2(position.x, position.y)),
                    robotDragClockwiseDegrees);
            }
            EndDrag();
        }

        private void EndDrag()
        {
            if (territory != null) territory.Deploying = TerritoryOwner.Neutral;
            programTarget = Entity.Null;
            carrying = false;
            Editor.ReleaseTab();
            Editor.SetDragging(false);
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
