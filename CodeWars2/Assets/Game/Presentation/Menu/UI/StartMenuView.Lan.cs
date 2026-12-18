using System.Linq;
using System.Net;
using System.Net.Sockets;
using Sprint2.Composition;
using Sprint2.Match;
using Sprint2.Multiplayer;
using Unity.Entities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Presentation.Menu
{
    public sealed partial class StartMenuView
    {
        private string address = "";
        private bool entering;

        private void BeginAddress()
        {
            entering = true;
            HostButton.interactable = false;
            BackLabel.text = "Отмена";
            JoinButton.GetComponentInChildren<Text>().text = "Войти";
            address = PlayerPrefs.GetString("LAN.IP", "");
            if (Keyboard.current != null) Keyboard.current.onTextInput += TypeAddress;
            ShowAddress();
        }

        private void EndAddress()
        {
            if (entering && Keyboard.current != null) Keyboard.current.onTextInput -= TypeAddress;
            entering = false;
            JoinButton.GetComponentInChildren<Text>().text = "Подключиться";
        }

        private void OnDestroy() => EndAddress();

        private void ShowAddress() => ConnectionStatus.text = $"IPv4 хоста   {address}_\nВведите адрес или вставьте его через Ctrl+V";

        private void TypeAddress(char key)
        {
            if (key == '\b' && address.Length > 0) address = address[..^1];
            if (address.Length < 15 && (key is >= '0' and <= '9' or '.' or ','))
                address += key == ',' ? '.' : key;
            ShowAddress();
        }

        private void Connect(bool host)
        {
            if (!LanSession.Open(host, address))
            {
                LanSession.Close();
                ConnectionStatus.text = host ? "Порт 7979 занят" : "Введите IPv4 хоста, например 192.168.1.5";
                return;
            }

            EndAddress();
            waiting = true;
            HostButton.interactable = JoinButton.interactable = false;
            BackLabel.text = "Отмена";
            BackButton.Select();
            ConnectionStatus.text = "Подключение…";
            if (!host) return;

            var ips = Dns.GetHostAddresses(Dns.GetHostName())
                .Where(ip => ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip));
            ConnectionStatus.text = "Ожидаем игрока · UDP 7979\n" + string.Join("   ", ips);
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (entering && keys != null && keys.ctrlKey.isPressed && keys.vKey.wasPressedThisFrame)
            {
                address = GUIUtility.systemCopyBuffer.Trim();
                if (address.Length > 15) address = "";
                ShowAddress();
            }
            if (!waiting) return;
            if (LanSession.Error != null)
            {
                string error = LanSession.Error;
                ResetConnection();
                ConnectionStatus.text = error;
                return;
            }
            if (!LanSession.Joined) return;
            waiting = false;
            if (LanSession.Client) PlayerPrefs.SetString("LAN.IP", address);

            var world = World.DefaultGameObjectInjectionWorld;
            world.GetExistingSystemManaged<RobotSimulationGroup>().Enabled = false;
            world.GetExistingSystemManaged<RedBotSystem>().Enabled = false;
            StartMatch(false);
        }
    }
}
