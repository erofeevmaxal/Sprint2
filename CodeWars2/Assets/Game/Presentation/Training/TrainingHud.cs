using Sprint2.Match;
using Sprint2.Presentation.Results;
using Sprint2.Presentation.Simulation;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud : MonoBehaviour
    {
        public RectTransform Card;
        public Text Heading, Instruction, Progress;
        public RectTransform Fill;
        public Button Options, Continue, Exit, Play;
        public GameObject Navigation;
        public RectTransform Target;
        public Text TargetName;
        public MatchControlsView Controls;
        public ArenaViewportNavigation Viewport;

        private static TrainingHud current;
        private EntityQuery match;
        private World world;
        private TrainingArena arena;
        private bool prepared;
        private TrainingStage? displayedStage;
        private bool navigating;
        private Camera arenaCamera;

        public static bool MenuOpen => current != null && current.isActiveAndEnabled && current.navigating;
        public static bool RescueEditorReady => current != null && current.hazardReviewed;
        public static bool InputHeld => current != null && current.isActiveAndEnabled &&
            (current.navigating || current.HoldingObservation);
        public static float CardBottom => current != null && current.isActiveAndEnabled
            ? current.Card.rect.height - current.Card.anchoredPosition.y : 0;

        private void Awake()
        {
            if (!TrainingSession.Active)
            {
                gameObject.SetActive(false);
                return;
            }
            current = this;
            var shell = Controls.transform;
            var score = shell.GetComponentInChildren<TerritoryScoreView>(true);
            if (score != null) score.gameObject.SetActive(false);
            var results = shell.GetComponentInChildren<RoundResultsView>(true);
            if (results != null) results.gameObject.SetActive(false);

            BindCourseNavigation();
            Navigation.SetActive(false);
            Target.gameObject.SetActive(false);
            Play.gameObject.SetActive(false);
            if (TrainingSession.Practice)
            {
                DisplayAnswers(false);
                RenderCard("Пробная партия", "Готовим поле…", "Подготовка", 0, null);
            }
            else if (TrainingSession.Advanced) UpdateExerciseCard();
            else UpdateCard();
        }

        // The match uses immediate-mode pointer input in addition to the canvas.
        public static bool Covers(Vector2 screen) => current != null && current.isActiveAndEnabled &&
            (current.navigating || RectTransformUtility.RectangleContainsScreenPoint(current.Card, screen));

        private void SetNavigation(bool open)
        {
            navigating = open;
            RefreshClock();
            Navigation.SetActive(open);
            if (open) OpenCourseList();
            else Options.Select();
        }

        private void Update()
        {
            if (navigating) return;
            if (!Connect() || match.IsEmptyIgnoreFilter) return;
            var entity = match.GetSingletonEntity();
            if (TrainingSession.Practice)
            {
                UpdatePractice(entity);
                return;
            }
            arena = world.EntityManager.GetComponentData<TrainingArena>(entity);
            if (!arena.Ready) return;
            if (!prepared)
            {
                prepared = true;
                arenaCamera = Camera.main;
                FrameArena();
            }
            if (TrainingSession.Advanced)
            {
                ReadCourseScore(entity);
                if (arena.ExerciseComplete && !NeedsRoleDecision(TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Task)) RememberSuccess();
                UpdateExerciseCard();
                return;
            }

            UpdateFoundation(world.EntityManager.GetComponentData<MatchState>(entity));
            UpdateCard();
        }

        private bool CanAdvance(TrainingStage stage, MatchState state)
        {
            var editor = Controls.Editor;
            return stage switch
            {
                TrainingStage.PlaceRobot => arena.Shooter != Entity.Null && Controls.TrainingRotated,
                TrainingStage.CreateRule => editor.HasTrainingShot && !editor.LessonFormOpen,
                TrainingStage.AssignRule => arena.Shooter != Entity.Null && Controls.LastTrainingAssigned == arena.Shooter,
                TrainingStage.PaintWall => arena.WallCharged,
                TrainingStage.PushWall => arena.WallPainted,
                TrainingStage.Rescue => arena.HazardHit && arena.Recovered,
                TrainingStage.DefeatRobot => arena.EnemyDestroyed && Controls.TrainingPriorityAssigned,
                TrainingStage.DestroyBase => state.RedBaseDestroyed,
                _ => false
            };
        }

        private bool Connect()
        {
            var active = World.DefaultGameObjectInjectionWorld;
            if (active == null || !active.IsCreated) return false;
            if (world == active) return true;
            Disconnect();
            world = active;
            match = TrainingSession.Practice
                ? world.EntityManager.CreateEntityQuery(typeof(MatchState), typeof(PracticeRound))
                : world.EntityManager.CreateEntityQuery(typeof(MatchState), typeof(TrainingArena));
            return true;
        }

        private void Disconnect()
        {
            if (world != null && world.IsCreated) match.Dispose();
            world = null;
        }

        private void OnDestroy()
        {
            ReleaseClock();
            if (current == this) current = null;
            Disconnect();
        }
    }
}
