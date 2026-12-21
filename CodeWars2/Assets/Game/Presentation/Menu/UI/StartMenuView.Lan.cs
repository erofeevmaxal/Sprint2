using System.Linq;
using System.Net;
using System.Net.Sockets;
using Sprint2.Composition;
using Sprint2.Match;
using Sprint2.Multiplayer;
using Sprint2.Robots.Navigation;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Menu
{
    public sealed partial class StartMenuView
    {
        public InputField HostAddress;
        private string address = "";
        private bool entering;

        private void BeginAddress()
        {
            entering = true;
            HostButton.interactable = false;
            BackLabel.text = "Отмена";
            JoinButton.GetComponentInChildren<Text>().text = "Войти";
            ConnectionStatus.text = "Введи IP-адрес хоста и нажми «Войти».";
            HostAddress.Select();
            HostAddress.ActivateInputField();
        }

        private void EndAddress()
        {
            entering = false;
            JoinButton.GetComponentInChildren<Text>().text = "Подключиться";
        }

        private void Connect(bool host)
        {
            address = HostAddress.text.Trim().Replace(',', '.');
            if (!LanSession.Open(host, address))
            {
                LanSession.Close();
                ConnectionStatus.text = host ? "Порт 7979 занят" : "Проверь IPv4-адрес хоста.";
                if (!host) HostAddress.ActivateInputField();
                return;
            }

            EndAddress();
            waiting = true;
            HostAddress.interactable = false;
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
            // Only the host plans routes. The guest receives poses and obstacle footprints.
            world.GetExistingSystemManaged<NavigationMeshSystem>().Enabled = LanSession.Host;
            world.GetExistingSystemManaged<RedBotSystem>().Enabled = false;
            StartMatch(false);
        }
    }
}
