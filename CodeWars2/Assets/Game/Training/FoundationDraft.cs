using Sprint2.Programming.Rules;

namespace Sprint2.Training
{
    internal static class FoundationDraft
    {
        internal static void Prepare(RuleProgram draft, TrainingStage step)
        {
            if (step < TrainingStage.AssignRule) return;
            if (step == TrainingStage.DestroyBase)
                draft.Lines.Add(new RuleLine
                {
                    Test = new RuleBlock(BlockKind.Enemy),
                    Actions = { new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Condition } }
                });
            draft.Lines.Add(new RuleLine
            {
                Test = new RuleBlock(BlockKind.Always),
                Actions = { new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Forward } }
            });
        }
    }
}
