using System;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        // Old practice drafts describe different robots. Keep the original save intact.
        private const string PracticeStorage = "Учебная-партия-2";

        public string CopyPracticeDraft() => practice && book != null ? JsonUtility.ToJson(book) : null;

        public bool PracticePlanning => practice && isActiveAndEnabled && (expanded || Busy || MenuOpen);

        public void ClosePracticePlan()
        {
            if (PracticePlanning) Show(false);
        }

        public string PracticeAssignmentHint(RobotKind kind)
        {
            if (book is not PracticeRuleBook squad) return null;
            int slot = squad.SlotFor(kind);
            string robot = RobotLessonRoles.Name(kind);
            if (slot < 0) return $"Нажми «+» слева и верни вкладку «{robot}».";
            var program = book.Programs[slot];
            if (program.Lines.Count == 0) return $"Вкладка «{robot}» пуста. Добавь правило или выбери другую программу.";
            string error = program.Error(book);
            return error == null
                ? $"Перетащи вкладку «{slot + 1}  {robot}» слева на отмеченного робота."
                : $"Открой вкладку «{robot}». {error}";
        }

        public string PracticePlanHint
        {
            get
            {
                if (book is not PracticeRuleBook squad) return null;
                if (Current.Lines.Count == 0)
                    return "Нажми «+» в редакторе. Слева от «то» выбери условие, справа добавь действие.";
                if (squad.KindFor(selected) is RobotKind kind && Current.Version == PracticeTactics.Create(kind).Version)
                    return PracticeTactics.FieldTip(kind);
                return Current.Error(book) ?? "Робот проверяет строки сверху вниз. После правок перетащи вкладку на него ещё раз.";
            }
        }

        private static string ShortTitle(string name) =>
            string.IsNullOrEmpty(name) ? "Программа" : name.Length <= 24 ? name : name.Substring(0, 23) + "…";

        // JsonUtility reads saved drafts by field name, including in standalone builds.
        private static string MigratePaint(string json) => json.Replace("\"Stamina\":", "\"Paint\":");

        private static RuleBook ParseBook(string json, bool practiceBook = false)
        {
            if (string.IsNullOrEmpty(json) || json == "null") return null;
            try
            {
                json = MigratePaint(json);
                var draft = practiceBook ? JsonUtility.FromJson<PracticeRuleBook>(json) : JsonUtility.FromJson<RuleBook>(json);
                if (draft?.Programs == null || draft.Programs.Count == 0 || draft.Points == null ||
                    draft.Points.Exists(p => p == null) || draft.Programs.Exists(p => p?.Lines == null ||
                        p.Lines.Exists(l => l?.Test == null || l.Actions == null || l.Actions.Contains(null)))) return null;
                draft.Points.RemoveAll(marker => marker.IsRobot);
                foreach (var program in draft.Programs)
                foreach (var line in program.Lines)
                {
                    if (line.Test.Kind == BlockKind.Nearby) line.Test.Kind = BlockKind.Enemy;
                    foreach (var action in line.Actions)
                    {
                        if (action.Target is RuleTarget.SignalPosition or RuleTarget.SignalObject)
                            action.Target = RuleTarget.Signal;
                        if (action.Target == RuleTarget.ConditionPosition &&
                            line.Allows(action, RuleTarget.Condition, draft))
                            action.Target = RuleTarget.Condition;
                    }
                }
                return draft;
            }
            catch (ArgumentException) { return null; }
        }

        internal string PortableTactic(int slot)
        {
            var program = book.Programs[slot];
            // Coordinates in a lesson describe its own map. Only transfer self-contained rules.
            foreach (var marker in book.Points)
                if (program.Lines.Exists(line => line.Uses(marker.Id))) return null;
            return JsonUtility.ToJson(program);
        }

        private void AddEarnedTactic()
        {
            string json = TrainingSession.EarnedTactic;
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var program = JsonUtility.FromJson<RuleProgram>(MigratePaint(json));
                if (program?.Lines == null || program.Lines.Exists(line => line?.Test == null ||
                    line.Actions == null || line.Actions.Contains(null)) || program.Error(book) != null) return;
                if (program.Name == null || program.Name.StartsWith("Программа ", StringComparison.Ordinal))
                    program.Name = "Отступление";
                book.Programs.Add(program);
            }
            catch (ArgumentException e) { Debug.LogWarning(e.Message); }
        }
    }
}
