using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        internal enum Tip
        {
            Deploy, Rotate, Editor, Marker, Attach, Attack, AttackTypes, Signal, UpdateAll, SecondLine, Gates
        }

        private readonly List<Tip> pendingTips = new();
        private readonly HashSet<Tip> seenTips = new();
        private Tip? activeTip;

        private static string Message(Tip tip) => tip switch
        {
            Tip.Deploy => "Создай своего первого робота. Перетащи его с панели на арену.",
            Tip.Rotate => "Робота можно ставить только в зоне твоего цвета. Пока перетаскиваешь его, поворачивай клавишами Q и R.",
            Tip.Editor => "Здесь ты можешь писать программы для роботов. Выбери условие и действие. Попробуй добавить «Ехать» и указать позицию на карте.",
            Tip.Marker => "Перетащи метку мышью прямо во время движения робота. Он сразу изменит направление.",
            Tip.Attach => "Теперь перетащи вкладку программы на робота на арене, чтобы он начал её выполнять.",
            Tip.Attack => "Теперь попробуй атаковать. Добавь в программу команду «Стрелять».",
            Tip.AttackTypes => "У каждого робота свой вид атаки. Наведи курсор на карточку робота на панели, чтобы узнать, как он атакует.",
            Tip.Signal => "Чтобы роботы реагировали на определённый сигнал, добавь в программу условие «Сигнал» и выбери его цвет.",
            Tip.UpdateAll => "Нажми «Обновить у всех роботов», чтобы обновить программу у всех твоих роботов на арене, которые используют её старую версию.",
            Tip.Gates => "Жёлтые стены на арене — это ворота. Чтобы повернуть их, ударь по ним Толкателем.",
            Tip.SecondLine => "Робот проверяет условия сверху вниз и выполняет первую подходящую строку. Если выше стоит «Всегда», до этой строки он не дойдёт.",
            _ => string.Empty
        };

        internal void QueueHint(Tip tip)
        {
            if (training || seenTips.Contains(tip) || pendingTips.Contains(tip)) return;
            if (PlayerPrefs.HasKey("RuleEditor.Hint." + tip)) seenTips.Add(tip);
            else if (tip == Tip.Rotate) pendingTips.Insert(0, tip);
            else pendingTips.Add(tip);
        }

        private void CancelHint(Tip tip)
        {
            pendingTips.Remove(tip);
            if (activeTip == tip) HideHint();
        }

        private void ActionEdited(RuleBlock block)
        {
            if (training) return;
            if (block.Kind == BlockKind.Shoot) CancelHint(Tip.Attack);
            if (block.Kind == BlockKind.Move && block.Target == RuleTarget.Point && !block.FreeNearby &&
                book.Find(block.Point) is { IsObject: false, IsPath: false })
                QueueHint(Tip.Marker);

            if (Current.Error(book) == null) QueueHint(Tip.Attach);
            else CancelHint(Tip.Attach);
        }

        internal void ProgramAttached(int slot)
        {
            if (training) return;
            CancelHint(Tip.Attach);
            if (!book.Programs[slot].Lines.Exists(line => line.Actions.Exists(action => action.Kind == BlockKind.Shoot)))
                QueueHint(Tip.Attack);
        }

        internal void UpdateHints(bool deployed, bool attacked)
        {
            if (deployed) CancelHint(Tip.Deploy);
            QueueHint(deployed ? Tip.Rotate : Tip.Deploy);
            if (Panel.gameObject.activeInHierarchy) QueueHint(Tip.Editor);
            else CancelHint(Tip.Editor);

            if (activeTip == Tip.Editor) PointToEditor();

            if (attacked)
            {
                CancelHint(Tip.Attack);
                QueueHint(Tip.AttackTypes);
            }

            if (pendingTips.Count == 0 || dragging || Busy || MenuOpen ||
                HintBox.gameObject.activeSelf && !float.IsPositiveInfinity(hideHint)) return;

            var tip = pendingTips[0];
            pendingTips.RemoveAt(0);
            ShowFirstUse(Message(tip));
            activeTip = tip;
            if (tip == Tip.Editor) PointToEditor();
            seenTips.Add(tip);
            PlayerPrefs.SetInt("RuleEditor.Hint." + tip, 1);
            PlayerPrefs.Save();
        }
    }
}
