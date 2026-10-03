using Unity.NetCode;

namespace Sprint2.Lobby
{
    public struct SetLobbyReadyRequest : IRpcCommand { public bool Ready; }
    public struct SelectGameModeRequest : IRpcCommand { public GameMode Mode; }
    public struct StartMatchRequest : IRpcCommand { }

    public struct LobbySnapshot : IRpcCommand
    {
        public int HostId;
        public int FirstPlayerId;
        public int SecondPlayerId;
        public byte ReadyMask;
        public GameMode Mode;
        public MatchPhase Phase;
    }
}
