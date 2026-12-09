using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Presentation.Tutorial
{
    public enum TutorialExercise { Shooter, Route }
    public enum TutorialPracticeStatus { Idle, WaitingForAssignment, Observing, Completed, Interrupted }
    public enum PracticeProgramKind { None, Shooter, Route }

    public struct PracticeRobotSample
    {
        public long RobotKey;
        public object Program;
        public int ProgramSlot;
        public bool IsCommon;
        public Vector2 Position;
        public float Heading;
        public double AttackReadyAt;
        public float Stamina, MaxStamina;
        public string BlockId, State, Warning;
        public bool Collided, Moving, Turning, OnEnemyTerritory;
        public PracticeProgramKind ProgramKind;
        public bool InDefaultState, IsMoveStep, IsTurnStep, IsWaitStep;
    }

    public struct PracticeFrame
    {
        public bool Ready, Running, Finished;
        public int Round;
        public double Time;
        public IReadOnlyList<PracticeRobotSample> Robots;
    }
}
