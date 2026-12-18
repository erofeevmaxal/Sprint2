using Sprint2.Multiplayer;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private bool matchMenu;
        private string connectionError;
        private static Rect MenuButton(Rect arena) => new Rect(arena.xMax - 95, arena.y + 8, 86, 29);
        private static Rect MenuRow(float offset) =>
            new Rect(Screen.width / 2f - 115, Screen.height / 2f + offset, 230, 36);

        private bool UpdateMatchMenu(bool connected)
        {
            if (Training.TrainingSession.Active) return false;
            if (LanSession.Active && LanSession.Error != null)
            {
                connectionError = LanSession.Error;
                Debug.LogWarning("LAN: " + connectionError);
                if (world != null) world.GetExistingSystemManaged<Composition.RobotSimulationGroup>().Enabled = false;
                sounds.Score(false, default);
                // Stop receiving RPC entities while the player reads the disconnect notice.
                LanSession.Close();
            }
            bool lost = connectionError != null;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            bool press = mouse != null && mouse.leftButton.wasPressedThisFrame;
            Vector2 at = press ? mouse.position.ReadValue() : default;
            at.y = Screen.height - at.y;
            if (keys?.f10Key.wasPressedThisFrame == true || matchMenu && press && MenuRow(24).Contains(at))
            {
                LanSession.Close();
                SceneManager.sceneLoaded += ResetWorld;
                SceneManager.LoadScene("StartMenu");
                return true;
            }
            if (matchMenu)
            {
                if (!lost && (keys?.escapeKey.wasPressedThisFrame == true || press && MenuRow(-20).Contains(at)))
                    matchMenu = false;
                return true;
            }
            if (!lost && !(connected && arenaViewport != null && press && MenuButton(ScreenRect(arenaViewport)).Contains(at)))
                return false;

            EndDrag();
            Editor.gameObject.SetActive(false);
            matchMenu = true;
            return true;
        }

        private static void DrawMenuButton(Rect arena)
        {
            var button = MenuButton(arena);
            Plate(button, Navy, 6);
            GUI.Label(button, "МЕНЮ", PriceLabel);
        }

        private void DrawMatchMenu()
        {
            Plate(new Rect(0, 0, Screen.width, Screen.height), new Color(.015f,.03f,.08f,.75f), 0);
            var panel = new Rect(Screen.width / 2f - 185, Screen.height / 2f - 94, 370, 188);
            Plate(panel, Navy, 15);
            bool lost = connectionError != null;
            GUI.Label(new Rect(panel.x, panel.y + 12, panel.width, 48),
                lost ? connectionError : "МАТЧ ПРОДОЛЖАЕТСЯ", PriceLabel);
            if (!lost)
            {
                Plate(MenuRow(-20), new Color(.09f,.38f,.46f), 7);
                GUI.Label(MenuRow(-20), "Вернуться в матч", PriceLabel);
            }
            Plate(MenuRow(24), new Color(.62f,.16f,.23f), 7);
            GUI.Label(MenuRow(24), "Выйти в главное меню", PriceLabel);
        }
    }
}
