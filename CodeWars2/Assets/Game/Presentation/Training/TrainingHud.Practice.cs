using Sprint2.Match;
using Sprint2.Robots.Shooting;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private readonly PracticeCoach practiceCoach = new();
        private PracticeRound practiceRound;
        private RoundResult practiceResult;
        private Entity highlightedRobot;
        private RobotKind highlightedKind;
        private int hintRevision = -1;
        private string assignmentTip;
        private float highlightUntil;
        private bool PracticeEditorOpen => TrainingSession.Practice && Controls != null &&
            Controls.Editor != null && Controls.Editor.PracticePlanning;
        private int openingRobotCost = -1;
        private (PracticeCue, int seconds, int blue, int red, int shortage, float width, string feedback)? lastPracticeCard;
        private (int slot, int revision, bool started, float width, string feedback)? lastPlan;
        private (int winner, bool blueBase, bool redBase, int alive, int deployed, int start, int peak)? lastPracticeOutcome;

        private void UpdatePractice(Entity entity)
        {
            var manager = world.EntityManager;
            practiceRound = manager.GetComponentData<PracticeRound>(entity);
            practiceResult = manager.GetComponentData<RoundResult>(entity);
            var clock = manager.GetComponentData<RoundClock>(entity);
            if (!prepared)
            {
                prepared = true;
                arenaCamera = Camera.main;
            }
            RefreshClock();
            if (practiceResult.Counted && practiceResult.Winner > 0) RememberSuccess();
            TrackPracticeRobot(manager, practiceRound.BlueAwaitingProgram);
            int shortage = !practiceRound.Started && practiceRound.BlueAlive == 0 ? OpeningShortage(entity) : 0;
            DisplayPractice(practiceRound, practiceResult, clock, shortage, PracticeInputFeedback);
        }

        private void TrackPracticeRobot(EntityManager manager, Entity robot)
        {
            if (highlightedRobot != robot)
            {
                highlightedRobot = robot;
                assignmentTip = null;
                hintRevision = -1;
                if (robot == Entity.Null || !manager.HasComponent<RobotAttack>(robot)) return;
                highlightedKind = manager.GetComponentData<RobotAttack>(robot).Kind;
                Controls.Editor.RevealPracticeTactic(highlightedKind);
                highlightUntil = Time.unscaledTime + 7f;
            }
            if (robot != Entity.Null && hintRevision != Controls.Editor.LessonRevision)
            {
                hintRevision = Controls.Editor.LessonRevision;
                assignmentTip = Controls.Editor.PracticeAssignmentHint(highlightedKind);
            }
        }

        private bool ShowAssignment(PracticeCue cue) => assignmentTip != null &&
            (!practiceRound.Started || cue == PracticeCue.Idle || Time.unscaledTime < highlightUntil);

        internal static void SyncPracticeClock()
        {
            if (current != null && TrainingSession.Practice) current.RefreshClock();
        }

        private int OpeningShortage(Entity matchEntity)
        {
            var manager = world.EntityManager;
            if (openingRobotCost < 0)
            {
                foreach (var card in manager.GetBuffer<RobotRosterEntry>(matchEntity, true))
                    if (card.Prefab != Entity.Null && (openingRobotCost < 0 || card.Cost < openingRobotCost))
                        openingRobotCost = card.Cost;
            }
            var wallet = manager.GetBuffer<PlayerDeployment>(matchEntity, true)[0];
            return Mathf.Max(0, openingRobotCost - Mathf.FloorToInt(wallet.Elixir));
        }

        private void DisplayPractice(PracticeRound round, RoundResult score, RoundClock clock, int shortage, string feedback)
        {
            float width = ((RectTransform)transform).rect.width;
            if (!score.Counted && PracticeEditorOpen)
            {
                var editor = Controls.Editor;
                var plan = (editor.SelectedCourseSlot, editor.LessonRevision, round.Started, width, feedback);
                if (lastPlan.HasValue && lastPlan.Value == plan) return;
                lastPlan = plan;
                lastPracticeCard = null;
                RenderCard("Планирование", feedback ?? editor.PracticePlanHint,
                    round.Started ? "Бой на паузе" : "Подготовка · пауза", 0, "На поле");
                return;
            }
            lastPlan = null;
            var cue = practiceCoach.Read(round, score, clock);
            bool duringPlay = round.Started && !score.Counted;
            int seconds = duringPlay ? Mathf.CeilToInt(Mathf.Max(0, clock.Remaining)) : 0;
            var state = (cue, seconds, score.BlueCells, score.RedCells, shortage, width,
                score.Counted ? null : feedback ?? (ShowAssignment(cue) ? assignmentTip : null));
            var outcome = (score.Winner, score.BlueBaseDestroyed, score.RedBaseDestroyed,
                round.BlueAlive, round.BlueDeployed, round.BlueStartCells, round.BluePeakCells);
            if (lastPracticeCard.HasValue && lastPracticeCard.Value == state &&
                (!score.Counted || lastPracticeOutcome == outcome)) return;
            if (score.Counted) lastPracticeOutcome = outcome;
            lastPracticeCard = state;

            string tally = $"Синие {score.BlueCells} · красные {score.RedCells}";
            if (score.Counted)
            {
                string detail = PracticeDebrief.Review(round, score) + "\n" + tally;
                RenderCard(PracticeDebrief.Title(score), detail, "Итог партии", 1,
                    score.Winner > 0 ? "В главное меню" : "Ещё попытка");
                return;
            }

            var caption = PracticeCoach.Caption(cue);
            if (cue == PracticeCue.Place && shortage > 0)
                caption = ("Выбери первый ход", $"До первой карточки не хватает {shortage} ед. эликсира. Пока запас растёт, можно открыть программу слева.");
            if (ShowAssignment(cue))
                caption = ("Передай роботу программу", assignmentTip);
            string instruction = string.IsNullOrEmpty(feedback) ? caption.detail : feedback;
            if (duringPlay)
            {
                float fraction = clock.Duration > 0 ? Mathf.Clamp01((clock.Duration - seconds) / clock.Duration) : 0;
                RenderCard(caption.title, instruction + "\n" + tally,
                    $"Матч · {seconds / 60}:{seconds % 60:00}", fraction, null);
            }
            else
            {
                float fraction = cue == PracticeCue.Ready ? 1 : cue == PracticeCue.Assign ? 0.5f : 0;
                RenderCard(caption.title, instruction, "Подготовка", fraction,
                    cue == PracticeCue.Ready ? "Начать партию" : null);
            }
        }

        private void ContinuePractice()
        {
            if (PracticeEditorOpen && !practiceResult.Counted)
            {
                Controls.Editor.ClosePracticePlan();
                RefreshClock();
                return;
            }
            if (world == null || !world.IsCreated || match.IsEmptyIgnoreFilter) return;
            var entity = match.GetSingletonEntity();
            var result = world.EntityManager.GetComponentData<RoundResult>(entity);
            if (result.Counted)
            {
                if (result.Winner > 0) TrainingSession.NextExercise();
                else TrainingSession.Retry(Controls.Editor.CopyPracticeDraft());
            }
            else if (world.EntityManager.GetComponentData<PracticeRound>(entity).ReadyToStart)
                world.GetExistingSystemManaged<PracticeRoundSystem>().StartMatch(entity);
        }
    }
}
