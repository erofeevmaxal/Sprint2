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
            MarkTrainingChoice(button, step.Block(Current)?.Kind is BlockKind.Signal or BlockKind.SendSignal);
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
                workshopPlan = WorkshopPlans.For(CourseTaskNow, Current);
                if (workshopPlan == null) return;
                if (CourseTaskNow is (CourseTask.Escort or CourseTask.Retreat or CourseTask.RangeGate or CourseTask.PatrolDefense) &&
                    Current.Lines.Count >= 2 && Current.Lines[0].Test.Kind == BlockKind.Always && Current.Lines[1].Test.Sight)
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
                draftProblem = CourseRules.ExtraInstruction(workshopPlan, Current) ?? Current.Error(book);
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
                Target when block?.RobotFilter == true => "Кто",
                Target when (RuleTarget)step.Value == RuleTarget.Path => "Направление",
                Marker when block?.Kind == BlockKind.AtPoint => "Метка",
                Marker when block?.Kind == BlockKind.SendSignal => "Данные",
                Marker when block?.FreeNearby == true => "Вокруг",
                Target or Marker when block?.Kind == BlockKind.Move && !Foundation => "Куда",
                Target or Marker => TargetField(block?.Kind),
                Route => "Путь",
                MoveTo or NearbySpace or FaceRight => "Направление",
                Straight => "Способ",
                SignalOn or SignalOff when block.Kind == BlockKind.Signal => "Состояние",
                Absolute or SignalOn or Recharge or Interruptible => "Режим",
                FullPaint => "Краска",
                HealthBelow => "Здоровье",
                Fraction => "Доля",
                Foreign => "Зона",
                Amount when block?.RobotFilter == true => "Где",
                Amount when block?.Kind == BlockKind.Wait => "Секунды",
                Amount when step.Column < 0 => "Радиус",
                Amount or AtMost => "Дистанция",
                _ => null
            };
        }

        private string ExpectedOption()
        {
            var block = step.Block(Current);
            return step.Part switch
            {
                Kind => Label((BlockKind)step.Value),
                Amount when block?.Kind == BlockKind.Wait => step.Value.ToString(),
                Amount when block?.RobotFilter == true => "Где угодно",
                Amount when block?.Sight == true && step.Value == 0 => "Без ограничения",
                Amount => $"{step.Value} кл.",
                Marker when step.Value == 2 => "Позиция Укрытие",
                Marker when InCourse && CourseTaskNow == CourseTask.Waypoint => "+ Позиция на карте",
                Marker => "Позиция А",
                Target when step.Column >= 0 && Current.Lines[step.Row].Test.Sight &&
                    Current.Lines[step.Row].Test.Target == (RuleTarget)step.Value => "Увиденный",
                Target => (RuleTarget)step.Value switch
                {
                    RuleTarget.Path => "По пути",
                    RuleTarget.Forward => "Вперёд",
                    RuleTarget.Direction => DirectionLabel,
                    RuleTarget.Condition => ConditionName(Current.Lines[step.Row].Predicate),
                    RuleTarget.Signal => "Цель из сигнала",
                    RuleTarget.Ally when block.Kind == BlockKind.Health => "Союзник",
                    RuleTarget.Ally when block.RobotFilter => "Свой",
                    RuleTarget.Ally => step.Column < 0 ? "Свой робот" : "Ближайший союзник",
                    RuleTarget.Enemy => step.Column < 0 ? "Чужой робот" : "Ближайший враг",
                    _ => null
                },
                Route => "+ Нарисовать путь",
                MoveTo => "К позиции или объекту",
                NearbySpace => "Свободное место рядом",
                Straight => "Напролом",
                Absolute => TurnModes[0],
                SignalOff => SignalStates[1],
                SignalOn => block.Kind == BlockKind.Signal ? SignalStates[0] : ModeNames[0],
                FullPaint => PaintStates[(int)PaintTest.Full],
                HealthBelow => "Меньше",
                Fraction => HealthLevels[step.Value - 1],
                Foreign => "Чужая",
                AtMost => "Не более чем",
                Recharge => ShootModes[0],
                Interruptible => "Пока условие",
                _ => null
            };
        }

        // A form may still be open after its field has satisfied this step.
        // Keep it and its result visible until the player closes it.
        private bool OtherForm => Form.gameObject.activeSelf &&
            (workshopComplete || step.Part is Row or Priority || parameterBlock != step.Block(Current));

        private string DrawingInstruction()
        {
            if (CourseTaskNow is not (CourseTask.Patrol or CourseTask.PatrolDefense))
                return "Нажми Esc, чтобы вернуться к настройкам движения.";
            if (draftPath.Vertices.Count == 0) return "Нажми на А, чтобы начать путь.";
            if (!CourseRules.StartsAtA(draftPath, book))
                return "Удали точки кнопкой «Шаг назад» и начни с А.";
            if (!CourseRules.DrawnRoute(draftPath, book)) return "Нажми на Б, чтобы закончить маршрут.";
            return "Нажми «Готово» над полем.";
        }

        private string ClosingInstruction()
        {
            if (parameterBlock == null) return "Нажми «Готово».";
            if (Foundation && parameterBlock.Kind == BlockKind.Shoot && TrainingSession.Stage == TrainingStage.CreateRule)
                return "Стрелок выстрелит туда, куда смотрит. Нажми «Готово».";
            if (Foundation && parameterBlock.Kind == BlockKind.Move && HasTrainingRescue)
                return "Нажми «Готово», чтобы подтвердить цель.";
            if (InCourse && workshopIndex > 0 && parameterBlock == workshopPlan[workshopIndex - 1].Block(Current))
            {
                switch (parameterBlock.Kind)
                {
                    case BlockKind.Signal when parameterBlock.SignalOff:
                        return "Пока сигнал горит, вызов не повторится. Нажми «Готово».";
                    case BlockKind.Turn: return "Поворот задан относительно карты. Нажми «Готово».";
                    case BlockKind.Damaged: return "«Свой» — любой робот твоей команды. Нажми «Готово».";
                    case BlockKind.Health: return "Целитель ищет союзника со здоровьем ниже 2/3. Нажми «Готово».";
                    case BlockKind.Shoot when CourseTaskNow == CourseTask.ReserveShot:
                        return "Стрелок дождётся перезарядки. Нажми «Готово».";
                    case BlockKind.Move when parameterBlock.PathMove:
                        return "Нажми «Готово» в настройках движения.";
                }
            }
            return "Нажми «Готово».";
        }

        public string LessonInstruction
        {
            get
            {
                ReadWorkshop();
                if (workshopPlan == null) return "";
                if (draftPath != null) return DrawingInstruction();
                if (Picking && pickObject) return "Нажми Esc и выбери «+ Позиция на карте».";
                if (Picking && CourseTaskNow == CourseTask.Waypoint) return "Нажми на отмеченную клетку.";
                if (Picking) return "Нажми Esc и вернись к настройкам команды.";
                if (!expanded) return $"Открой вкладку «{selected + 1}» слева.";
                if (OtherForm) return ClosingInstruction();
                if (workshopComplete) return draftProblem ?? "Перетащи вкладку программы на робота.";
                if (InCourse && CourseTaskNow == CourseTask.Guard && !priorityReview && CoursePriorityLab.IsOriginal(Current, book))
                    return "Перетащи готовую программу на Стрелка.";
                if (step.Column == WorkshopStep.SecondTest && !Current.Lines[step.Row].Paired && !MenuOpen)
                    return $"Наведи курсор на «{Label(Current.Lines[step.Row].Test.Kind)}» и нажми появившийся «+».";
                var block = step.Block(Current);
                if (step.Part is not (Row or Kind or Priority) && parameterBlock != block && block != null)
                    return $"Открой «{Label(block.Kind)}» в строке {step.Row + 1}.";
                if (step.Part == Kind && block != null && block.Kind != BlockKind.Empty && !MenuOpen)
                    return $"Открой «{Label(block.Kind)}» в строке {step.Row + 1}, чтобы заменить блок.";
                return step.Instruction;
            }
        }

        private void FocusConditionPair(int row, RuleLine line, RuleButton plus)
        {
            if (!ShowWorkshopFocus || step.Row != row) return;
            if (line.Paired && step.Column < 0)
                MarkWorkshopButton(tiles[step.Block(Current)]);
            else if (step.Column == WorkshopStep.SecondTest && plus != null)
            {
                // In the match the second "+" appears only on hover. Draw attention to its trigger first.
                MarkTrainingChoice(tiles[line.Test], keepIcon: true);
                MarkWorkshopButton(plus);
            }
        }

        private int PriorityRow() => Current.Lines.FindIndex(line => line.Test.Kind == (BlockKind)step.Value);

        private bool FocusRowButton(int row, int column, WorkshopPart part)
        {
            if (!ShowWorkshopFocus) return false;
            if (part == Priority) return step.Part == Priority && row == PriorityRow();
            if (part == Row) return step.Part == Row;
            if (column < 0 && Current.Lines[row].Paired) return false;
            return step.Part is not (Row or Priority) && step.Row == row && step.Column == column;
        }
    }
}
