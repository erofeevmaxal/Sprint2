using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Match;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private static readonly Key[] SignalKeys = { Key.Q, Key.W, Key.E, Key.A, Key.S, Key.D };
        private static readonly string[] SignalLabels = System.Array.ConvertAll(SignalKeys, key => key.ToString());
        private static GUIStyle signalLabel;

        private static Rect SignalTray(Rect hand) =>
            new Rect(hand.x - hand.height * 1.5f, hand.y, hand.height * 1.42f, hand.height);

        private static Rect SignalButton(Rect tray, int index)
        {
            float step = tray.height * 0.42f;
            float size = tray.height * 0.36f;
            return new Rect(tray.x + tray.height * 0.11f + index % 3 * step,
                tray.y + tray.height * 0.11f + index / 3 * step, size, size);
        }

        private void SignalPanel(Rect tray, int player, bool draw, bool down)
        {
            var keyboard = Keyboard.current;
            bool shortcuts = !draw && keyboard != null && !Editor.Busy && !Editor.Title.isFocused &&
                !keyboard.ctrlKey.isPressed && !keyboard.altKey.isPressed;
            if (!draw && !down && !shortcuts) return;
            var runner = world.GetExistingSystemManaged<ProgramExecutorSystem>();
            if (draw)
            {
                Plate(tray, new Color(0.41f, 0.48f, 0.68f), tray.height * 0.1f);
                Plate(Inset(tray, 2), Navy, tray.height * 0.09f);
            }

            for (int i = 0; i < RuleEditor.SignalColors.Length; i++)
            {
                var rect = SignalButton(tray, i);
                var color = (SignalColor)i;
                bool hover = (draw || down) && rect.Contains(pointer) && !Editor.Busy &&
                    !Editor.Covers(new Vector2(pointer.x, Screen.height - pointer.y));
                bool pressed = shortcuts && keyboard[SignalKeys[i]].wasPressedThisFrame &&
                    (SignalKeys[i] != Key.Q || draggingRobot < 0 && !down);
                if ((down && hover) || pressed)
                {
                    Editor.QueueHint(RuleEditor.Tip.Signal);
                    bool enabled = !runner.SignalOn(player, color);
                    if (Multiplayer.LanSession.Client)
                        Multiplayer.LanSession.Exchange.Submit(new Multiplayer.PlayerOrder
                            { Action = Multiplayer.ActionType.Signal, Index = i, On = enabled });
                    else runner.SetSignal(player, color, enabled);
                    if (SoloSession.ControlsBothTeams) runner.SetSignal(1 - player, color, enabled);
                    if (enabled) sounds.GiveSignal(manual: true);
                    else sounds.ClickButton();
                }
                if (!draw) continue;

                bool on = runner.SignalOn(player, color);
                var tint = RuleEditor.SignalColors[i];
                float age = (float)(Composition.RobotSimulationGroup.Now(world) - runner.PulseTime(player, color));
                float glow = 1 - Mathf.SmoothStep(0, 1, (age - 0.16f) / 0.46f);
                var edge = on ? Color.Lerp(tint, Color.white, 0.55f) : Color.Lerp(Navy, tint, 0.58f);
                var face = on ? tint : Color.Lerp(Navy, tint, 0.25f);
                if (glow > 0)
                {
                    face = Color.Lerp(face, Color.Lerp(tint, Color.white, 0.38f), glow);
                    edge = Color.Lerp(edge, Color.white, glow);
                    var halo = tint;
                    halo.a = glow * 0.8f;
                    Plate(Inset(rect, -3 * glow), halo, rect.width * 0.24f);
                }
                Plate(rect, hover ? Color.white : edge, rect.width * 0.2f);
                Plate(Inset(rect, 2), face, rect.width * 0.15f);
                if (on)
                {
                    var gloss = Inset(rect, rect.width * 0.15f);
                    gloss.height = rect.height * 0.2f;
                    Plate(gloss, new Color(1, 1, 1, 0.32f), gloss.height / 2);
                }

                signalLabel ??= new GUIStyle(PriceLabel);
                signalLabel.fontSize = Mathf.RoundToInt(rect.height * 0.58f);
                signalLabel.normal.textColor = face.grayscale > 0.5f ? Navy : Color.white;
                GUI.Label(rect, SignalLabels[i], signalLabel);
            }
        }

        private static Rect Inset(Rect rect, float amount) =>
            Rect.MinMaxRect(rect.xMin + amount, rect.yMin + amount, rect.xMax - amount, rect.yMax - amount);
    }
}
