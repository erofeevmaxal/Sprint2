using Unity.Entities;
using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private float previousWidth = -1;
        private bool previousRoutes;
        private ((TrainingStage, Observation, bool, bool) flow,
            (bool, bool, bool, bool, bool) actors, (int, bool, bool) editor, float width) previousFoundationCard;

        private void UpdateCard()
        {
            var stage = TrainingSession.Stage;
            var editor = Controls.Editor;
            var review = ShowingResultMotion ? Observation.None : observation;
            var state = ((stage, review, prepared, hazardReviewed),
                (Controls.TrainingHoldingRobot, arena.Pusher != Entity.Null, Controls.LastTrainingAssigned == arena.Shooter,
                    Controls.LastTrainingAssigned == arena.Pusher, Controls.TrainingPriorityAssigned),
                (editor.LessonRevision, editor.Panel.gameObject.activeSelf, editor.Picking), ((RectTransform)transform).rect.width);
            if (state == previousFoundationCard) return;
            previousFoundationCard = state;

            bool won = stage == TrainingStage.Won;
            FinishRoutes.gameObject.SetActive(won);
            int step = Mathf.Min((int)stage + 1, (int)TrainingStage.Won);
            var (title, detail, action) = FoundationCard(stage, review);
            float progress = (review == Observation.Foundation || won ? step : step - 1) / (float)TrainingStage.Won;
            RenderCard(title, detail, LessonProgress(0, step, (int)TrainingStage.Won), progress, action);
        }

        private (string title, string detail, string action) FoundationCard(TrainingStage stage, Observation review)
        {
            if (stage == TrainingStage.Won)
                return ("Первая победа", "Красная база разрушена. В следующем уроке научимся двигаться.", null);
            if (review == Observation.Hazard)
                return ("Стрелок ранен", "На красной краске он теряет здоровье каждую секунду. Отведи его на синюю.", "К программе");
            if (review == Observation.Foundation)
                return stage switch
                {
                    TrainingStage.PlaceRobot => ("Стрелок на месте", "Чтобы Стрелок начал действовать, ему нужна программа.", "К программе"),
                    TrainingStage.CreateRule => ("Программа готова", "С условием «Всегда» Стрелок откроет огонь даже без цели.", "К роботу"),
                    TrainingStage.PaintWall => ("Блок стал синим", "Теперь он будет красить клетки, по которым движется.", "Дальше"),
                    TrainingStage.PushWall => ("Синий след", "На новых синих клетках можно ставить роботов.", "Дальше"),
                    TrainingStage.Rescue => ("Стрелок в безопасности", "На своей краске он больше не теряет здоровье.", "Дальше"),
                    _ => ("Путь к базе открыт", "Стрелок больше не видит врага и снова стреляет вперёд.", "К базе")
                };

            string title = stage switch
            {
                TrainingStage.PlaceRobot => "Разруши красную базу",
                TrainingStage.CreateRule => "Первая программа",
                TrainingStage.AssignRule => "Передай программу",
                TrainingStage.PaintWall => "Покрась блок",
                TrainingStage.PushWall => "Сдвинь блок",
                TrainingStage.Rescue => RescueEditorReady ? "Вернись на синюю краску" : "Робот на чужой краске",
                TrainingStage.DefeatRobot => "Перехвати противника",
                _ => "Разруши красную базу"
            };
            return (title, prepared ? CurrentInstruction(stage) : "Готовим арену", null);
        }

        private void RenderCard(string title, string detail, string progress, float fraction, string action)
        {
            float width = Mathf.Max(180, Mathf.Min(710, ((RectTransform)transform).rect.width - 16));
            bool narrow = width < 410;
            bool routes = FinishRoutes.gameObject.activeSelf;
            bool proceed = action != null;
            if (Heading.text == title && Instruction.text == detail && Progress.text == progress &&
                Mathf.Approximately(previousWidth, width) && Mathf.Approximately(Fill.anchorMax.x, fraction) &&
                previousRoutes == routes && Play.gameObject.activeSelf == proceed && (!proceed || PlayText.text == action))
                return;

            previousWidth = width;
            previousRoutes = routes;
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
            ((RectTransform)Options.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 29);
            ((RectTransform)Play.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 29);
            // Keep the top row for progress and controls, even when a button label is long.
            float available = width - (proceed ? ((RectTransform)Play.transform).rect.width + 104 : 98);
            Progress.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(1, available));
            Progress.resizeTextForBestFit = true;
            Progress.resizeTextMinSize = 10;
            Progress.resizeTextMaxSize = 13;
            Heading.horizontalOverflow = HorizontalWrapMode.Wrap;
            Heading.fontSize = narrow ? 17 : 19;
            float headingHeight = Mathf.Max(24, Heading.preferredHeight);
            Heading.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, headingHeight);
            Heading.rectTransform.anchoredPosition = new Vector2(Heading.rectTransform.anchoredPosition.x, -36 - headingHeight / 2);
            var body = Instruction.rectTransform;
            body.offsetMax = new Vector2(body.offsetMax.x, -39 - headingHeight);
            float footer = routes ? LayoutFinishRoutes(width) : 0;
            body.offsetMin = new Vector2(body.offsetMin.x, 7 + footer);
            float height = string.IsNullOrEmpty(detail) ? headingHeight + 46 :
                Mathf.Max(94, Instruction.preferredHeight + headingHeight + 50);
            Card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + footer);
        }

        private string CurrentInstruction(TrainingStage stage)
        {
            var editor = Controls.Editor;
            return stage switch
            {
                TrainingStage.PlaceRobot when !Controls.TrainingHoldingRobot => "Ты за синих. Перетащи Стрелка на отметку и пока не отпускай мышь.",
                TrainingStage.PlaceRobot => "Удерживай R до поворота вправо и отпусти мышь. Q поворачивает влево.",
                TrainingStage.CreateRule => editor.LessonInstruction,
                TrainingStage.AssignRule => "Перетащи вкладку «1» слева на робота.",
                TrainingStage.PaintWall => "С каждым попаданием синяя шкала блока заполняется.",
                TrainingStage.PushWall when arena.Pusher == Entity.Null && !Controls.TrainingHoldingRobot =>
                    "Перетащи Толкателя на отметку у блока.",
                TrainingStage.PushWall when arena.Pusher == Entity.Null => "Поверни вправо и отпусти Толкателя на отметке.",
                TrainingStage.PushWall when Controls.LastTrainingAssigned != arena.Pusher => "Перетащи «1» на Толкателя. По команде «Стрелять» он толкает блок.",
                TrainingStage.PushWall => "Следи за клетками позади блока.",
                TrainingStage.Rescue when !RescueEditorReady => "Посмотри на здоровье робота.",
                TrainingStage.Rescue when !editor.HasTrainingRescue || editor.LessonFormOpen => editor.LessonInstruction,
                TrainingStage.Rescue when Controls.LastTrainingAssigned != arena.Shooter => "Перетащи вкладку «2» на Стрелка.",
                TrainingStage.Rescue => "Стрелок едет к укрытию.",
                TrainingStage.DefeatRobot when !editor.HasTrainingPriority || editor.LessonFormOpen => editor.LessonInstruction,
                TrainingStage.DefeatRobot when !Controls.TrainingPriorityAssigned => "Робот проверяет строки сверху вниз. Перетащи «1» на него ещё раз.",
                TrainingStage.DefeatRobot => "Стрелок целится в противника, пока видит его.",
                TrainingStage.DestroyBase when TrainingSession.EntryStage == TrainingStage.DestroyBase &&
                    Controls.LastTrainingAssigned != arena.Shooter => "Перетащи вкладку «1» на синего робота, чтобы открыть огонь по базе.",
                TrainingStage.DestroyBase => "Каждое попадание отнимает у базы здоровье.",
                _ => ""
            };
        }
    }
}
