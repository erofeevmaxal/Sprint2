using Unity.Entities;

namespace Sprint2.Lobby
{
    public enum GameMode : byte { CaptureTheFlag }
    public enum MatchPhase : byte { Lobby, Programming, Simulation, RoundResult, Finished }

    public struct LobbyState : IComponentData
    {
        public int HostId;
        public int FirstPlayerId;
        public int SecondPlayerId;
        public byte ReadyMask;
        public GameMode Mode;
        public MatchPhase Phase;

        public bool CanStart => HostId != 0 && FirstPlayerId != 0 &&
                                SecondPlayerId != 0 && ReadyMask == 3 && Phase == MatchPhase.Lobby;

        public bool IsReady(int id) => id != 0 &&
            ((id == FirstPlayerId && (ReadyMask & 1) != 0) ||
             (id == SecondPlayerId && (ReadyMask & 2) != 0));
    }

    public struct LobbyMember : IComponentData
    {
        public int Slot;
        public bool Ready;
    }
}
