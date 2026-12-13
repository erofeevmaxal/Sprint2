using Sprint2.Match;
using Sprint2.Robots.Shooting;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private enum Phase { Loading, Deploy, Edit, Predict, Assign, Observe, Inspect, Contact, Role, Passed, Retry }
        private Phase lastPhase;
        private int blueScore, redScore, tenthsOfElixir, studentCost;
        private ((CourseTask, Phase, Observation, int) flow, (int, int, bool, int) answers,
            (int, int, bool, bool, int) editor, (int, int, int, int, int) score,
            float width, string trace) previousExerciseCard;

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
        private Phase ExercisePhase(out int readySlot)
        {
            readySlot = -1;
            if (!prepared) return Phase.Loading;
            if (arena.ExerciseComplete)
                return NeedsRoleDecision(TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Task)
                    ? Phase.Role : Phase.Passed;
            if (arena.ExerciseFailed) return Phase.Retry;
            if (observation != Observation.None) return Phase.Inspect;
            if (arena.WaitingForContact) return Phase.Contact;
            if (arena.Shooter == Entity.Null) return Phase.Deploy;
            var editor = Controls.Editor;
            bool running = arena.CourseProgramQualified || (arena.PriorityExampleRunning &&
                reviewedExampleAttempt != arena.Attempt);
            if (editor.LessonFormOpen) return Phase.Edit;
            int selected = editor.SelectedCourseSlot;
            predictingOriginal = reviewedExampleAttempt == 0 && editor.IsCoursePriorityExample(selected);
            if (predictingOriginal || editor.MeetsCourseGoal(selected)) readySlot = selected;
            if (readySlot >= 0 && (predictingOriginal ? originalChoice : choice) < 0) return Phase.Predict;
            if (running) return Phase.Observe;
            return readySlot >= 0 ? Phase.Assign : Phase.Edit;
        }

        private void UpdateExerciseCard()
        {
            var lesson = TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise);
            CheckCourseObservation(lesson.Task);
            var phase = ExercisePhase(out int readySlot);
            lastPhase = phase;
            RefreshClock();
            var editor = Controls.Editor;
            int step = phase == Phase.Edit ? editor.LessonStep : 0;
            int seconds = Mathf.CeilToInt(arena.SecondsLeft);
            bool watchingDraft = phase == Phase.Edit && arena.Attempt > 0 && !editor.Panel.gameObject.activeSelf &&
                !editor.Picking;
            string trace = watchingDraft || phase is Phase.Inspect or Phase.Contact or Phase.Observe ? LiveRuleCaption() : "";
            if (lesson.Task == CourseTask.ReserveShot && phase is (Phase.Observe or Phase.Inspect) &&
                world != null && world.IsCreated && world.EntityManager.HasComponent<RobotAttack>(arena.Shooter))
            {
                var weapon = world.EntityManager.GetComponentData<RobotAttack>(arena.Shooter);
                trace = $"Стамина {Mathf.FloorToInt(weapon.Stamina)} · выстрел стоит {Mathf.CeilToInt(weapon.Cost)}";
                float cooldown = Mathf.Max(0, (float)(weapon.ReadyAt - world.Time.ElapsedTime));
                if (cooldown > 0) trace += $" · перезарядка {cooldown:0.0} с";
            }
            var state = ((lesson.Task, phase, observation, arena.Attempt), (choice, originalChoice, predictingOriginal, roleChoice),
                (readySlot, step, editor.Panel.gameObject.activeSelf, editor.Picking, editor.LessonRevision),
                (seconds, blueScore, redScore, phase == Phase.Deploy ? tenthsOfElixir : 0, studentCost),
                ((RectTransform)transform).rect.width, trace);
            if (state == previousExerciseCard) return;
            previousExerciseCard = state;
            var prediction = CoursePredictions.For(lesson.Task, phase == Phase.Inspect
                ? observation == Observation.Priority : predictingOriginal);
            int number = TrainingSession.Exercise + 1;
            int count = TrainingCourse.ExerciseCount(TrainingSession.Chapter);
            string chapter = lesson.Task is CourseTask.RangeGate or CourseTask.ReserveShot or CourseTask.FiringPosition
                ? "Тактика" : $"Глава {TrainingSession.Chapter + 1}";
            string progress = $"{chapter} · Урок {number}/{count}";
            float fraction = (float)(number - (phase == Phase.Passed ? 0 : 1)) / count;
            if (phase is (Phase.Role or Phase.Passed) && RobotLessonRoles.Debrief(lesson.Task) is { } decision)
            {
                ShowRoleDecision(lesson, decision, progress, fraction);
                return;
            }
            DisplayAnswers(phase == Phase.Predict, prediction.First, prediction.Second);
            string title = phase switch
            {
                Phase.Predict => "Как сработает программа?",
                Phase.Inspect => observation == Observation.Priority ? "Танк проехал пост" : "Рассмотри результат",
                Phase.Contact when lesson.Task == CourseTask.RangeGate => "Граница датчика",
                Phase.Contact when lesson.Task == CourseTask.TankShield => "Лобовой щит сработал",
                Phase.Contact => "Проверь вторую ситуацию",
                Phase.Passed => "Получилось!",
                Phase.Retry => "Время вышло",
                _ => lesson.Title
            };
            if (phase == Phase.Edit && !editor.LessonIsIndependent && editor.LessonStepCount > 0)
                progress = $"Урок {TrainingSession.Chapter + 1}.{number} · Шаг {step}/{editor.LessonStepCount}";
            string action = phase switch
            {
                Phase.Inspect => observation == Observation.Priority ? "Исправить" : "Дальше",
                Phase.Contact when lesson.Task == CourseTask.RangeGate => "Подвести врага",
                Phase.Contact when lesson.Task == CourseTask.TankShield => "Выстрел сбоку",
                Phase.Contact => lesson.Task == CourseTask.Escort ? "Позвать союзника" : "Показать врага",
                Phase.Passed => PracticeIsNext ? "Пробная партия" : "Дальше",
                Phase.Retry => "Ещё попытка",
                _ => null
            };
            string detail = phase switch
            {
                Phase.Loading => "Готовим арену…",
                Phase.Deploy when lesson.Task == CourseTask.TerritoryClock && tenthsOfElixir < 10 * studentCost =>
                    $"Эликсир пополняется сам. Для обычного робота нужно {studentCost}, сейчас {tenthsOfElixir / 10f:0.0}.",
                Phase.Deploy => lesson.Goal + "\n" + $"Перетащи робота «{RobotLessonRoles.Name(lesson.Robot)}» на отметку.",
                Phase.Edit when editor.Picking => "Нажми на поле, чтобы поставить метку.",
                Phase.Edit when watchingDraft => "Открой вкладку слева, чтобы изменить приказ.",
                Phase.Edit => editor.LessonInstruction,
                Phase.Predict => prediction.Question,
                Phase.Assign => $"Перетащи вкладку «{readySlot + 1}» на робота.",
                Phase.Contact when lesson.Task == CourseTask.RangeGate => "До врага восемь клеток. Датчик настроен на три. Подведи того же врага ближе.",
                Phase.Contact when lesson.Task == CourseTask.TankShield => "Танк проложил синюю полосу и отбил лобовой выстрел. Испытай тот же щит при попадании сбоку.",
                Phase.Contact => "Пока рядом никого. Робот ждёт.",
                Phase.Inspect when observation == Observation.Priority && originalChoice >= 0 =>
                    PredictionResult(originalChoice, prediction.Correct, prediction.Outcome),
                Phase.Inspect => stillFrame,
                Phase.Observe => Watching(lesson.Task),
                Phase.Passed when choice >= 0 => PredictionResult(choice, prediction.Correct,
                    choice == prediction.Correct ? lesson.Result : prediction.Outcome),
                Phase.Passed => lesson.Result,
                _ => "Исправь программу в новой попытке. Твой черновик сохранится."
            };
            if (trace.Length > 0 && observation != Observation.Priority) detail += "\n" + trace;
            if (lesson.Task == CourseTask.TerritoryClock && (arena.TimedAttempt || phase is (Phase.Passed or Phase.Retry)))
                detail += $"   Синие {blueScore} · красные {redScore}" +
                    (phase is (Phase.Passed or Phase.Retry) ? "" : $" · {seconds} с");
            RenderCard(title, detail, progress, fraction, action);
        }

        private static string Watching(CourseTask task) => task switch
        {
            CourseTask.Waypoint => "Следи за ходом до метки.",
            CourseTask.Patrol => "Следи за метками А и Б.",
            CourseTask.Guard => "Посмотри, как Танк пройдёт пост.",
            CourseTask.Escort => "Следи за дистанцией до напарника.",
            CourseTask.Retreat => "Следи за дистанцией до врага.",
            CourseTask.Ram => "Замедлено: проследи, куда отлетит красный робот.",
            CourseTask.TankShield => "Следи за щитом и следом Танка.",
            CourseTask.HeavySplash or CourseTask.SprayFan => "Замедлено: проследи, какие клетки изменят цвет.",
            CourseTask.TerritoryClock => "Наблюдай за счётом.",
            CourseTask.ScoutAll => "Проследи за обеими сторонами поля.",
            CourseTask.RangeGate => "Следи за врагом и за строкой, которую выполняет робот.",
            CourseTask.ReserveShot => "Следи, как робот тратит стамину и перезаряжает орудие.",
            CourseTask.FiringPosition => "Посмотри, с какой клетки робот впервые попадает в цель.",
            CourseTask.PatrolDefense => "На маршруте может появиться противник.",
            _ => "Следи за цветом выбранной клетки."
        };

    }
}
