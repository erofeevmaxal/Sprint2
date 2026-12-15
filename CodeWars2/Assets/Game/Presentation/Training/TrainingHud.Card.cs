using Unity.Entities;
using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private float previousWidth = -1;
        private bool previousAnswers;
        private ((TrainingStage, Observation, bool, int, bool) flow,
            (bool, bool, bool, bool, bool, int) actors, (int, bool, bool) editor,
            float width, string trace) previousFoundationCard;

        private void UpdateCard()
        {
            var stage = TrainingSession.Stage;
            bool won = stage == TrainingStage.Won;
            bool held = observation != Observation.None;
            bool choosing = HasFoundationQuestion && foundationAnswer < 0;
            string trace = !choosing && prepared &&
                stage is (TrainingStage.PaintWall or TrainingStage.PushWall or TrainingStage.DestroyBase) &&
                (held || stage != TrainingStage.PushWall || arena.Pusher != Entity.Null) ? LiveRuleCaption() : "";
            var editor = Controls.Editor;
            var state = ((stage, observation, prepared, foundationAnswer, hazardReviewed),
                (Controls.TrainingHoldingRobot, arena.Pusher != Entity.Null, Controls.LastTrainingAssigned == arena.Shooter,
                    Controls.LastTrainingAssigned == arena.Pusher, Controls.TrainingPriorityAssigned, arena.PaintedCells),
                (editor.LessonRevision, editor.Panel.gameObject.activeSelf, editor.Picking),
                ((RectTransform)transform).rect.width, trace);
            if (state == previousFoundationCard) return;
            previousFoundationCard = state;
            var question = FoundationQuestion;
            DisplayAnswers(choosing, question.left, question.right);
            string title = stage switch
            {
                TrainingStage.PlaceRobot => "Цель — уничтожить красную базу",
                TrainingStage.CreateRule => held ? "Прочитай своё правило" : "Первая программа",
                TrainingStage.AssignRule => "Передай программу",
                TrainingStage.PaintWall => held ? "Стена заряжена" : "Попади в стену",
                TrainingStage.PushWall => held ? "Стена красит землю" : "Сдвинь стену",
                TrainingStage.Rescue => RescueEditorReady ? "Верни робота в укрытие" : "Робот на чужой краске",
                TrainingStage.DefeatRobot => held ? "Враг уничтожен" : "Перехвати противника",
                TrainingStage.DestroyBase => "Разруши красную базу",
                _ => "Красная база разрушена!"
            };
            string detail = !prepared ? "Готовим арену…" : held ? stillFrame : CurrentInstruction(stage);
            if (HasFoundationQuestion && foundationAnswer >= 0)
                detail = PredictionResult(foundationAnswer, question.correct, question.outcome);
            if (!string.IsNullOrEmpty(trace)) detail += "\n" + trace;

            int step = Mathf.Min((int)stage + 1, 8);
            string progress = $"Основы · {step}/8";
            string action = held && !choosing ? "Дальше" : null;
            if (held && !choosing && stage == TrainingStage.PlaceRobot) action = "Собрать правило";
            if (held && !choosing && stage == TrainingStage.CreateRule) action = "Передать";
            if (won) action = "Дальше";
            RenderCard(title, detail, progress, won ? 1 : (float)(step - 1) / 8, action);
        }

        private void RenderCard(string title, string detail, string progress, float fraction, string action)
        {
            float width = Mathf.Max(180, Mathf.Min(710, ((RectTransform)transform).rect.width - 16));
            bool narrow = width < 410;
            bool answers = Answers.gameObject.activeSelf;
            bool proceed = action != null;
            if (Heading.text == title && Instruction.text == detail && Progress.text == progress &&
                Mathf.Approximately(previousWidth, width) && Mathf.Approximately(Fill.anchorMax.x, fraction) &&
                previousAnswers == answers && Play.gameObject.activeSelf == proceed && (!proceed || PlayText.text == action))
                return;

            previousWidth = width;
            previousAnswers = answers;
            Heading.text = title;
            Instruction.text = detail;
            Progress.text = progress;
            Fill.anchorMax = new Vector2(fraction, 1);
            Play.gameObject.SetActive(proceed);
            if (proceed)
            {
                PlayText.text = action;
                var rect = (RectTransform)Play.transform;
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    Mathf.Clamp(PlayText.preferredWidth + 18, 100, 145));
            }
            Card.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            Heading.fontSize = narrow ? 17 : 19;
            float headingHeight = Mathf.Max(24, Heading.preferredHeight);
            Heading.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, headingHeight);
            Heading.rectTransform.anchoredPosition = new Vector2(Heading.rectTransform.anchoredPosition.x, -26 - headingHeight / 2);
            var body = Instruction.rectTransform;
            body.offsetMax = new Vector2(body.offsetMax.x, -28 - headingHeight);
            body.offsetMin = new Vector2(body.offsetMin.x, answers ? 50 : 7);
            Card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                Mathf.Max(89, Instruction.preferredHeight + headingHeight + 38 + (answers ? 43 : 0)));
        }

        private string CurrentInstruction(TrainingStage stage)
        {
            var editor = Controls.Editor;
            return stage switch
            {
                TrainingStage.PlaceRobot when !Controls.TrainingHoldingRobot => "Перетащи светлую карточку на отметку «Обычный».",
                TrainingStage.PlaceRobot => "Поверни робота вправо клавишей R и отпусти на отметке. Q поворачивает обратно.",
                TrainingStage.CreateRule => editor.LessonInstruction,
                TrainingStage.AssignRule => "Перетащи вкладку «1» слева на робота.",
                TrainingStage.PaintWall => "Каждое попадание заряжает стену. Следи за синей шкалой.",
                TrainingStage.PushWall when arena.Pusher == Entity.Null && !Controls.TrainingHoldingRobot =>
                    "Перетащи карточку Толкателя к стене.",
                TrainingStage.PushWall when arena.Pusher == Entity.Null => "Поверни вправо и отпусти Толкателя на отметке.",
                TrainingStage.PushWall when Controls.LastTrainingAssigned != arena.Pusher => "Передай Толкателю программу «1». Для него «Стрелять» означает толчок.",
                TrainingStage.PushWall => "Следи за клетками позади стены.",
                TrainingStage.Rescue when !RescueEditorReady => "Посмотри на здоровье робота.",
                TrainingStage.Rescue when !editor.HasTrainingRescue || editor.LessonFormOpen => editor.LessonInstruction,
                TrainingStage.Rescue when Controls.LastTrainingAssigned != arena.Shooter => "Передай обычному роботу вкладку «2».",
                TrainingStage.Rescue => "Проследи до синей клетки.",
                TrainingStage.DefeatRobot when !editor.HasTrainingPriority || editor.LessonFormOpen => editor.LessonInstruction,
                TrainingStage.DefeatRobot when !Controls.TrainingPriorityAssigned => "Программа изменилась. Передай вкладку «1» ещё раз.",
                TrainingStage.DefeatRobot => "Следи за красным роботом.",
                TrainingStage.DestroyBase when TrainingSession.EntryStage == TrainingStage.DestroyBase &&
                    Controls.LastTrainingAssigned != arena.Shooter => "Перетащи вкладку «1» на синего робота, чтобы открыть огонь по базе.",
                TrainingStage.DestroyBase => "Следи за базой. При промахе задай выстрелу «Метку База».",
                _ => "Уничтожение базы сразу завершает матч."
            };
        }
    }
}
