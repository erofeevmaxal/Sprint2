using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        public Texture2D[] RobotPortraits;
        public Texture2D[] TutorialPortraits;
        private Texture2D[] Portraits => RobotPortraits;
        private RectTransform arenaViewport;
        private Canvas matchCanvas;
        private int draggingProgram = -1;
        private int draggingRobot = -1;
        private float robotDragClockwiseDegrees;
        private Vector2 dragStart;
        private Vector2 pointer;
        private float displayedElixir;
        private bool pointerDown;
        private bool pointerUp;

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            hoveredRobotKind = null;
            if (matchMenu) { DrawMatchMenu(); return; }
            ProcessDeployment(true);
            DrawRobotTooltip();
            if (arenaViewport != null && arenaViewport.gameObject.activeInHierarchy && !TrainingSession.Active)
            {
                var arena = ScreenRect(arenaViewport);
                if (coding.Active) DrawCodingTime(arena);
                else if (objectiveAge < ObjectiveDuration)
                    DrawHeadline(arena, ObjectiveTitle, objectiveAge, ObjectiveDuration, 800, 218, 76);

                DrawMenuButton(arena);
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && (draggingRobot >= 0 || draggingProgram >= 0)) EndDrag();
        }

        private void UpdateDeployment()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            var screen = mouse.position.ReadValue();
            pointer = new Vector2(screen.x, Screen.height - screen.y);
            pointerDown = mouse.leftButton.wasPressedThisFrame;
            pointerUp = mouse.leftButton.wasReleasedThisFrame;
            // The input system can consume the release between two rendered frames.
            if (!mouse.leftButton.isPressed && !pointerUp && (draggingProgram >= 0 || draggingRobot >= 0))
            {
                if (draggingRobot >= 0 && Application.isFocused) pointerUp = true;
                else EndDrag();
            }
            ProcessDeployment(false);
        }

        private void ProcessDeployment(bool draw)
        {
            if (Editor == null || !Editor.isActiveAndEnabled) return;
            if (TrainingSession.Active && (TrainingHud.MenuOpen || !draw && TrainingHud.InputHeld))
            {
                if (!draw && (draggingProgram >= 0 || draggingRobot >= 0)) EndDrag();
                return;
            }
            if (arenaViewport == null)
            {
                arenaViewport = GetComponentInChildren<ArenaViewportNavigation>(true)?.transform as RectTransform;
                matchCanvas = GetComponentInParent<Canvas>();
            }
            if (arenaViewport == null || matchCanvas == null) return;

            bool overLesson = TrainingSession.Active && TrainingHud.Covers(new Vector2(pointer.x, Screen.height - pointer.y));
            bool down = !draw && pointerDown && !overLesson;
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
            bool training = TrainingSession.Guided;
            if (training)
            {
                if (!world.EntityManager.HasComponent<TrainingArena>(match)) return;
                lessonArena = world.EntityManager.GetComponentData<TrainingArena>(match);
                if (!lessonArena.Ready) return;
                if (!draw && TrainingSession.Advanced && world.EntityManager.Exists(lessonArena.Shooter))
                    Editor.OpenCourseDraft();
                if (!draw && !TrainingSession.Advanced && TrainingSession.Stage == TrainingStage.DestroyBase && world.EntityManager.Exists(lessonArena.Base))
                    Editor.SetTrainingBase(world.EntityManager.GetComponentData<Unity.Transforms.LocalTransform>(lessonArena.Base).Position.xy);
            }
            var settings = world.EntityManager.GetComponentData<RoundRoster>(match);
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            var players = world.EntityManager.GetBuffer<PlayerDeployment>(match, true);
            var deployment = players[player];
            bool sandbox = SoloSession.ControlsBothTeams;
            float otherElixir = sandbox ? players[1 - player].Elixir : 0;
            var roster = world.EntityManager.GetBuffer<RobotRosterEntry>(match, true);
            var hand = HandBounds(arena, roster.Length);
            var tray = SignalTray(hand);
            var controls = training && !ShowLessonSignals ? hand : Rect.MinMaxRect(tray.xMin, hand.yMin, hand.xMax, hand.yMax);
            if (!draw)
            {
                displayedElixir = coding.Active && displayedElixir < deployment.Elixir
                    ? Mathf.MoveTowards(displayedElixir, deployment.Elixir, settings.MaxElixir * Time.unscaledDeltaTime)
                    : deployment.Elixir;
            }
            // In a guided exercise only the two programs should change a channel.
            if (!training || draw && ShowLessonSignals) SignalPanel(tray, player, draw, down && !training);
            if (!draw)
            {
                CheckAssignment();
                Editor.MapInput(camera, arena, controls, pointer, down, up && !overLesson);
                if (down && !Editor.Busy)
                {
                    draggingProgram = Editor.PressTab(Mouse.current.position.ReadValue());
                    dragStart = pointer;
                }
            }

            float usableElixir = Mathf.Max(deployment.Elixir, otherElixir);
            if (warningCard >= 0 && (usableElixir >= warningCost || Time.unscaledTime - warningStart >= WarningDuration))
                warningCard = -1;

            if (draw) DrawHandTray(hand, displayedElixir / settings.MaxElixir, settings.MaxElixir,
                sandbox ? otherElixir / settings.MaxElixir : -1);
            if (!draw) targetCard = -1;
            for (int i = 0; i < roster.Length; i++)
            {
                var card = HandCard(hand, i, roster.Length);
                int program = training ? -1 : Editor.CardProgram(i);
                if (!draw && !training && !overLesson && card.Contains(pointer) && roster[i].Prefab != Entity.Null &&
                    !Editor.Covers(Mouse.current.position.ReadValue()))
                {
                    if (draggingProgram >= 0) targetCard = i;
                    else if (program >= 0 && draggingRobot < 0 && !Editor.Busy && Mouse.current.rightButton.wasPressedThisFrame)
                        Editor.SetCardProgram(i, -1);
                }

                bool allowed = roster[i].Prefab != Entity.Null && (!training ||
                    TrainingCardAllowed(world.EntityManager.GetComponentData<RobotAttack>(roster[i].Prefab).Kind));
                bool available = allowed && usableElixir >= roster[i].Cost;
                if (draw)
                {
                    DrawHandCard(card, Portrait(i), roster[i].Cost, available, program,
                        targetCard == i || draggingRobot == i || training && available && draggingRobot < 0 && !TrainingHud.InputHeld);
                    if (warningCard == i) DrawWarningFrame(card);
                    if (training && available && camera != null && TrainingSession.Stage == TrainingStage.PlaceRobot &&
                        !TrainingSession.Advanced && lessonArena.Shooter == Entity.Null)
                    {
                        var marker = camera.WorldToViewportPoint((Vector2)CellCoordinates.Center(TrainingArena.ShooterCell));
                        DrawTrainingDragGuide(card, new Vector2(arena.xMin + arena.width * marker.x,
                            arena.yMax - arena.height * marker.y), arena);
                    }
                    if (card.Contains(pointer) && !overLesson && roster[i].Prefab != Entity.Null && (!training || available))
                        HoverRobot(world.EntityManager.GetComponentData<RobotAttack>(roster[i].Prefab).Kind, card, arena);
                }
                if (down && allowed && !Editor.Busy && card.Contains(pointer)
                    && !Editor.Covers(Mouse.current.position.ReadValue()))
                {
                    if (!available)
                    {
                        StartElixirWarning(i, roster[i].Cost);
                        if (TrainingSession.Practice)
                            TrainingHud.ReportPracticeInput($"Нужно {roster[i].Cost} эликсира. Сейчас {Mathf.FloorToInt(deployment.Elixir)}.");
                        continue;
                    }

                    warningCard = -1;
                    draggingRobot = i;
                    sounds.SelectCard();
                    trainingTurnTravel = 0;
                    robotDragClockwiseDegrees = training && !TrainingSession.Advanced && TrainingSession.Stage == TrainingStage.PlaceRobot
                        ? -135 : TurnLesson ? 180 : DeploymentSystem.DefaultClockwiseDegrees(player);
                    dragStart = pointer;
                }
            }

            if (camera == null) return;
            bool moved = carrying || Vector2.Distance(pointer, dragStart) >= 5;
            if (!draw && moved && (draggingRobot >= 0 || draggingProgram >= 0)) Editor.SetDragging(true);
            if (!draw && draggingProgram >= 0 && moved)
                UpdateProgramDrag(arena, controls, camera, player);

            if (draw)
            {
                DrawProgramFeedback(arena, camera, hand, roster.Length);
                DrawRobotFeedback(arena, camera, player, controls);
                if (training && !TrainingSession.Advanced && TrainingSession.Stage == TrainingStage.AssignRule &&
                    lessonArena.Shooter != Entity.Null && Editor.Rail.childCount > 0)
                    DrawTrainingDragGuide(ScreenRect((RectTransform)Editor.Rail.GetChild(0)),
                        RobotCenter(lessonArena.Shooter, arena, camera), arena);
            }
            if (moved && draggingRobot >= 0)
            {
                if (!draw) UpdateDragRotation(settings.DeploymentRotationDegreesPerSecond);
                if (!overLesson && arena.Contains(pointer) && !controls.Contains(pointer) &&
                    !Editor.Covers(new Vector2(pointer.x, Screen.height - pointer.y)))
                {
                    if (draw || up)
                        PlaceDraggedRobot(arena, camera, player, roster[draggingRobot], players[0].Elixir, players[1].Elixir, draw);
                    if (up) { EndDrag(); return; }
                }
                else if (draw) DrawDraggedRobot(arena, camera, roster[draggingRobot].Prefab, robotDragClockwiseDegrees, pointer);
            }

            if (!up) return;
            if (overLesson)
            {
                if (TrainingSession.Practice && (draggingRobot >= 0 || draggingProgram >= 0))
                    TrainingHud.ReportPracticeInput(draggingProgram >= 0 ? "Перетащи номер программы на своего робота." :
                        "Отпусти карточку робота над свободной синей клеткой.");
                if (training && draggingRobot >= 0) Editor.Notify("Перетащи карточку на отметку на поле.");
                if (training && draggingProgram >= 0) Editor.Notify("Перетащи вкладку прямо на робота на поле.");
                EndDrag();
                return;
            }
            if (draggingProgram >= 0 && moved)
                DropProgram(player);
            else if (TrainingSession.Practice && draggingRobot >= 0)
                TrainingHud.ReportPracticeInput("Удерживай карточку и перетащи её на свободную синюю клетку.");
            else if (training && draggingRobot >= 0)
                Editor.Notify("Удерживай карточку и перетащи её на отметку на поле.");
            EndDrag();
        }

        private static string PlacementFeedback(PlacementCellStatus status) => status switch
        {
            PlacementCellStatus.Outside => "Робот должен целиком помещаться на поле.",
            PlacementCellStatus.Blocked => "Здесь препятствие. Выбери свободное место.",
            PlacementCellStatus.WrongOwner => "Вся зона под роботом должна быть своего цвета.",
            PlacementCellStatus.Occupied => "Другой робот слишком близко. Оставь между ними место.",
            _ => null
        };

        private void EndDrag()
        {
            targetCard = -1;
            programTarget = Entity.Null;
            carrying = false;
            Editor.ReleaseTab();
            Editor.SetDragging(false);
            draggingRobot = draggingProgram = -1;
        }

        private void UpdateDragRotation(float degreesPerSecond)
        {
            var keyboard = Keyboard.current;
            if (!Mouse.current.leftButton.isPressed || keyboard == null || TurnLesson) return;
            int direction = TurnDirection(keyboard.rKey.isPressed, keyboard.qKey.isPressed, keyboard.ctrlKey.isPressed);
            if (direction == 0) return;
            float delta = degreesPerSecond * Time.unscaledDeltaTime;
            trainingTurnTravel += Mathf.Abs(delta);
            robotDragClockwiseDegrees = Mathf.Repeat(robotDragClockwiseDegrees + direction * delta, 360f);
        }

        private static int TurnDirection(bool r, bool q, bool ctrl)
        {
            int clockwise = r && !ctrl ? 1 : 0;
            int counterclockwise = q || (r && ctrl) ? 1 : 0;
            return clockwise - counterclockwise;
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
