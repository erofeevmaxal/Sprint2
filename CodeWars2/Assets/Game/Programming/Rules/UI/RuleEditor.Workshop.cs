using Sprint2.Training;
using UnityEngine;
using static Sprint2.Training.WorkshopPart;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private WorkshopStep[] workshopPlan;
        private int workshopIndex;
        private string draftProblem;
        private RectTransform workshopTile, workshopField;

        private void MarkWorkshopButton(RuleButton button)
        {
            MarkTrainingChoice(button);
            workshopTile = button.Rect;
        }

        private bool workshopDirty = true, priorityReview;
        private WorkshopStep step => workshopPlan[workshopIndex];
        private bool workshopComplete => workshopPlan == null || workshopIndex == workshopPlan.Length;

        public int LessonRevision { get; private set; }
        public bool LessonIsIndependent => InCourse && CourseTaskNow == CourseTask.PatrolDefense;
        public bool LessonFormOpen => MenuOpen;
        public int LessonStep { get { ReadWorkshop(); return workshopPlan == null ? 0 : Mathf.Min(workshopIndex + 1, workshopPlan.Length); } }
        public int LessonStepCount { get { ReadWorkshop(); return workshopPlan?.Length ?? 0; } }

        public void SetPriorityReview(bool value)
        {
            priorityReview = value;
            workshopDirty = true;
            if (InCourse && courseEditorOpened) Refresh();
        }

        public void ReopenCourseDraft(int slot)
        {
            if (!InCourse || book == null || slot < 0 || slot >= ProgramCount) return;
            courseEditorOpened = true;
            Select(slot);
        }

        private void ReadWorkshop()
        {
            if (!workshopDirty) return;
            workshopDirty = false;
            workshopIndex = 0;
            workshopPlan = null;
            draftProblem = null;
            if (!training || practice || book == null || selected >= ProgramCount) return;
            if (InCourse)
            {
                workshopPlan = WorkshopPlans.For(CourseTaskNow);
                if (CourseTaskNow == CourseTask.Patrol && Current.Lines.Count > 0 && Current.Lines[0].Actions.Count > 1 &&
                    Current.Lines[0].Actions[0].Kind == BlockKind.Move && !Current.Lines[0].Actions[0].PathMove &&
                    Current.Lines[0].Actions[1].Kind == BlockKind.Move)
                    workshopPlan = WorkshopPlans.PatrolViaTwoMoves;
                if (CourseTaskNow is (CourseTask.Escort or CourseTask.Retreat or CourseTask.RangeGate) && Current.Lines.Count >= 2 &&
                    Current.Lines[0].Test.Kind == BlockKind.Always && Current.Lines[1].Test.Sight)
                    workshopPlan = WorkshopPlans.RaiseSensor;
                if (MeetsCourseGoal(selected))
                {
                    workshopIndex = workshopPlan.Length;
                    return;
                }
                if (CourseTaskNow == CourseTask.Guard && !CoursePriorityLab.IsOriginal(Current, book))
                    workshopPlan = WorkshopPlans.RebuildGuard;
            }
            else
            {
                workshopPlan = TrainingSession.Stage switch
                {
                    TrainingStage.CreateRule => WorkshopPlans.FirstShot,
                    TrainingStage.Rescue => WorkshopPlans.Rescue,
                    TrainingStage.DefeatRobot => WorkshopPlans.EnemyRule(Current.Lines.Count > 1 &&
                        Current.Lines[0].Test.Kind != BlockKind.Always),
                    _ => null
                };
                if (workshopPlan == null) return;
            }
            while (workshopIndex < workshopPlan.Length && step.Reached(Current, book, shelter))
                workshopIndex++;
            if (workshopComplete && InCourse)
                draftProblem = Current.Error(book) ?? (CourseTaskNow switch
                {
                    CourseTask.RangeGate when Current.Lines[0].Actions.Count > 1 =>
                        "В верхней строке оставь только выстрел по врагу.",
                    CourseTask.RangeGate => "В запасной строке оставь только «Ждать».",
                    CourseTask.ReserveShot => "Оставь одно действие — выстрел по ближайшему врагу.",
                    CourseTask.FiringPosition => "Оставь два действия по порядку — выстрел по врагу и движение к А.",
                    _ => "Проверь порядок строк, команды и параметры."
                });
        }

        private bool ShowWorkshopFocus
        {
            get
            {
                if (!training || practice || book == null || LessonIsIndependent) return false;
                if (InCourse && CourseTaskNow == CourseTask.Guard && !priorityReview &&
                    CoursePriorityLab.IsOriginal(Current, book)) return false;
                ReadWorkshop();
                return !workshopComplete;
            }
        }

        private string ExpectedField()
        {
            if (workshopComplete) return null;
            var block = step.Block(Current);
            return step.Part switch
            {
                Kind => step.Column < 0 ? "Условие" : "Действие",
                Target when block?.Sight == true => "Кого",
                Marker when block?.PathMove == true => "От",
                Marker when block?.Kind == BlockKind.AtPoint => "Метка",
                Target or Marker => block?.Kind == BlockKind.Move ? "Направление" : "Куда",
                End => "До",
                Area => "Область",
                Amount => block?.Kind == BlockKind.Wait ? "Секунды" : step.Column < 0 ? "Радиус" : "Дистанция",
                _ => null
            };
        }

        private string ExpectedOption()
        {
            return step.Part switch
            {
                Kind => Label((BlockKind)step.Value),
                Amount => step.Block(Current)?.Kind == BlockKind.Wait ? step.Value.ToString() : $"{step.Value} кл.",
                Area => (ExploreArea)step.Value switch
                    { ExploreArea.Own => "Своя территория", ExploreArea.Enemy => "Чужая территория", _ => "Вся карта" },
                End => "Позиция Б",
                Marker when step.Value == 2 => "Позиция Укрытие",
                Marker when InCourse && CourseTaskNow == CourseTask.Waypoint => "+ Позиция на карте",
                Marker => step.Value == 1 ? "Позиция Б" : "Позиция А",
                Target => (RuleTarget)step.Value switch
                {
                    RuleTarget.Path => "По пути", RuleTarget.Forward => "Вперёд", RuleTarget.Condition => "Увиденный",
                    RuleTarget.Ally => step.Column < 0 ? "Свой робот" : "Ближайший союзник",
                    RuleTarget.Enemy => step.Column < 0 ? "Чужой робот" : "Ближайший враг", _ => null
                },
                _ => null
            };
        }

        // A form may still be open after its field has satisfied this step.
        // Keep it and its result visible until the player closes it.
        private bool OtherForm => Form.gameObject.activeSelf &&
            (workshopComplete || step.Part is Row or Priority or Challenge || parameterBlock != step.Block(Current));

        public string LessonInstruction
        {
            get
            {
                ReadWorkshop();
                if (workshopPlan == null) return "";
                if (Picking) return "Щёлкни по отмеченной клетке поля.";
                if (!expanded) return $"Открой программу «{selected + 1}» на левом краю.";
                if (OtherForm) return workshopComplete ? "Прочитай правило целиком. Нажми «Готово»." : "Нажми «Готово», чтобы продолжить сборку.";
                if (workshopComplete) return draftProblem ?? "Программа готова к назначению.";
                if (InCourse && CourseTaskNow == CourseTask.Guard && !priorityReview && CoursePriorityLab.IsOriginal(Current, book))
                    return "Сначала испытай готовый маршрут.";
                if (step.Part == Challenge) return step.Instruction;
                var block = step.Block(Current);
                if (step.Part is not (Row or Kind or Priority) && parameterBlock != block && block != null)
                    return $"Открой «{Label(block.Kind)}» в строке {step.Row + 1}.";
                if (step.Part == Kind && block != null && block.Kind != BlockKind.Empty && !MenuOpen)
                    return $"Открой «{Label(block.Kind)}» в строке {step.Row + 1}, чтобы заменить блок.";
                return step.Instruction;
            }
        }

        private int PriorityRow() => Current.Lines.FindIndex(line => line.Test.Kind == (BlockKind)step.Value);

        private bool FocusRowButton(int row, int column, WorkshopPart part)
        {
            if (!ShowWorkshopFocus) return false;
            if (part == Priority) return step.Part == Priority && row == PriorityRow();
            if (part == Row) return step.Part == Row;
            return step.Part is not (Row or Priority) && step.Row == row && step.Column == column;
        }
    }
}
