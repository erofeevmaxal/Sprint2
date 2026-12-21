using Sprint2.Robots.Shooting;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private RobotKind? hoveredRobotKind;
        private RobotKind? previousRobotKind;
        private Rect robotTooltipAnchor;
        private Rect robotTooltipArena;
        private float robotHoverStarted;
        private bool robotHintShown;
        private GUIStyle robotTooltipTitle;
        private GUIStyle robotTooltipText;

        private void HoverRobot(RobotKind kind, Rect anchor, Rect arena)
        {
            hoveredRobotKind = kind;
            robotTooltipAnchor = anchor;
            robotTooltipArena = arena;
        }

        private void DrawRobotTooltip()
        {
            if (draggingRobot >= 0 || draggingProgram >= 0) hoveredRobotKind = null;
            if (hoveredRobotKind != previousRobotKind)
            {
                previousRobotKind = hoveredRobotKind;
                robotHintShown = false;
                robotHoverStarted = Time.unscaledTime;
            }
            if (!hoveredRobotKind.HasValue || Time.unscaledTime - robotHoverStarted < 0.35f) return;

            if (!robotHintShown)
            {
                sounds.PlayHint();
                robotHintShown = true;
            }

            if (robotTooltipTitle == null)
            {
                robotTooltipTitle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true,
                    richText = false,
                    padding = new RectOffset()
                };
                robotTooltipTitle.normal.textColor = new Color(0.82f, 0.96f, 0.62f);
                robotTooltipText = new GUIStyle(robotTooltipTitle) { fontSize = 13, fontStyle = FontStyle.Normal };
                robotTooltipText.normal.textColor = new Color(0.91f, 0.94f, 0.98f);
            }

            var (title, description) = Training.TrainingSession.Active
                ? TutorialSummary(hoveredRobotKind.Value) : RobotSummary(hoveredRobotKind.Value);
            if (!Training.TrainingSession.Guided)
            {
                int slot = Editor.CardProgram((int)hoveredRobotKind.Value);
                description += slot < 0 ? "\nПеретащи сюда программу для запуска при выпуске."
                    : $"\nПри выпуске — {slot + 1}. {Editor.ProgramName(slot)}\nПКМ по карточке — снять программу.";
            }
            float width = Mathf.Min(264, robotTooltipArena.width - 16);
            float contentWidth = width - 24;
            float titleHeight = robotTooltipTitle.CalcHeight(new GUIContent(title), contentWidth);
            float textHeight = robotTooltipText.CalcHeight(new GUIContent(description), contentWidth);
            float height = titleHeight + textHeight + 25;
            var bounds = RobotTooltipBounds(robotTooltipArena, robotTooltipAnchor, width, height);

            Plate(bounds, new Color(0.39f, 0.49f, 0.65f), 8);
            Plate(new Rect(bounds.x + 1, bounds.y + 1, bounds.width - 2, bounds.height - 2),
                new Color(0.07f, 0.10f, 0.16f), 7);
            GUI.Label(new Rect(bounds.x + 12, bounds.y + 10, contentWidth, titleHeight), title, robotTooltipTitle);
            GUI.Label(new Rect(bounds.x + 12, bounds.y + 15 + titleHeight, contentWidth, textHeight),
                description, robotTooltipText);
        }

        private static Rect RobotTooltipBounds(Rect arena, Rect anchor, float width, float height)
        {
            float x = Mathf.Clamp(anchor.center.x - width * 0.5f, arena.xMin + 8, arena.xMax - width - 8);
            float y = anchor.yMin - height - 8;
            if (y < arena.yMin + 8) y = anchor.yMax + 8;
            y = Mathf.Clamp(y, arena.yMin + 8, arena.yMax - height - 8);
            return new Rect(x, y, width, height);
        }

        private static (string title, string description) TutorialSummary(RobotKind kind) => kind switch
        {
            RobotKind.Common => ("Обычный · универсал", "Частые одиночные атаки.\nПодвижный и недорогой."),
            RobotKind.Tank => ("Танк · защита", "Защищён спереди, красит под собой.\nМедленно движется и поворачивается."),
            RobotKind.Big => ("Тяжёлый · мощь", "Мощный снаряд красит область.\nМедленный, с паузами между атаками."),
            RobotKind.Spray => ("Распылитель · покрытие", "Атакует веером снарядов.\nПодвижный, но с малым запасом здоровья."),
            RobotKind.Push => ("Толкатель · толчок", "Сдвигает блок на две длины корпуса.\nПоворачивает вертушку на 90°."),
            _ => ("Робот", "")
        };

        private static (string title, string description) RobotSummary(RobotKind kind) => kind switch
        {
            RobotRoles.Shooter => ("Стрелок", "Стреляет сериями по три пули\nс небольшим разбросом. Запас — 6 серий."),
            RobotRoles.Turtle => ("Черепаха", "Тяжёлая и медленная. Неуязвима для чужой краски.\nЗалп включает отражающий щит и красит круг."),
            RobotRoles.Healer => ("Целитель", "Сердца лечат союзников и наносят урон врагам.\nСтреляет прямо, по одной пуле."),
            RobotRoles.Ram => ("Таран", "Рывок на три корпуса, затем залп из пяти пуль.\nЛучше всего бьёт в упор."),
            RobotKind.Push => ("Толкатель", "Толкает блоки, поворачивает вертушки.\nПри толчке оглушает врага."),
            _ => ("Робот", "")
        };
    }
}
