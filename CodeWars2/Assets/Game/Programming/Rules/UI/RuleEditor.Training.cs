using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Training;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        // Latch at Start: scene teardown can change the session before the UI loses focus.
        private bool training, practice, wasTrainingReady;
        private TrainingStage? editorStage;
        private Waypoint shelter, baseMarker;

        private bool Foundation => training && !practice && !TrainingSession.Advanced;

        private int TrainingSlot => TrainingSession.Stage == TrainingStage.Rescue ? 1 : 0;

        private static bool ObservingHazard => TrainingSession.Stage == TrainingStage.Rescue && !TrainingHud.RescueEditorReady;

        private static bool TrainingCanEdit => !ObservingHazard && TrainingSession.Stage is
            (TrainingStage.CreateRule or TrainingStage.Rescue or TrainingStage.DefeatRobot or TrainingStage.DestroyBase);

        public bool HasTrainingShot => training && book != null && ProgramCount > 0 &&
            HasAction(book.Programs[0], 0, BlockKind.Always, BlockKind.Shoot, RuleTarget.Forward);

        public bool HasTrainingPriority => training && book != null && ProgramCount > 0 &&
            HasAction(book.Programs[0], 0, BlockKind.Enemy, BlockKind.Shoot, RuleTarget.Condition) &&
            (HasAction(book.Programs[0], 1, BlockKind.Always, BlockKind.Shoot, RuleTarget.Forward) ||
             (baseMarker != null && HasAction(book.Programs[0], 1, BlockKind.Always, BlockKind.Shoot,
                RuleTarget.Point, baseMarker.Id)));

        public bool HasTrainingRescue => training && shelter != null && ProgramCount > 1 &&
            HasAction(book.Programs[1], 0, BlockKind.Always, BlockKind.Move, RuleTarget.Point, shelter.Id);

        private static bool HasAction(RuleProgram program, int row, BlockKind condition,
            BlockKind kind, RuleTarget target, int point = 0)
        {
            if (row >= program.Lines.Count) return false;
            var line = program.Lines[row];
            if (line.Test.Kind != condition || line.Actions.Count != 1) return false;
            var action = line.Actions[0];
            return action.Kind == kind && action.Target == target &&
                (target != RuleTarget.Point || action.Point == point) && (kind != BlockKind.Move || action.Amount == 0);
        }

        // Follow the lesson card height after the HUD finishes its layout in Update.
        private void LateUpdate()
        {
            if (!training) return;
            float top = Mathf.Max(106, TrainingHud.CardBottom + 6);
            var rail = (RectTransform)Rail.parent;
            float railY = -top - (!Foundation || TrainingCanEdit ? 66 : 0);
            if (practice)
            {
                float available = Mathf.Max(Tile, Root.rect.height + railY - 96);
                float height = Mathf.Min(Rail.rect.height, available);
                if (!Mathf.Approximately(rail.rect.height, height))
                    rail.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            }
            if (Mathf.Approximately(Panel.anchoredPosition.y, -top) &&
                Mathf.Approximately(rail.anchoredPosition.y, railY)) return;
            Panel.anchoredPosition = new Vector2(Panel.anchoredPosition.x, -top);
            Toggle.Rect.anchoredPosition = new Vector2(Toggle.Rect.anchoredPosition.x, -top);
            rail.anchoredPosition = new Vector2(rail.anchoredPosition.x, railY);
        }

        private void UpdateTraining()
        {
            var stage = TrainingSession.Stage;
            bool openRescue = stage == TrainingStage.Rescue && shelter == null && !ObservingHazard;
            bool refreshStage = stage != editorStage || openRescue;
            if (refreshStage)
            {
                editorStage = stage;
                wasTrainingReady = false;
                if (openRescue)
                {
                    shelter = book.Place((Vector2)CellCoordinates.Center(TrainingArena.SafeCell));
                    shelter.Name = "Укрытие";
                    book.Add().Name = "Возврат";
                    RebuildPins();
                }

                selected = Mathf.Min(TrainingSlot, ProgramCount - 1);
                expanded = TrainingCanEdit && stage != TrainingStage.DestroyBase;
                Rows.anchoredPosition = Vector2.zero;
                Refresh();
            }

            bool ready = stage switch
            {
                TrainingStage.CreateRule => HasTrainingShot,
                TrainingStage.Rescue => HasTrainingRescue,
                TrainingStage.DefeatRobot => HasTrainingPriority,
                _ => false
            };
            if (stage != TrainingStage.CreateRule && ready && !wasTrainingReady && !MenuOpen) Show(false);
            wasTrainingReady = ready && !MenuOpen;
        }

        private Waypoint TrainingTargetPoint => TrainingSession.Stage switch
        {
            TrainingStage.Rescue => shelter,
            TrainingStage.DestroyBase => baseMarker,
            _ => null
        };

        private static bool TrainingTargetAllowed(RuleTarget value) => TrainingSession.Stage switch
        {
            TrainingStage.DefeatRobot => value == RuleTarget.Condition,
            TrainingStage.CreateRule or TrainingStage.DestroyBase => value == RuleTarget.Forward,
            _ => false
        };

        internal void SetTrainingBase(Vector2 at)
        {
            if (training && baseMarker == null && book != null)
            {
                baseMarker = book.Place(at);
                baseMarker.Name = "База";
                RebuildPins();
            }
        }

        private static void MarkTrainingChoice(RuleButton button, bool keepIcon = false)
        {
            button.image.color = new Color32(39, 89, 81, 255);
            if (!keepIcon) button.Icon.color = new Color32(194, 248, 117, 255);
            button.Caption.color = Color.white;
        }

        private bool TrainingChoice(BlockKind kind, bool condition)
        {
            if (!training) return kind != BlockKind.Explore;
            if (kind == BlockKind.Explore) return false;
            if (InCourse) return CourseChoice(kind);
            if (!Foundation) return true;
            var stage = TrainingSession.Stage;
            if (condition) return kind == (stage == TrainingStage.DefeatRobot ? BlockKind.Enemy : BlockKind.Always);
            return kind == (stage == TrainingStage.Rescue ? BlockKind.Move : BlockKind.Shoot);
        }

        private bool TrainingEditable(RuleLine line)
        {
            if (!Foundation) return true;
            if (TrainingSession.Stage == TrainingStage.DefeatRobot) return line.Test.Kind != BlockKind.Always;
            return Current.Lines.IndexOf(line) == (TrainingSession.Stage == TrainingStage.DestroyBase ? 1 : 0);
        }
    }
}
