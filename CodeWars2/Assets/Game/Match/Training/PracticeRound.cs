using Unity.Entities;

namespace Sprint2.Match
{
    public struct PracticeRound : IComponentData
    {
        public const float FirstOpponentAt = 12f;
        internal const int OpponentLimit = 2;
        internal const float ReinforcementInterval = 24f;
        internal const float TimeLimit = 120f;

        public bool Started;
        public bool ReadyToStart => !Started && BlueProgrammed > 0 && BlueProgrammed == BlueAlive;
        internal double NextOpponentAt;
        internal bool ResultRecorded;

        public int BlueAlive;
        public int RedAlive;
        public int BlueProgrammed;
        public Entity BlueAwaitingProgram;
        public Entity BlueInDanger;
        public Entity LiveRed;
        public Entity BlueBase;
        public Entity RedBase;
        public bool BlueOnEnemyPaint;

        public int BlueDeployed;
        public int RedDeployed;
        public int BlueStartCells;
        public int BluePeakCells;
        public float BlueBaseHealth;
        public float RedBaseHealth;
    }
}
