using System;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private (string, Action)[] MovementModes(RuleBlock block, Action done)
        {
            void SelectMode(RuleTarget mode, bool nearby = false)
            {
                block.FreeNearby = nearby;
                if (mode == RuleTarget.Forward) block.SetTarget(mode);
                else if (mode == RuleTarget.Path)
                {
                    if (!block.PathMove) block.SetTarget(mode, book.Points.Find(book.ValidPath)?.Id ?? 0);
                }
                else if (block.PathMove || block.ForwardMove)
                    block.SetTarget(RuleTarget.Point, book.DefaultMarker?.Id ?? 0);

                if (nearby)
                {
                    block.Direct = false;
                    if (block.Amount < 1) block.Amount = 4;
                }
                done();
            }

            return new (string, Action)[]
            {
                ("Вперёд", () => SelectMode(RuleTarget.Forward)),
                ("По пути", () => SelectMode(RuleTarget.Path)),
                ("К позиции или объекту", () => SelectMode(RuleTarget.Point)),
                ("Свободное место рядом", () => SelectMode(RuleTarget.Point, true))
            };
        }
    }
}
