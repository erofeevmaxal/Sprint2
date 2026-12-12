using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Presentation.Tutorial
{
    public sealed partial class TutorialPracticeState
    {
        public TutorialExercise Exercise { get; private set; }
        public TutorialPracticeStatus Status { get; private set; }
        public int Slot { get; private set; } = -1;
        public string ProgramName { get; private set; } = string.Empty;
        public long RobotKey { get; private set; }
        public int TotalSteps => 5;
        public bool Active => Status is TutorialPracticeStatus.WaitingForAssignment or TutorialPracticeStatus.Observing;
        public bool HasExercise => Status != TutorialPracticeStatus.Idle;
        public string Hint { get; private set; } = string.Empty;

        private readonly Dictionary<long, object> baseline = new();
        private object assignedProgram;
        private int round, attacks;
        private double lastTime, lastAttack, lastProgress, waitSince;
        private bool assigned, sawWait, routeStarted, routeFinished, finalWait, hasOrigin;
        private Vector2 origin, previousPosition, waitPosition;
        private float previousHeading, waitHeading;
        private bool displaced;

        public int CompletedSteps => !HasExercise ? 0 : 1 + (assigned ? 1 : 0)
            + (Exercise == TutorialExercise.Shooter
                ? (attacks > 0 ? 1 : 0) + (sawWait ? 1 : 0) + (attacks >= 3 ? 1 : 0)
                : (routeStarted ? 1 : 0) + (routeFinished ? 1 : 0) + (finalWait ? 1 : 0));

        public void Begin(TutorialExercise exercise, int slot, string name, PracticeFrame frame)
        {
            Reset();
            Exercise = exercise;
            UpdateProgramTab(slot, name);
            Status = TutorialPracticeStatus.WaitingForAssignment;
            round = frame.Round;
            lastTime = lastProgress = frame.Time;
            if (frame.Robots != null)
                foreach (var robot in frame.Robots) baseline[robot.RobotKey] = robot.Program;
            Hint = AssignmentHint;
            if (!frame.Ready) Interrupt("Симуляция недоступна. Когда она загрузится, начни попытку заново.");
            else if (frame.Finished) Interrupt("Раунд завершён. Начни новую попытку в следующем раунде.");
        }

        public void Retry(PracticeFrame frame)
        {
            if (HasExercise) Begin(Exercise, Slot, ProgramName, frame);
        }

        public void UpdateProgramTab(int slot, string name)
        {
            if (Status == TutorialPracticeStatus.WaitingForAssignment && Slot != slot)
                Interrupt("Порядок вкладок изменился. Нажми «Повторить» и назначь учебную программу заново.");
            Slot = slot;
            ProgramName = string.IsNullOrWhiteSpace(name) ? "Учебная программа" : name;
        }

        public void Reset()
        {
            baseline.Clear();
            assignedProgram = null;
            Status = TutorialPracticeStatus.Idle;
            Slot = -1;
            ProgramName = Hint = string.Empty;
            RobotKey = 0;
            round = attacks = 0;
            lastTime = lastAttack = lastProgress = 0;
            waitSince = double.NaN;
            assigned = sawWait = routeStarted = routeFinished = finalWait = hasOrigin = displaced = false;
            origin = previousPosition = waitPosition = Vector2.zero;
            previousHeading = waitHeading = 0;
        }

        public void Interrupt(string message)
        {
            if (!Active) return;
            Status = TutorialPracticeStatus.Interrupted;
            Hint = message;
        }

        public void Observe(PracticeFrame frame)
        {
            if (!Active) return;
            if (!frame.Ready) { Interrupt("Симуляция недоступна. Начни новую попытку после её загрузки."); return; }
            if (frame.Round != round) { Interrupt("Начался новый раунд. Размести робота и начни попытку заново."); return; }
            if (frame.Finished) { Interrupt("Раунд завершился до конца проверки. Повтори задание в следующем раунде."); return; }
            if (frame.Time < lastTime) { Interrupt("Симуляция перезапущена. Начни новую попытку."); return; }
            if (!frame.Running) { Hint = "Дождись начала раунда."; return; }
            if (frame.Time <= lastTime) return;
            lastTime = frame.Time;

            if (!assigned)
            {
                FindAssignment(frame);
                return;
            }
            if (!TryFind(frame, RobotKey, out var robot))
            {
                Interrupt("Проверяемый робот исчез или погиб. Размести обычного робота и повтори попытку.");
                return;
            }
            if (!ReferenceEquals(robot.Program, assignedProgram))
            {
                Interrupt("Роботу назначена другая версия программы. Для новой проверки нажми «Повторить».");
                return;
            }
            CheckRobot(robot, frame.Time);
        }

        private void FindAssignment(PracticeFrame frame)
        {
            Hint = AssignmentHint;
            if (frame.Robots == null || frame.Robots.Count == 0)
            {
                Hint = "Размести своего обычного робота, затем перетащи на него название учебной вкладки.";
                return;
            }
            foreach (var robot in frame.Robots)
            {
                if (robot.Program == null || robot.ProgramSlot != Slot) continue;
                if (baseline.TryGetValue(robot.RobotKey, out var previous) && ReferenceEquals(previous, robot.Program)) continue;
                if (!robot.IsCommon) { Hint = "Для задания нужен обычный робот. Перетащи вкладку на него."; continue; }
                if (robot.ProgramKind != ExpectedKind)
                {
                    Hint = "Назначенная программа отличается от учебного примера. Добавь свежий пример для этой проверки.";
                    continue;
                }
                assigned = true;
                assignedProgram = robot.Program;
                RobotKey = robot.RobotKey;
                Status = TutorialPracticeStatus.Observing;
                lastAttack = robot.AttackReadyAt;
                lastProgress = frame.Time;
                origin = previousPosition = robot.Position;
                previousHeading = robot.Heading;
                hasOrigin = !robot.InDefaultState;
                CheckRobot(robot, frame.Time);
                return;
            }
        }

        private void CheckRobot(PracticeRobotSample robot, double time)
        {
            if (!string.IsNullOrEmpty(robot.Warning))
            {
                Interrupt("Программа остановилась с ошибкой: " + robot.Warning);
                return;
            }
            if (!robot.IsCommon || robot.ProgramKind != ExpectedKind)
            {
                Interrupt("Робот или программа больше не соответствуют заданию. Начни новую попытку.");
                return;
            }
            if (Vector2.Distance(previousPosition, robot.Position) > 0.005f
                || Mathf.Abs(Mathf.DeltaAngle(previousHeading, robot.Heading)) > 1)
                lastProgress = time;
            previousPosition = robot.Position;
            previousHeading = robot.Heading;

            if (Exercise == TutorialExercise.Shooter) ObserveShooter(robot, time);
            else ObserveRoute(robot, time);
            if (CompletedSteps != TotalSteps) return;
            Status = TutorialPracticeStatus.Completed;
            Hint = Exercise == TutorialExercise.Shooter
                ? "Готово: замечены три новые атаки и выполнение ожидания. Теперь можно перейти к «Обходу» или экспериментировать самостоятельно."
                : "Готово: четыре шага с поворотами завершены, затем робот ожидал неподвижно не меньше секунды."
                    + (displaced ? " Положение отличается от первого наблюдения: столкновения и толчки могут изменить маршрут." : "");
        }

        private void ObserveShooter(PracticeRobotSample robot, double time)
        {
            if (robot.InDefaultState && robot.AttackReadyAt > lastAttack)
            {
                attacks++;
                lastAttack = robot.AttackReadyAt;
                lastProgress = time;
            }
            if (robot.InDefaultState && robot.IsWaitStep) sawWait = true;
            Hint = robot.OnEnemyTerritory ? "На чужой территории обычный робот не стреляет. Для опыта нужен участок своего цвета."
                : robot.Stamina <= 0 ? "Стамина закончилась. Дождись её восстановления."
                : time - lastProgress > 8 ? "Новых атак пока не замечено. Проверь территорию, состояние робота и назначенную программу."
                : $"Наблюдаем новые атаки: {Mathf.Min(attacks, 3)} из 3. Дай роботу выполнить три атаки после начала наблюдения.";
        }

        private void ObserveRoute(PracticeRobotSample robot, double time)
        {
            bool waiting = robot.InDefaultState && robot.IsWaitStep && !robot.Moving && !robot.Turning;
            if (robot.IsMoveStep || robot.IsTurnStep || waiting) routeStarted = true;
            if (waiting) routeFinished = true;
            if (routeFinished && robot.InDefaultState && !robot.Moving && !robot.Turning)
            {
                bool shifted = Vector2.Distance(waitPosition, robot.Position) > 0.05f
                    || Mathf.Abs(Mathf.DeltaAngle(waitHeading, robot.Heading)) > 2;
                if (double.IsNaN(waitSince) || shifted)
                {
                    waitSince = time;
                    waitPosition = robot.Position;
                    waitHeading = robot.Heading;
                }
                finalWait = time - waitSince >= 1;
                displaced = hasOrigin && Vector2.Distance(origin, robot.Position) > 0.25f;
                Hint = "Маршрут завершён. Проверяем одну секунду ожидания без движения; внешний толчок начнёт отсчёт заново.";
                return;
            }
            waitSince = double.NaN;
            Hint = robot.Collided ? "Робот столкнулся с препятствием. Если движение не продолжается, выбери свободное место и повтори попытку."
                : time - lastProgress > 6 ? "Маршрут ещё не завершён. Возможно, робот упёрся в препятствие; ожидание само по себе не засчитывает задание."
                : "Наблюдаем движение и повороты. После четырёх повторений программа должна перейти к ожиданию.";
        }

        private PracticeProgramKind ExpectedKind => Exercise == TutorialExercise.Shooter
            ? PracticeProgramKind.Shooter : PracticeProgramKind.Route;

        private static bool TryFind(PracticeFrame frame, long key, out PracticeRobotSample result)
        {
            if (frame.Robots != null)
                foreach (var robot in frame.Robots)
                    if (robot.RobotKey == key) { result = robot; return true; }
            result = default;
            return false;
        }
    }
}
