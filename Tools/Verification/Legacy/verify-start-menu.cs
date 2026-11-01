var menu = UnityEngine.Object.FindFirstObjectByType<Sprint2.Presentation.Menu.StartMenuView>();
void Check(bool valid, string message)
{
    if (!valid) throw new System.InvalidOperationException(message);
}

Check(menu.MainPanel.activeSelf && !menu.ConnectionPanel.activeSelf, "Initial menu");
menu.MultiplayerButton.onClick.Invoke();
Check(menu.MultiplayerButton.image.color == menu.SelectedColor, "Multiplayer selection");
menu.PlayButton.onClick.Invoke();
Check(!menu.MainPanel.activeSelf && menu.ConnectionPanel.activeSelf, "Connection screen");
menu.HostButton.onClick.Invoke();
Check(menu.ConnectionStatus.text == "Ожидается другой игрок", "Host waiting status");
Check(!menu.HostButton.interactable && !menu.JoinButton.interactable, "Waiting controls");
Check(menu.StatusDot.activeSelf && menu.BackLabel.text == "Отмена", "Waiting indicator");
menu.BackButton.onClick.Invoke();
Check(menu.HostButton.interactable && menu.JoinButton.interactable, "Cancel waiting");
Check(menu.ConnectionStatus.text == string.Empty && !menu.StatusDot.activeSelf, "Reset waiting status");
menu.JoinButton.onClick.Invoke();
Check(menu.ConnectionStatus.text == "Подключение ещё не настроено", "Networking placeholder");
menu.BackButton.onClick.Invoke();
Check(menu.MainPanel.activeSelf && !menu.ConnectionPanel.activeSelf, "Return to menu");

return new { passed = true, checkedFlows = 6, gameSceneAvailable = UnityEngine.Application.CanStreamedLevelBeLoaded(menu.GameplayScene) };
