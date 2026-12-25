using Sprint2.Match;
using Sprint2.Robots.Shooting;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private enum Phase { Loading, Deploy, Edit, Assign, Observe, Inspect, Contact, Passed, Retry }
        private Phase lastPhase;
        private int blueScore, redScore, tenthsOfElixir, studentCost;
        private ((CourseTask, Phase, int, bool) flow, (int, int, bool, bool, int) editor,
            (int, int, int, int, int) score, float width) previousExerciseCard;

        private void ReadCourseScore(Entity matchEntity)
        {
            if (TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Task != CourseTask.TerritoryClock) return;
            var manager = world.EntityManager;
            if (manager.HasComponent<RoundResult>(matchEntity))
            {
                var result = manager.GetComponentData<RoundResult>(matchEntity);
                blueScore = result.BlueCells;
                redScore = result.RedCells;
            }
            if (studentCost == 0)
                foreach (var entry in manager.GetBuffer<RobotRosterEntry>(matchEntity, true))
                    if (entry.Prefab != Entity.Null && manager.GetComponentData<RobotAttack>(entry.Prefab).Kind == RobotKind.Common)
                    {
                        studentCost = entry.Cost;
                        break;
                    }
            var teams = manager.GetBuffer<PlayerDeployment>(matchEntity, true);
            if (teams.Length > 0) tenthsOfElixir = Mathf.FloorToInt(teams[0].Elixir * 10);
        }

        private Phase ExercisePhase(CourseTask task, out int readySlot)
        {
            readySlot = -1;
            if (!prepared) return Phase.Loading;
            if (ShowingResultMotion) return Phase.Observe;
            if (arena.ExerciseComplete) return Phase.Passed;
            if (arena.ExerciseFailed) return Phase.Retry;
            if (observation == Observation.Priority) return Phase.Inspect;
            // Show one stable instruction while the robot settles and the contact button becomes available.
            if (arena.WaitingForContact || arena.CourseProgramQualified && arena.StageProgress == 0 &&
                task is (CourseTask.Escort or CourseTask.Retreat or CourseTask.RangeGate or CourseTask.ScoutAll or CourseTask.Reinforcement))
                return Phase.Contact;
            if (arena.Shooter == Entity.Null) return Phase.Deploy;
            var editor = Controls.Editor;
            if (editor.LessonFormOpen) return Phase.Edit;
            if (arena.CourseProgramQualified || arena.PriorityExampleRunning && reviewedExampleAttempt != arena.Attempt)
                return Phase.Observe;
            int selected = editor.SelectedCourseSlot;
            if (editor.MeetsCourseGoal(selected) || reviewedExampleAttempt == 0 && editor.IsCoursePriorityExample(selected))
                readySlot = selected;
            return readySlot >= 0 ? Phase.Assign : Phase.Edit;
        }

        private void UpdateExerciseCard()
        {
            var lesson = TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise);
            CheckCourseObservation();
            var phase = ExercisePhase(lesson.Task, out int readySlot);
            lastPhase = phase;
            RefreshClock();
            var editor = Controls.Editor;
            int step = phase == Phase.Edit ? editor.LessonStep : 0;
            int seconds = Mathf.CeilToInt(arena.SecondsLeft);
            bool watchingDraft = phase == Phase.Edit && arena.Attempt > 0 && !editor.Panel.gameObject.activeSelf &&
                !editor.Picking;
            var state = ((lesson.Task, phase, arena.Attempt, arena.WaitingForContact),
                (readySlot, step, editor.Panel.gameObject.activeSelf, editor.Picking, editor.LessonRevision),
                (seconds, blueScore, redScore, phase == Phase.Deploy ? tenthsOfElixir : 0, studentCost),
                ((RectTransform)transform).rect.width);
            if (state == previousExerciseCard) return;
            previousExerciseCard = state;

            int number = TrainingSession.Exercise + 1;
            int count = TrainingCourse.ExerciseCount(TrainingSession.Chapter);
            string progress = LessonProgress(TrainingSession.Chapter, number, count);
            float fraction = (float)(number - (phase == Phase.Passed ? 0 : 1)) / count;
            string title = phase switch
            {
                Phase.Inspect => "Стрелок проехал мимо поста",
                Phase.Contact when lesson.Task == CourseTask.RangeGate => "Граница датчика",
                Phase.Contact when lesson.Task == CourseTask.Reinforcement => "Защитник на посту А",
                Phase.Contact when lesson.Task == CourseTask.ScoutAll => "Проверка под огнём",
                Phase.Contact => "Датчик включён",
                Phase.Retry => "Время вышло",
                _ => lesson.Title
            };
            string action = phase switch
            {
                Phase.Inspect => "Исправить",
                Phase.Contact when !arena.WaitingForContact => null,
                Phase.Contact when lesson.Task == CourseTask.RangeGate => "Подвести врага",
                Phase.Contact when lesson.Task is CourseTask.ScoutAll or CourseTask.Reinforcement => "Вызвать огонь",
                Phase.Contact => lesson.Task == CourseTask.Escort ? "Позвать союзника" : "Показать врага",
                Phase.Passed => PracticeIsNext ? "Пробная партия" : "Дальше",
                Phase.Retry => "Ещё попытка",
                _ => null
            };
            string detail = phase switch
            {
                Phase.Loading => "Готовим арену",
                Phase.Deploy when lesson.Task == CourseTask.TerritoryClock && tenthsOfElixir < 10 * studentCost =>
                    $"Эликсир пополняется сам. Для Стрелка нужно {studentCost}, сейчас {tenthsOfElixir / 10f:0.0}.",
                Phase.Deploy => $"{lesson.Goal}\nПеретащи карточку «{RobotLessonRoles.Name(lesson.Robot)}» на отметку.",
                Phase.Edit when watchingDraft => "Открой вкладку слева, чтобы изменить приказ.",
                Phase.Edit => editor.LessonInstruction,
                Phase.Assign => $"Перетащи вкладку «{readySlot + 1}» на робота.",
                Phase.Contact when lesson.Task == CourseTask.RangeGate => "Враг пока за пределами трёх клеток. Стрелок ждёт.",
                Phase.Contact when lesson.Task == CourseTask.Reinforcement => "У защитника осталось одно очко здоровья. Резерв ждёт сигнала.",
                Phase.Contact when lesson.Task == CourseTask.ScoutAll => "Стрелок видит врага, но ждёт первого попадания.",
                Phase.Contact => "Пока рядом никого, Стрелок остаётся на месте.",
                Phase.Inspect => "«Всегда» стоит выше остановки. Стрелок выбирает первое подходящее правило.",
                Phase.Observe => Watching(lesson.Task),
                Phase.Passed => lesson.Result,
                _ => "Попробуй ещё раз. Программа сохранится."
            };
            if (lesson.Task == CourseTask.TerritoryClock && (arena.TimedAttempt || phase is (Phase.Passed or Phase.Retry)))
            {
                string score = PracticeDebrief.Tally(blueScore, redScore);
                if (phase is not (Phase.Passed or Phase.Retry)) score += $"    {seconds} с";
                detail = detail.Length > 0 ? $"{detail}\n{score}" : score;
            }
            RenderCard(title, detail, progress, fraction, action);
        }

        // Leave the field clear when the lesson title already says what to watch.
        private static string Watching(CourseTask task) => task switch
        {
            CourseTask.Patrol => "У метки Б Стрелок задержится на две секунды.",
            CourseTask.Guard => "Следи за Стрелком у поста А.",
            CourseTask.Escort => "Между роботами должны остаться две клетки.",
            CourseTask.Ram => "При ударе соперник ненадолго теряет управление.",
            CourseTask.TankShield => "Следи за пулей у края щита.",
            CourseTask.HeavySplash => "Смотри на полоску здоровья союзника.",
            CourseTask.SprayFan => "Сразу после рывка Таран стреляет веером.",
            CourseTask.ScoutHome => "Метка занята. Стрелок ищет место рядом.",
            CourseTask.ScoutEnemy => "Выстрел произойдёт, когда заполнится шкала краски.",
            CourseTask.Reinforcement => "Когда пост освободится, сигнал вызовет замену.",
            CourseTask.Send => "Следи за вторым роботом. Сигнал укажет ему цель.",
            CourseTask.RangeGate => "Стрелок откроет огонь с расстояния в три клетки.",
            CourseTask.ReserveShot => "Между очередями Стрелок ждёт, пока хватит краски.",
            CourseTask.FiringPosition => "На синей краске Стрелок сменит движение на стрельбу.",
            _ => ""
        };
    }
}
